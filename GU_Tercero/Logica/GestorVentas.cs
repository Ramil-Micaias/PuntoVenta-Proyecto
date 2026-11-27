using Datos;
using Datos.Entidades;
using System;
using System.Data;

namespace Logica
{
    // logica de ventas (POS)
    public class GestorVentas
    {
        private readonly VentaDAO ventaDAO = new VentaDAO();
        private readonly MetodoPagoDAO metodoPagoDAO = new MetodoPagoDAO();
        private readonly ProductoDAO productoDAO = new ProductoDAO();

        // valida la venta, la guarda y la registra en la bitacora
        public ResultadoOperacion RegistrarVenta(Venta venta)
        {
            Sesion.ExigirPermiso(CodigosPermiso.VENTAS);

            ValidarVenta(venta);

            // si algun precio cambio desde que se agrego al carrito no se vende y se avisa cual cambio
            List<PrecioModificado> cambios = BuscarPreciosModificados(venta);
            if (cambios.Count > 0)
                throw new PrecioModificadoException(cambios);

            // el descuento se calcula solo aca, la base usa este importe
            venta.Descuento = Venta.CalcularDescuento(venta.Subtotal, venta.DescuentoPorcentaje);

            ResultadoOperacion resultado = ventaDAO.RegistrarVenta(venta);

            GestorBitacora.Registrar(GestorBitacora.VENTAS, "Venta " + resultado.Comprobante + ".", GestorBitacora.INFORMATIVA, null,
                new System.Collections.Generic.Dictionary<string, object?>
                {
                    ["Comprobante"] = resultado.Comprobante,
                    ["Productos"] = venta.Detalle.Count,
                    ["Descuento"] = resultado.Descuento,
                    ["Total"] = resultado.Total,
                });

            return resultado;
        }

        // metodos de pago para el combo
        public DataTable ObtenerMetodosPago()
        {
            return metodoPagoDAO.ObtenerMetodosPago();
        }

        // categorias para filtrar productos
        public DataTable ObtenerCategorias()
        {
            return productoDAO.ObtenerCategorias();
        }

        // busca productos para agregar a la venta
        public DataTable BuscarProductos(string filtro, int? idCategoria)
        {
            return productoDAO.BuscarProductosPOS(filtro, idCategoria);
        }

        // compara el precio de cada producto del carrito con el precio actual guardado en la base
        private List<PrecioModificado> BuscarPreciosModificados(Venta venta)
        {
            Dictionary<int, decimal> preciosActuales = ventaDAO.ObtenerPreciosVenta(venta.Detalle.Select(d => d.Id_Producto).Distinct());
            List<PrecioModificado> cambios = new List<PrecioModificado>();

            foreach (DetalleVenta item in venta.Detalle)
            {
                if (preciosActuales.TryGetValue(item.Id_Producto, out decimal precioActual) && precioActual != item.Precio_Unitario)
                {
                    cambios.Add(new PrecioModificado
                    {
                        Id_Producto = item.Id_Producto,
                        Producto = item.Producto,
                        Precio_Anterior = item.Precio_Unitario,
                        Precio_Actual = precioActual
                    });
                }
            }

            return cambios;
        }

        // controla que la venta tenga productos, cantidades validas y que los pagos cubran el total
        private void ValidarVenta(Venta venta)
        {
            if (venta == null)
                throw new ReglaNegocioException("La venta no puede ser nula.");

            if (venta.Detalle == null || venta.Detalle.Count == 0)
                throw new ReglaNegocioException("Debe agregar al menos un producto al carrito.");

            if (venta.Id_Usuario_Vendedor <= 0)
                throw new ReglaNegocioException("Debe iniciar sesión para registrar una venta.");

            if (venta.Id_MetodoPago <= 0)
                throw new ReglaNegocioException("Debe seleccionar un método de pago.");

            if (venta.DescuentoPorcentaje < 0 || venta.DescuentoPorcentaje > 100)
                throw new ReglaNegocioException("El descuento debe estar entre 0 y 100 por ciento.");

            foreach (DetalleVenta item in venta.Detalle)
            {
                if (item.Id_Producto <= 0)
                    throw new ReglaNegocioException("El carrito contiene un producto inválido.");

                if (item.Cantidad <= 0)
                    throw new ReglaNegocioException("La cantidad de " + item.Producto + " debe ser mayor a cero.");

                if (item.Precio_Unitario < 0)
                    throw new ReglaNegocioException("El precio de " + item.Producto + " no puede ser negativo.");
            }

            if (venta.TotalNeto <= 0)
                throw new ReglaNegocioException("El total de la venta debe ser mayor a cero.");

            if (venta.Pagos.Count == 0)
                throw new ReglaNegocioException("Debe indicar al menos un pago.");

            foreach (PagoVenta pago in venta.Pagos)
            {
                if (pago.Id_MetodoPago <= 0)
                    throw new ReglaNegocioException("Uno de los pagos no tiene método de pago.");

                if (pago.Importe <= 0)
                    throw new ReglaNegocioException("Cada pago debe tener un importe mayor a cero.");
            }

            if (venta.TotalPagos != venta.TotalNeto)
                throw new ReglaNegocioException("La suma de los pagos ($" + venta.TotalPagos.ToString("N2") + ") no coincide con el total de la venta ($" + venta.TotalNeto.ToString("N2") + ").");
        }
    }
}
