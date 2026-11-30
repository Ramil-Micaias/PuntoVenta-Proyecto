namespace Logica
{
    // Codigos de la tabla Permisos. El sistema no pregunta por el nombre del rol:
    // pregunta si el usuario tiene el permiso. Que permisos tiene cada rol se guarda en RolPermiso.
    public static class CodigosPermiso
    {
        public const string GESTION_USUARIOS = "GESTION_USUARIOS";
        public const string GESTION_PRODUCTOS = "GESTION_PRODUCTOS";
        public const string CONSULTA_STOCK = "CONSULTA_STOCK";
        public const string VER_PRECIO_COSTO = "VER_PRECIO_COSTO";
        public const string GESTION_PROVEEDORES = "GESTION_PROVEEDORES";
        public const string VENTAS = "VENTAS";
        public const string COMPRAS = "COMPRAS";
        public const string CAJA = "CAJA";
        public const string HISTORIAL_CAJA = "HISTORIAL_CAJA";
        public const string TALLER = "TALLER";
        public const string TECNICO_TALLER = "TECNICO_TALLER";
        public const string CONFIGURACION = "CONFIGURACION";
        public const string VER_BITACORA = "VER_BITACORA";
    }
}
