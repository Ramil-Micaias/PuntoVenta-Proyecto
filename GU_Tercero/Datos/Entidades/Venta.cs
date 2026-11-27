using System;
using System.Collections.Generic;

namespace Datos.Entidades
{
    // venta con su detalle y sus pagos
    public class Venta
    {
        public int Id_Venta { get; set; }
        public string? Numero_Factura { get; set; }
        public int Id_Usuario_Vendedor { get; set; }
        public int Id_MetodoPago { get; set; }
        public decimal DescuentoPorcentaje { get; set; }
        public decimal Descuento { get; set; }
        public decimal Total { get; set; }

        public DateTime Fecha_Venta { get; set; } = DateTime.Now;

        public List<DetalleVenta> Detalle { get; set; } = new List<DetalleVenta>();

        public List<PagoVenta> Pagos { get; set; } = new List<PagoVenta>();

        // suma de los productos sin descuento
        public decimal Subtotal
        {
            get
            {
                decimal subtotal = 0;

                foreach (DetalleVenta item in Detalle)
                {
                    subtotal += item.Subtotal;
                }

                return subtotal;
            }
        }

        // subtotal menos el descuento
        public decimal TotalNeto
        {
            get
            {
                return Subtotal - CalcularDescuento(Subtotal, DescuentoPorcentaje);
            }
        }

        // suma de los pagos cargados
        public decimal TotalPagos
        {
            get
            {
                decimal total = 0;

                foreach (PagoVenta pago in Pagos)
                {
                    total += pago.Importe;
                }

                return total;
            }
        }

        // calcula el descuento redondeado a 2 decimales
        public static decimal CalcularDescuento(decimal subtotal, decimal porcentaje)
        {
            return Math.Round(subtotal * porcentaje / 100, 2, MidpointRounding.AwayFromZero);
        }
    }
}
