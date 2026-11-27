namespace Logica
{
    // error de una regla del negocio (falta un dato, un valor no es valido, etc.).
    // El mensaje esta pensado para mostrarselo al usuario tal cual
    public class ReglaNegocioException : Exception
    {
        public ReglaNegocioException(string mensaje) : base(mensaje)
        {
        }
    }

    // el usuario no tiene permiso para hacer la operacion
    public class PermisoDenegadoException : ReglaNegocioException
    {
        public PermisoDenegadoException(string mensaje) : base(mensaje)
        {
        }
    }

    // la sesion ya no es valida (le cambiaron el rol o los permisos, o lo desactivaron) y tiene que volver a entrar
    public class SesionVencidaException : ReglaNegocioException
    {
        public SesionVencidaException(string mensaje) : base(mensaje)
        {
        }
    }

    // un producto del carrito cuyo precio cambio en la base
    public class PrecioModificado
    {
        public int Id_Producto { get; set; }
        public string Producto { get; set; } = string.Empty;
        public decimal Precio_Anterior { get; set; }
        public decimal Precio_Actual { get; set; }
    }

    // el precio de uno o mas productos cambio desde que se agregaron a la venta
    public class PrecioModificadoException : ReglaNegocioException
    {
        public List<PrecioModificado> Cambios { get; }

        public PrecioModificadoException(List<PrecioModificado> cambios)
            : base("El precio de uno o más productos fue modificado. Revise la venta antes de confirmarla.")
        {
            Cambios = cambios;
        }
    }
}
