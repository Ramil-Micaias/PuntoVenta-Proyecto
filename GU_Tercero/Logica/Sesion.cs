using Datos;
using Datos.Entidades;

namespace Logica
{
    // guarda el usuario que esta logueado y sus permisos para usarlos en todo el programa
    public static class Sesion
    {
        public static Usuario? UsuarioActual { get; private set; }

        private static readonly PermisoDAO permisoDAO = new PermisoDAO();
        private static readonly UsuarioDAO usuarioDAO = new UsuarioDAO();

        // permisos con los que entro, sirven para armar el menu sin consultar la base cada vez
        private static HashSet<string> permisos = new HashSet<string>();

        public const string MENSAJE_SESION_VENCIDA =
            "Sus permisos o su usuario fueron modificados por un administrador. Debe volver a iniciar sesión.";

        // arranca la sesion y carga los permisos del usuario
        public static void Iniciar(Usuario usuario)
        {
            UsuarioActual = usuario;
            permisos = new HashSet<string>(permisoDAO.ObtenerPermisosUsuario(usuario.Id_Usuario));
        }

        // limpia la sesion al salir
        public static void Cerrar()
        {
            UsuarioActual = null;
            permisos = new HashSet<string>();
        }

        // true si el usuario entro con ese permiso (para mostrar u ocultar opciones de la pantalla)
        public static bool TienePermiso(string codigo)
        {
            return UsuarioActual != null && permisos.Contains(codigo);
        }

        // true si puede entrar a alguna pantalla del menu
        public static bool TieneAlgunaPantalla()
        {
            return CodigosPermiso.PANTALLAS.Any(TienePermiso);
        }

        // la capa de negocio llama a esto antes de cada operacion importante: consulta la base en el momento,
        // asi aunque la pantalla muestre el boton, si no tiene el permiso la operacion no se hace
        public static void ExigirPermiso(string codigo)
        {
            if (UsuarioActual == null)
                throw new PermisoDenegadoException("Debe iniciar sesión para realizar esta operación.");

            if (!SesionVigente())
                throw new SesionVencidaException(MENSAJE_SESION_VENCIDA);

            if (!permisos.Contains(codigo))
                throw new PermisoDenegadoException("No tiene permiso para realizar esta operación.");
        }

        // compara la sesion con la base: si lo desactivaron, lo bloquearon, le cambiaron el rol,
        // el nombre de usuario o algun permiso, la sesion deja de ser valida
        public static bool SesionVigente()
        {
            Usuario? sesion = UsuarioActual;

            if (sesion == null)
                return false;

            Usuario? actual = usuarioDAO.Login(sesion.Nombre_Usuario);

            if (actual == null || actual.Id_Usuario != sesion.Id_Usuario || !actual.Activo || actual.Bloqueado
                || actual.Id_Rol != sesion.Id_Rol || actual.Nombre_Usuario != sesion.Nombre_Usuario)
                return false;

            return permisos.SetEquals(permisoDAO.ObtenerPermisosUsuario(sesion.Id_Usuario));
        }
    }
}
