using Datos.Entidades;
using System.Data;

namespace Logica
{
    // Cuentas y reglas que comparten las ventas, las compras y las ordenes del taller
    // (subtotales, totales, redondeos, stock y pagos). Las pantallas solo muestran y reciben datos.
    public static class CalculosOperacion
    {
        // subtotal de un renglon: cantidad por precio
        public static decimal CalcularSubtotal(int cantidad, decimal precio)
        {
            return cantidad * precio;
        }

        // suma una columna de importes de la tabla (subtotales del carrito, importes de los pagos, etc.)
        public static decimal SumarImportes(DataTable tabla, string columna)
        {
            decimal total = 0;

            foreach (DataRow fila in tabla.Rows)
            {
                total += Convert.ToDecimal(fila[columna]);
            }

            return total;
        }

        // suma las cantidades de la tabla
        public static int SumarCantidades(DataTable tabla, string columna)
        {
            int total = 0;

            foreach (DataRow fila in tabla.Rows)
            {
                total += Convert.ToInt32(fila[columna]);
            }

            return total;
        }

        // total de la venta: subtotal menos el descuento (el descuento se calcula en Venta)
        public static decimal CalcularTotalNeto(decimal subtotal, decimal porcentajeDescuento)
        {
            return subtotal - Venta.CalcularDescuento(subtotal, porcentajeDescuento);
        }

        // lo que falta pagar (si es negativo, los pagos superan el total)
        public static decimal CalcularFalta(decimal total, decimal pagado)
        {
            return total - pagado;
        }

        // no se puede pedir mas de lo que hay en stock
        public static void ValidarStock(string producto, int disponible, int pedido)
        {
            if (pedido > disponible)
                throw new ReglaNegocioException(
                    "Stock insuficiente para \"" + producto + "\".\n" +
                    "Stock disponible: " + disponible + " unidades. Cantidad solicitada: " + pedido + ".");
        }

        // valida el importe de un pago parcial y lo devuelve redondeado a 2 decimales
        public static decimal ValidarImportePago(decimal importe, decimal falta)
        {
            if (importe <= 0)
                throw new ReglaNegocioException("Ingrese un importe mayor a cero.");

            importe = Math.Round(importe, 2, MidpointRounding.AwayFromZero);

            if (importe > falta)
                throw new ReglaNegocioException("El importe supera lo que falta pagar (" + falta.ToString("N2") + ").");

            return importe;
        }

        // si se cargaron pagos, tienen que sumar exactamente el total
        public static void ValidarPagosCompletos(int cantidadPagos, decimal total, decimal pagado, string operacion)
        {
            if (cantidadPagos > 0 && pagado != total)
                throw new ReglaNegocioException(
                    "La suma de los pagos ($" + pagado.ToString("N2") + ") no coincide con el total de la " + operacion +
                    " ($" + total.ToString("N2") + ").\nAjuste los pagos o quítelos para cobrar todo con un solo método.");
        }
    }
}
