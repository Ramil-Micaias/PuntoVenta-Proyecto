using Datos.Entidades;
using System.Data;

namespace Logica
{
    public static class CalculosOperacion
    {
        public static decimal CalcularSubtotal(int cantidad, decimal precio)
        {
            return cantidad * precio;
        }

        public static decimal SumarImportes(DataTable tabla, string columna)
        {
            decimal total = 0;

            foreach (DataRow fila in tabla.Rows)
            {
                total += Convert.ToDecimal(fila[columna]);
            }

            return total;
        }

        public static int SumarCantidades(DataTable tabla, string columna)
        {
            int total = 0;

            foreach (DataRow fila in tabla.Rows)
            {
                total += Convert.ToInt32(fila[columna]);
            }

            return total;
        }

        public static decimal CalcularTotalNeto(decimal subtotal, decimal porcentajeDescuento)
        {
            return subtotal - Venta.CalcularDescuento(subtotal, porcentajeDescuento);
        }

        public static decimal CalcularFalta(decimal total, decimal pagado)
        {
            return total - pagado;
        }

        public static void ValidarStock(string producto, int disponible, int pedido)
        {
            if (pedido > disponible)
                throw new ReglaNegocioException(
                    "Stock insuficiente para \"" + producto + "\".\n" +
                    "Stock disponible: " + disponible + " unidades. Cantidad solicitada: " + pedido + ".");
        }

        public static decimal ValidarImportePago(decimal importe, decimal falta)
        {
            if (importe <= 0)
                throw new ReglaNegocioException("Ingrese un importe mayor a cero.");

            importe = Math.Round(importe, 2, MidpointRounding.AwayFromZero);

            if (importe > falta)
                throw new ReglaNegocioException("El importe supera lo que falta pagar (" + falta.ToString("N2") + ").");

            return importe;
        }

        public static void ValidarPagosCompletos(int cantidadPagos, decimal total, decimal pagado, string operacion)
        {
            if (cantidadPagos > 0 && pagado != total)
                throw new ReglaNegocioException(
                    "La suma de los pagos ($" + pagado.ToString("N2") + ") no coincide con el total de la " + operacion +
                    " ($" + total.ToString("N2") + ").\nAjuste los pagos o quítelos para cobrar todo con un solo método.");
        }
    }
}
