using Microsoft.Data.SqlClient;
using Datos;
using Datos.Entidades;
using Logica.Seguridad;
using Seguridad;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace Logica
{
    public class UsuarioNegocio
    {
        UsuarioDAO usuarioDAO = new UsuarioDAO();
        PermisoDAO permisoDAO = new PermisoDAO();

        public Usuario ValidarLogin(string nombreUsuario, string password)
        {
            Usuario usuario = usuarioDAO.Login(nombreUsuario);

            if (usuario == null)
            {
                GestorBitacora.RegistrarParaUsuario(nombreUsuario, GestorBitacora.SEGURIDAD,
                    "Ingreso fallido: el usuario no existe.", GestorBitacora.ADVERTENCIA);
                return null;
            }

            if (usuario.Bloqueado || !usuario.Activo)
            {
                GestorBitacora.RegistrarParaUsuario(usuario.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                    "Intento de ingreso de un usuario " + (usuario.Bloqueado ? "bloqueado." : "inactivo."), GestorBitacora.ADVERTENCIA);
                return null;
            }

            if (!HashHelper.DigitoVerificadorValido(usuario.PasswordHash))
            {
                GestorBitacora.RegistrarParaUsuario(usuario.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                    "Ingreso rechazado: la contraseña guardada no coincide con su dígito verificador.", GestorBitacora.CRITICA);
                return null;
            }

            string passwordHash = HashHelper.GenerarHashPassword(nombreUsuario, password);

            if (usuario.PasswordHash == passwordHash)
            {
                usuarioDAO.ReiniciarIntentos(usuario.Id_Usuario);
                usuarioDAO.ActualizarUltimoLogin(usuario.Id_Usuario);

                return usuario;
            }

            usuarioDAO.AumentarIntentos(usuario.Id_Usuario);

            usuario = usuarioDAO.Login(nombreUsuario);

            GestorBitacora.RegistrarParaUsuario(usuario.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                "Ingreso fallido: contraseña incorrecta (intento " + usuario.Intentos_Fallidos + " de " + INTENTOS_MAXIMOS_LOGIN + ").",
                GestorBitacora.ADVERTENCIA);

            if (usuario.Intentos_Fallidos >= INTENTOS_MAXIMOS_LOGIN)
            {
                usuarioDAO.BloquearUsuario(usuario.Id_Usuario);
                GestorBitacora.RegistrarParaUsuario(usuario.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                    "Usuario bloqueado por superar los " + INTENTOS_MAXIMOS_LOGIN + " intentos fallidos.", GestorBitacora.CRITICA,
                    new Dictionary<string, object?> { ["Bloqueado"] = false }, new Dictionary<string, object?> { ["Bloqueado"] = true });
            }

            return null;
        }

        public const int INTENTOS_MAXIMOS_LOGIN = 3;

        public string MensajeLoginFallido(string nombreUsuario)
        {
            Usuario usuario = usuarioDAO.Login(nombreUsuario);

            if (usuario == null)
                return "Usuario o contraseña incorrectos.";

            if (usuario.Bloqueado)
                return "El usuario está bloqueado por superar los " + INTENTOS_MAXIMOS_LOGIN + " intentos fallidos.\n"
                    + "Solicite al administrador que lo desbloquee o recupere su contraseña.";

            if (!usuario.Activo)
                return "El usuario está inactivo. Comuníquese con el administrador.";

            if (!HashHelper.DigitoVerificadorValido(usuario.PasswordHash))
                return "No se pudo validar la contraseña: la contraseña guardada fue alterada.\n"
                    + "Recupere su contraseña o comuníquese con el administrador.";

            int restantes = INTENTOS_MAXIMOS_LOGIN - usuario.Intentos_Fallidos;

            return "Usuario o contraseña incorrectos.\n"
                + "Intentos restantes: " + restantes + ". Si se agotan, el usuario se bloquea.";
        }

        public void CambiarPassword(int idUsuario, string passwordHash)
        {
            UsuarioDAO dao = new UsuarioDAO();
            dao.CambiarPassword(idUsuario, passwordHash);

            dao.RegistrarHistorialPassword(idUsuario, passwordHash);

            var estado = EstadoUsuario(idUsuario);
            string nombreUsuario = estado?["Nombre_Usuario"]?.ToString() ?? ("Id " + idUsuario);
            GestorBitacora.RegistrarParaUsuario(nombreUsuario, GestorBitacora.SEGURIDAD, "Cambio de contraseña.", GestorBitacora.ADVERTENCIA);
        }

        private Dictionary<string, object?>? EstadoUsuario(int idUsuario)
        {
            try
            {
                return GestorBitacora.EstadoDeFila(usuarioDAO.ObtenerUsuarios(), "Id_Usuario", idUsuario);
            }
            catch (Exception ex)
            {
                // el estado solo sirve para la bitacora: si no se puede leer se registra el error
                // y la operacion sigue, pero sin el antes/despues
                Errores.Registrar(ex);
                return null;
            }
        }
        
        public void RegistrarHistorialPassword(int idUsuario, string passwordHash)
        {
            usuarioDAO.RegistrarHistorialPassword(idUsuario, passwordHash);
        }

        public List<PreguntasSeguridad> ObtenerPreguntas()
        {
            return usuarioDAO.ObtenerPreguntas();
        }

        public void GuardarPreguntaSeguridad(int idUsuario, int idPregunta, string respuestaHash)
        {
            usuarioDAO.GuardarPreguntaSeguridad(idUsuario, idPregunta, respuestaHash);
        }

        public const int TOTAL_PREGUNTAS = 3;

        public bool UsuarioTienePreguntas(int idUsuario)
        {
            return usuarioDAO.CantidadPreguntasUsuario(idUsuario) >= TOTAL_PREGUNTAS;
        }

        // Cada usuario carga siempre 3 preguntas, pero para recuperar o cambiar la contrasenia
        // se piden las que diga la configuracion del sistema (2 o 3). Lo usan el login y Mi Perfil.
        public int CantidadPreguntasAPedir()
        {
            ConfiguracionSistema configuracion = new ConfiguracionNegocio().ObtenerConfiguracion();

            if (configuracion.Cantidad_Preguntas == 2)
                return 2;

            return 3;
        }

        public DataTable ObtenerUsuarios()
        {
            return usuarioDAO.ObtenerUsuarios();
        }

        // roles que se pueden asignar: lo decide la base (columna Asignable de Rol), no el nombre del rol
        public DataTable ObtenerRoles()
        {
            return usuarioDAO.ObtenerRoles();
        }

        private string GenerarPasswordTemporal(ConfiguracionSistema configuracion)
        {
            const string mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string minusculas = "abcdefghijkmnopqrstuvwxyz";
            const string numeros = "23456789";
            const string especiales = "@#$%&*?";

            StringBuilder pool = new StringBuilder();
            List<char> obligatorios = new List<char>();

            pool.Append(minusculas);
            obligatorios.Add(Character(minusculas));

            if (configuracion.Requiere_Mayusculas)
            {
                pool.Append(mayusculas);
                obligatorios.Add(Character(mayusculas));
            }

            if (configuracion.Requiere_Numeros)
            {
                pool.Append(numeros);
                obligatorios.Add(Character(numeros));
            }

            if (configuracion.Requiere_Especial)
            {
                pool.Append(especiales);
                obligatorios.Add(Character(especiales));
            }

            int longitud = Math.Max(configuracion.Min_Caracteres, obligatorios.Count + 4);

            char[] password = new char[longitud];

            for (int i = 0; i < longitud; i++)
            {
                password[i] = Character(pool.ToString());
            }

            for (int i = 0; i < obligatorios.Count; i++)
            {
                password[i] = obligatorios[i];
            }

            return new string(password);
        }

        private static char Character(string conjunto)
        {
            return conjunto[RandomNumberGenerator.GetInt32(conjunto.Length)];
        }

        public bool ExisteDni(string dni)
        {
            return usuarioDAO.ExisteDni(dni);
        }

        public string InsertarUsuarioCompleto(string apellido, string nombre, string dni, string correo, string nombreUsuario, int idRol)
        {
            ValidarDatosUsuario(0, apellido, nombre, dni, correo, nombreUsuario, idRol);

            string passwordTemporal = GenerarPasswordTemporal(new ConfiguracionNegocio().ObtenerConfiguracion());

            string passwordHash = HashHelper.GenerarHashPassword(nombreUsuario, passwordTemporal);

            int idUsuario;

            try
            {
                idUsuario = usuarioDAO.InsertarUsuarioCompleto(apellido, nombre, dni, correo, nombreUsuario, passwordHash, idRol);
            }
            catch (SqlException ex)
            {
                // 2627 y 2601: la base rechazo un dato repetido (el DNI es unico)
                if (ex.Number == 2627 || ex.Number == 2601)
                    throw new ReglaNegocioException("El DNI ingresado ya se encuentra registrado en el sistema.");

                throw;
            }

            RegistrarHistorialPassword(idUsuario, passwordHash);

            GestorBitacora.Registrar(GestorBitacora.USUARIOS, "Alta del usuario " + nombreUsuario.Trim() + ".", GestorBitacora.INFORMATIVA,
                null, EstadoUsuario(idUsuario));

            return passwordTemporal;
        }

        public void ModificarUsuario(int idUsuario, string apellido, string nombre, string dni, string correo, string nombreUsuario, int idRol, bool activo, bool bloqueado)
        {
            ValidarDatosUsuario(idUsuario, apellido, nombre, dni, correo, nombreUsuario, idRol);

            ValidarQueQuedeAdministrador(idUsuario, idRol, activo, bloqueado);

            var antes = EstadoUsuario(idUsuario);

            usuarioDAO.ModificarUsuario(idUsuario, apellido, nombre, dni, correo, nombreUsuario, idRol, activo, bloqueado);

            var despues = EstadoUsuario(idUsuario);

            bool cambioRol = antes != null && despues != null && !Equals(antes["Nombre_Rol"], despues["Nombre_Rol"]);
            GestorBitacora.RegistrarCambios(GestorBitacora.USUARIOS,
                (cambioRol ? "Cambio de rol del usuario " : "Modificación del usuario ") + nombreUsuario.Trim() + ".",
                cambioRol ? GestorBitacora.CRITICA : GestorBitacora.ADVERTENCIA, antes, despues);
        }

        public void ValidarDatosUsuario(int idUsuario, string apellido, string nombre, string dni, string correo, string nombreUsuario, int idRol)
        {
            if (string.IsNullOrWhiteSpace(apellido) || string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(dni)
                || string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(nombreUsuario) || idRol <= 0)
                throw new ReglaNegocioException("Debe completar todos los campos obligatorios.");

            if (ObtenerRoles().Select("Id_Rol = " + idRol).Length == 0)
                throw new ReglaNegocioException("Debe elegir un rol válido.");

            if (!Validaciones.EsNombreValido(apellido))
                throw new ReglaNegocioException("El apellido solo puede tener letras y espacios (hasta 50 caracteres).");

            if (!Validaciones.EsNombreValido(nombre))
                throw new ReglaNegocioException("El nombre solo puede tener letras y espacios (hasta 50 caracteres).");

            if (!Validaciones.EsDniValido(dni))
                throw new ReglaNegocioException("El DNI debe tener 7 u 8 números, sin puntos.");

            if (!Validaciones.EsEmailValido(correo))
                throw new ReglaNegocioException("El correo no es válido. Debe tener el formato nombre@dominio.com.");

            if (!Validaciones.EsNombreUsuarioValido(nombreUsuario))
                throw new ReglaNegocioException("El nombre de usuario debe tener entre 3 y 50 caracteres, sin espacios (letras, números, punto, guion o guion bajo).");

            if (usuarioDAO.ExisteDniEnOtroUsuario(dni.Trim(), idUsuario))
                throw new ReglaNegocioException("Ya existe un usuario con el DNI ingresado.");

            if (idUsuario > 0 && usuarioDAO.ExisteDniDeOtraPersona(dni.Trim(), idUsuario))
                throw new ReglaNegocioException("El DNI ingresado ya pertenece a otra persona registrada en el sistema.");

            if (usuarioDAO.ExisteCorreoDeOtraPersona(correo.Trim(), dni.Trim(), idUsuario))
                throw new ReglaNegocioException("El correo ingresado ya está registrado para otra persona.");

            if (usuarioDAO.ExisteNombreUsuario(nombreUsuario.Trim(), idUsuario))
                throw new ReglaNegocioException("El nombre de usuario ya está en uso.");
        }

        // Nadie puede desactivarse ni bloquearse a si mismo, y siempre tiene que quedar al menos un usuario
        // activo que pueda administrar usuarios: si no, nadie podria volver a activar a los demas.
        // (rol, activo o bloqueado en null mantienen el valor actual)
        private void ValidarQueQuedeAdministrador(int idUsuario, int? idRol, bool? activo, bool? bloqueado)
        {
            bool esElMismo = Sesion.UsuarioActual != null && Sesion.UsuarioActual.Id_Usuario == idUsuario;

            if (esElMismo && (activo == false || bloqueado == true))
                throw new ReglaNegocioException("No puede desactivar ni bloquear su propio usuario.");

            if (!permisoDAO.QuedaUsuarioQueAdministre(idUsuario, idRol, activo, bloqueado))
                throw new ReglaNegocioException("No se puede hacer el cambio: el sistema quedaría sin ningún usuario activo "
                    + "que pueda administrar usuarios, y nadie podría volver a activarlos. "
                    + "Primero dele ese permiso (por ejemplo, el rol Administrador) a otro usuario activo.");
        }

        public void DesactivarUsuario(int idUsuario)
        {
            ValidarQueQuedeAdministrador(idUsuario, null, false, null);

            var antes = EstadoUsuario(idUsuario);
            usuarioDAO.DesactivarUsuario(idUsuario);

            GestorBitacora.RegistrarCambios(GestorBitacora.USUARIOS, "Inactivación del usuario " + antes?["Nombre_Usuario"] + ".",
                GestorBitacora.CRITICA, antes, EstadoUsuario(idUsuario));
        }

        public void ActivarUsuario(int idUsuario)
        {
            var antes = EstadoUsuario(idUsuario);

            usuarioDAO.ActivarUsuario(idUsuario);
            usuarioDAO.DesbloquearUsuario(idUsuario);

            GestorBitacora.RegistrarCambios(GestorBitacora.USUARIOS, "Activación del usuario " + antes?["Nombre_Usuario"] + ".",
                GestorBitacora.ADVERTENCIA, antes, EstadoUsuario(idUsuario));
        }

        public void DesbloquearUsuario(int idUsuario)
        {
            var antes = EstadoUsuario(idUsuario);

            usuarioDAO.DesbloquearUsuario(idUsuario);

            GestorBitacora.RegistrarCambios(GestorBitacora.USUARIOS, "Desbloqueo del usuario " + antes?["Nombre_Usuario"] + ".",
                GestorBitacora.ADVERTENCIA, antes, EstadoUsuario(idUsuario));
        }

        public DataTable ObtenerPreguntasUsuario(string nombreUsuario)
        {
            return usuarioDAO.ObtenerPreguntasUsuario(nombreUsuario);
        }

        public bool ValidarPreguntaSeguridad(string nombreUsuario, int idPregunta, string respuesta)
        {
            string hashGuardado = usuarioDAO.ObtenerHashRespuesta(nombreUsuario, idPregunta);

            if (string.IsNullOrEmpty(hashGuardado))
            {
                return false;
            }

            if (HashHelper.CompararHashSeguro(hashGuardado, HashHelper.GenerarHashRespuesta(respuesta)))
            {
                return true;
            }

            return HashHelper.CompararHashSeguro(hashGuardado, HashHelper.GenerarHashRespuestaLegado(respuesta));
        }

        public ResultadoRecuperacionPassword RecuperarPassword(string nombreUsuario)
        {
            ResultadoRecuperacionPassword resultado = new ResultadoRecuperacionPassword();

            Usuario usuario = usuarioDAO.Login(nombreUsuario);

            if (usuario == null || !usuario.Activo || usuario.Bloqueado)
            {
                resultado.Error = "El usuario no existe, está inactivo o se encuentra bloqueado.";

                return resultado;
            }

            string correo = usuarioDAO.ObtenerCorreoUsuario(nombreUsuario);

            if (string.IsNullOrWhiteSpace(correo))
            {
                resultado.Error = "El usuario no tiene un correo electrónico registrado y activo. "
                    + "Debe solicitar al administrador que registre su correo para poder recuperar la contraseña.";

                return resultado;
            }

            string passwordTemporal = GenerarPasswordTemporal(new ConfiguracionNegocio().ObtenerConfiguracion());

            string passwordHash = HashHelper.GenerarHashPassword(nombreUsuario, passwordTemporal);

            string cuerpo = "Hola " + usuario.Nombre_Usuario + "," + Environment.NewLine + Environment.NewLine
                + "Se solicitó el restablecimiento de su contraseña." + Environment.NewLine
                + "Su contraseña temporal es: " + passwordTemporal + Environment.NewLine + Environment.NewLine
                + "Por seguridad, al ingresar con esta contraseña el sistema le solicitará definir una nueva.";

            ResultadoEnvioEmail envio = EmailHelper.EnviarCorreo(correo, "Recuperación de contraseña - Punto Venta", cuerpo);

            if (!envio.Enviado)
            {
                resultado.Error = envio.Error;
                resultado.PasswordTemporalParaMostrar = passwordTemporal;

                return resultado;
            }

            usuarioDAO.ReestablecerPassword(nombreUsuario, passwordHash);
            usuarioDAO.RegistrarHistorialPassword(usuario.Id_Usuario, passwordHash);

            resultado.Exitoso = true;
            resultado.CorreoDestinatario = correo;

            GestorBitacora.RegistrarParaUsuario(usuario.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                "Recuperación de contraseña: se envió una contraseña temporal al correo.", GestorBitacora.ADVERTENCIA);

            return resultado;
        }

        public ResultadoEnvioEmail EnviarPasswordInicial(string correo, string nombreUsuario, string passwordTemporal)
        {
            string cuerpo = "Hola " + nombreUsuario + "," + Environment.NewLine + Environment.NewLine
                + "Se creó su usuario para ingresar al sistema." + Environment.NewLine
                + "Usuario: " + nombreUsuario + Environment.NewLine
                + "Contraseña temporal: " + passwordTemporal + Environment.NewLine + Environment.NewLine
                + "Al ingresar por primera vez el sistema le solicitará definir una nueva contraseña.";

            return EmailHelper.EnviarCorreo(correo, "Alta de usuario - Punto Venta", cuerpo);
        }

        public string ObtenerCorreoUsuario(string nombreUsuario)
        {
            return usuarioDAO.ObtenerCorreoUsuario(nombreUsuario);
        }
    }
}