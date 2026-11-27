using Datos;
using Datos.Entidades;
using Logica.Seguridad;
using Seguridad;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace Logica
{
    // logica de usuarios: login, contrasenias, preguntas y ABM
    public class UsuarioNegocio
    {
        UsuarioDAO usuarioDAO = new UsuarioDAO();
        PermisoDAO permisoDAO = new PermisoDAO();

        // valida usuario y contrasenia, si esta mal suma intentos y al tercero lo bloquea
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

            // si el digito verificador no coincide es porque alguien toco la contrasenia en la base
            if (!HashHelper.DigitoVerificadorValido(usuario.PasswordHash))
            {
                GestorBitacora.RegistrarParaUsuario(usuario.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                    "Ingreso rechazado: la contraseña guardada no coincide con su dígito verificador.", GestorBitacora.CRITICA);
                return null;
            }

            // se usa el nombre guardado en la base y no el que escribio la persona,
            // asi "juan", "JUAN" o "Juan " generan el mismo hash que "Juan"
            string passwordHash = HashHelper.GenerarHashPassword(usuario.Nombre_Usuario, password);

            if (usuario.PasswordHash == passwordHash)
            {
                usuarioDAO.ReiniciarIntentos(usuario.Id_Usuario);
                usuarioDAO.ActualizarUltimoLogin(usuario.Id_Usuario);

                return usuario;
            }

            // contrasenia incorrecta: sumamos el intento y lo volvemos a leer para saber cuantos lleva
            RegistrarIntentoFallido(usuario, "Ingreso fallido: contraseña incorrecta");

            return null;
        }

        // suma un intento fallido y al llegar al maximo bloquea el usuario, devuelve los intentos que le quedan
        private int RegistrarIntentoFallido(Usuario usuario, string motivo)
        {
            usuarioDAO.AumentarIntentos(usuario.Id_Usuario);

            Usuario actualizado = usuarioDAO.Login(usuario.Nombre_Usuario) ?? usuario;

            GestorBitacora.RegistrarParaUsuario(actualizado.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                motivo + " (intento " + actualizado.Intentos_Fallidos + " de " + INTENTOS_MAXIMOS_LOGIN + ").",
                GestorBitacora.ADVERTENCIA);

            if (actualizado.Intentos_Fallidos >= INTENTOS_MAXIMOS_LOGIN)
            {
                usuarioDAO.BloquearUsuario(actualizado.Id_Usuario);
                GestorBitacora.RegistrarParaUsuario(actualizado.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                    "Usuario bloqueado por superar los " + INTENTOS_MAXIMOS_LOGIN + " intentos fallidos.", GestorBitacora.CRITICA,
                    new Dictionary<string, object?> { ["Bloqueado"] = false }, new Dictionary<string, object?> { ["Bloqueado"] = true });

                return 0;
            }

            return INTENTOS_MAXIMOS_LOGIN - actualizado.Intentos_Fallidos;
        }

        // true si el usuario existe pero esta bloqueado o inactivo
        public bool UsuarioBloqueadoOInactivo(string nombreUsuario)
        {
            Usuario usuario = usuarioDAO.Login(nombreUsuario);

            return usuario != null && (usuario.Bloqueado || !usuario.Activo);
        }

        // respuestas de seguridad incorrectas: cuentan en la base igual que la contrasenia,
        // asi cerrar y volver a abrir la ventana no reinicia los intentos. Devuelve los que quedan
        public int RegistrarRespuestasIncorrectas(string nombreUsuario)
        {
            Usuario usuario = usuarioDAO.Login(nombreUsuario);

            if (usuario == null)
                return 0;

            return RegistrarIntentoFallido(usuario, "Recuperación fallida: respuestas de seguridad incorrectas");
        }

        // a los 3 intentos fallidos se bloquea
        public const int INTENTOS_MAXIMOS_LOGIN = 3;

        // arma el mensaje con los intentos que le quedan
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

        // cambia la contrasenia, la guarda en el historial y lo registra en la bitacora en una sola transaccion
        public void CambiarPassword(int idUsuario, string passwordHash)
        {
            usuarioDAO.CambiarPassword(idUsuario, passwordHash,
                GestorBitacora.SEGURIDAD, "Cambio de contraseña.", GestorBitacora.ADVERTENCIA);
        }

        // datos del usuario para la bitacora (los errores de la base suben a la pantalla)
        private Dictionary<string, object?>? EstadoUsuario(int idUsuario)
        {
            return GestorBitacora.EstadoDeFila(usuarioDAO.ObtenerUsuarios(), "Id_Usuario", idUsuario);
        }
        
        // guarda la contrasenia en el historial
        public void RegistrarHistorialPassword(int idUsuario, string passwordHash)
        {
            usuarioDAO.RegistrarHistorialPassword(idUsuario, passwordHash);
        }

        // guarda una respuesta del usuario
        public void GuardarPreguntaSeguridad(int idUsuario, int idPregunta, string respuestaHash)
        {
            usuarioDAO.GuardarPreguntaSeguridad(idUsuario, idPregunta, respuestaHash);
        }

        // cada usuario carga siempre 3 preguntas
        public const int TOTAL_PREGUNTAS = 3;

        // true si ya cargo las 3 preguntas
        public bool UsuarioTienePreguntas(int idUsuario)
        {
            return usuarioDAO.CantidadPreguntasUsuario(idUsuario) >= TOTAL_PREGUNTAS;
        }

        // usuarios para la grilla
        public DataTable ObtenerUsuarios()
        {
            return usuarioDAO.ObtenerUsuarios();
        }

        // el rol Usuario no se ofrece al crear o modificar
        public const string ROL_NO_ASIGNABLE = "Usuario";

        // roles que se pueden asignar (saca el rol Usuario)
        public DataTable ObtenerRoles()
        {
            DataTable roles = usuarioDAO.ObtenerRoles();

            foreach (DataRow fila in roles.Select("Nombre_Rol = '" + ROL_NO_ASIGNABLE + "'"))
                roles.Rows.Remove(fila);

            return roles;
        }

        // genera una contrasenia al azar que cumple la configuracion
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

            // el largo es el minimo configurado, o mas si hacen falta los caracteres obligatorios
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

        // devuelve un caracter al azar del conjunto
        private static char Character(string conjunto)
        {
            return conjunto[RandomNumberGenerator.GetInt32(conjunto.Length)];
        }

        // valida, crea el usuario con una contrasenia temporal y devuelve esa contrasenia
        public string InsertarUsuarioCompleto(string apellido, string nombre, string dni, string correo, string nombreUsuario, int idRol)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_USUARIOS);

            ValidarDatosUsuario(0, apellido, nombre, dni, correo, nombreUsuario, idRol);

            string passwordTemporal = GenerarPasswordTemporal(new ConfiguracionNegocio().ObtenerConfiguracion());

            string passwordHash = HashHelper.GenerarHashPassword(nombreUsuario, passwordTemporal);

            int idUsuario = usuarioDAO.InsertarUsuarioCompleto(apellido, nombre, dni, correo, nombreUsuario, passwordHash, idRol);

            RegistrarHistorialPassword(idUsuario, passwordHash);

            GestorBitacora.Registrar(GestorBitacora.USUARIOS, "Alta del usuario " + nombreUsuario.Trim() + ".", GestorBitacora.INFORMATIVA,
                null, EstadoUsuario(idUsuario));

            return passwordTemporal;
        }

        // valida y modifica el usuario, en la bitacora queda lo que cambio
        public void ModificarUsuario(int idUsuario, string apellido, string nombre, string dni, string correo, string nombreUsuario, int idRol, bool activo, bool bloqueado)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_USUARIOS);

            ValidarDatosUsuario(idUsuario, apellido, nombre, dni, correo, nombreUsuario, idRol);

            ValidarQueNoSeDejeSinAdministradores(idUsuario, idRol, activo, bloqueado);

            var antes = EstadoUsuario(idUsuario);

            usuarioDAO.ModificarUsuario(idUsuario, apellido, nombre, dni, correo, nombreUsuario, idRol, activo, bloqueado);

            var despues = EstadoUsuario(idUsuario);

            bool cambioRol = antes != null && despues != null && !Equals(antes["Nombre_Rol"], despues["Nombre_Rol"]);
            GestorBitacora.RegistrarCambios(GestorBitacora.USUARIOS,
                (cambioRol ? "Cambio de rol del usuario " : "Modificación del usuario ") + nombreUsuario.Trim() + ".",
                cambioRol ? GestorBitacora.CRITICA : GestorBitacora.ADVERTENCIA, antes, despues);
        }

        // nadie puede desactivarse o bloquearse a si mismo, y siempre tiene que quedar al menos un usuario
        // activo que pueda administrar usuarios (rol, activo o bloqueado en null mantienen el valor actual)
        private void ValidarQueNoSeDejeSinAdministradores(int idUsuario, int? idRol, bool? activo, bool? bloqueado)
        {
            bool esElMismo = Sesion.UsuarioActual != null && Sesion.UsuarioActual.Id_Usuario == idUsuario;

            if (esElMismo && (activo == false || bloqueado == true))
                throw new ReglaNegocioException("No puede desactivar ni bloquear su propio usuario.");

            if (!permisoDAO.QuedaUsuarioConPermiso(idUsuario, CodigosPermiso.GESTION_USUARIOS, idRol, activo, bloqueado))
                throw new ReglaNegocioException("No se puede realizar el cambio: el sistema quedaría sin ningún usuario activo "
                    + "que pueda administrar usuarios. Primero asigne ese permiso a otro usuario.");
        }

        // valida todos los datos del usuario y que no esten repetidos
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

        // baja logica del usuario
        public void DesactivarUsuario(int idUsuario)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_USUARIOS);

            ValidarQueNoSeDejeSinAdministradores(idUsuario, null, false, null);

            var antes = EstadoUsuario(idUsuario);
            usuarioDAO.DesactivarUsuario(idUsuario);

            GestorBitacora.RegistrarCambios(GestorBitacora.USUARIOS, "Inactivación del usuario " + antes?["Nombre_Usuario"] + ".",
                GestorBitacora.CRITICA, antes, EstadoUsuario(idUsuario));
        }

        // vuelve a activar el usuario
        public void ActivarUsuario(int idUsuario)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_USUARIOS);

            var antes = EstadoUsuario(idUsuario);

            usuarioDAO.ActivarUsuario(idUsuario);
            usuarioDAO.DesbloquearUsuario(idUsuario);

            GestorBitacora.RegistrarCambios(GestorBitacora.USUARIOS, "Activación del usuario " + antes?["Nombre_Usuario"] + ".",
                GestorBitacora.ADVERTENCIA, antes, EstadoUsuario(idUsuario));
        }

        // desbloquea el usuario
        public void DesbloquearUsuario(int idUsuario)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_USUARIOS);

            var antes = EstadoUsuario(idUsuario);

            usuarioDAO.DesbloquearUsuario(idUsuario);

            GestorBitacora.RegistrarCambios(GestorBitacora.USUARIOS, "Desbloqueo del usuario " + antes?["Nombre_Usuario"] + ".",
                GestorBitacora.ADVERTENCIA, antes, EstadoUsuario(idUsuario));
        }

        // preguntas del usuario para recuperar la contrasenia
        public DataTable ObtenerPreguntasUsuario(string nombreUsuario)
        {
            return usuarioDAO.ObtenerPreguntasUsuario(nombreUsuario);
        }

        // compara la respuesta con la guardada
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

        // genera una contrasenia temporal y se la manda por mail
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

            string passwordHash = HashHelper.GenerarHashPassword(usuario.Nombre_Usuario, passwordTemporal);

            // primero se guarda la contrasenia temporal y despues se manda el mail,
            // asi la que se le muestra a la persona si falla el correo es la que quedo guardada
            usuarioDAO.ReestablecerPassword(usuario.Id_Usuario, passwordHash, GestorBitacora.SEGURIDAD,
                "Recuperación de contraseña: se generó una contraseña temporal.", GestorBitacora.ADVERTENCIA);

            string cuerpo = "Hola " + usuario.Nombre_Usuario + "," + Environment.NewLine + Environment.NewLine
                + "Se solicitó el restablecimiento de su contraseña." + Environment.NewLine
                + "Su contraseña temporal es: " + passwordTemporal + Environment.NewLine + Environment.NewLine
                + "Por seguridad, al ingresar con esta contraseña el sistema le solicitará definir una nueva.";

            ResultadoEnvioEmail envio = EmailHelper.EnviarCorreo(correo, "Recuperación de contraseña - Punto Venta", cuerpo);

            if (!envio.Enviado)
            {
                resultado.Error = envio.Error;
                resultado.PasswordTemporalParaMostrar = passwordTemporal;

                GestorBitacora.RegistrarParaUsuario(usuario.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                    "Recuperación de contraseña: no se pudo enviar el correo, la contraseña temporal se mostró en pantalla.", GestorBitacora.ADVERTENCIA);

                return resultado;
            }

            resultado.Exitoso = true;
            resultado.CorreoDestinatario = correo;

            GestorBitacora.RegistrarParaUsuario(usuario.Nombre_Usuario, GestorBitacora.SEGURIDAD,
                "Recuperación de contraseña: se envió una contraseña temporal al correo.", GestorBitacora.ADVERTENCIA);

            return resultado;
        }

        // manda por mail la contrasenia temporal al usuario nuevo
        public ResultadoEnvioEmail EnviarPasswordInicial(string correo, string nombreUsuario, string passwordTemporal)
        {
            string cuerpo = "Hola " + nombreUsuario + "," + Environment.NewLine + Environment.NewLine
                + "Se creó su usuario para ingresar al sistema." + Environment.NewLine
                + "Usuario: " + nombreUsuario + Environment.NewLine
                + "Contraseña temporal: " + passwordTemporal + Environment.NewLine + Environment.NewLine
                + "Al ingresar por primera vez el sistema le solicitará definir una nueva contraseña.";

            return EmailHelper.EnviarCorreo(correo, "Alta de usuario - Punto Venta", cuerpo);
        }

    }
}