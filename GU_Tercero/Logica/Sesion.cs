using Datos;
using Datos.Entidades;

namespace Logica
{
    public static class Sesion
    {
        public static Usuario? UsuarioActual { get; private set; }

        // permisos con los que entro el usuario (salen de la base, no del nombre del rol)
        private static List<string> permisos = new List<string>();

        private static PermisoDAO permisoDAO = new PermisoDAO();
        private static UsuarioDAO usuarioDAO = new UsuarioDAO();

        public const string MENSAJE_SESION_VENCIDA =
            "Un administrador modificó su usuario o sus permisos. Debe volver a iniciar sesión.";

        public static void Iniciar(Usuario usuario)
        {
            UsuarioActual = usuario;
            permisos = permisoDAO.ObtenerPermisosUsuario(usuario.Id_Usuario);
        }

        public static void Cerrar()
        {
            UsuarioActual = null;
            permisos = new List<string>();
        }

        // true si el usuario tiene el permiso
        public static bool TienePermiso(string codigo)
        {
            return UsuarioActual != null && permisos.Contains(codigo);
        }

        // true si puede entrar a alguna pantalla del menu principal
        public static bool TieneAlgunaPantalla()
        {
            return TienePermiso(CodigosPermiso.GESTION_USUARIOS)
                || TienePermiso(CodigosPermiso.GESTION_PRODUCTOS)
                || TienePermiso(CodigosPermiso.CONSULTA_STOCK)
                || TienePermiso(CodigosPermiso.GESTION_PROVEEDORES)
                || TienePermiso(CodigosPermiso.VENTAS)
                || TienePermiso(CodigosPermiso.COMPRAS)
                || TienePermiso(CodigosPermiso.CAJA)
                || TienePermiso(CodigosPermiso.TALLER)
                || TienePermiso(CodigosPermiso.CONFIGURACION)
                || TienePermiso(CodigosPermiso.VER_BITACORA);
        }

        // Compara la sesion con lo que hay ahora en la base. Si un administrador lo desactivo,
        // lo bloqueo, le cambio el rol o algun permiso, la sesion deja de valer y tiene que volver a entrar.
        public static bool SesionVigente()
        {
            if (UsuarioActual == null)
                return false;

            Usuario actual = usuarioDAO.Login(UsuarioActual.Nombre_Usuario);

            if (actual == null || actual.Id_Usuario != UsuarioActual.Id_Usuario)
                return false;

            if (!actual.Activo || actual.Bloqueado || actual.Id_Rol != UsuarioActual.Id_Rol)
                return false;

            List<string> permisosActuales = permisoDAO.ObtenerPermisosUsuario(UsuarioActual.Id_Usuario);

            if (permisosActuales.Count != permisos.Count)
                return false;

            foreach (string codigo in permisosActuales)
            {
                if (!permisos.Contains(codigo))
                    return false;
            }

            return true;
        }
    }
}
