using Datos.Entidades;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;

namespace Datos
{
    // acceso a datos de ventas
    public class VentaDAO
    {
        // guarda la venta con su detalle y pagos en un solo sp y devuelve los totales
        public ResultadoOperacion RegistrarVenta(Venta venta)
        {
            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_RegistrarVenta", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Numero_Factura", SqlDbType.NVarChar, 20)
                    .Value = string.IsNullOrWhiteSpace(venta.Numero_Factura)
                        ? DBNull.Value
                        : venta.Numero_Factura.Trim();

                cmd.Parameters.Add("@Id_Usuario", SqlDbType.Int)
                    .Value = venta.Id_Usuario_Vendedor;

                cmd.Parameters.Add("@Id_MetodoPago", SqlDbType.Int)
                    .Value = venta.Id_MetodoPago;

                // el importe del descuento ya viene calculado por la capa de negocio
                cmd.Parameters.Add("@Descuento", SqlDbType.Decimal)
                    .Value = venta.Descuento;

                cmd.Parameters["@Descuento"].Precision = 12;
                cmd.Parameters["@Descuento"].Scale = 2;

                cmd.Parameters.Add("@Fecha", SqlDbType.DateTime)
                    .Value = venta.Fecha_Venta;

                // el detalle y los pagos se mandan como json
                cmd.Parameters.Add("@Detalles", SqlDbType.NVarChar, -1)
                    .Value = SerializarDetalle(venta);

                cmd.Parameters.Add("@Pagos", SqlDbType.NVarChar, -1)
                    .Value = venta.Pagos.Count == 0
                        ? DBNull.Value
                        : SerializarPagos(venta);

                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new ResultadoOperacion
                        {
                            Id_Operacion = Convert.ToInt32(reader["Id_Venta"]),
                            Comprobante = reader["Numero_Comprobante"] == DBNull.Value
                                ? null
                                : reader["Numero_Comprobante"].ToString(),
                            Subtotal = Convert.ToDecimal(reader["Subtotal"]),
                            Descuento = Convert.ToDecimal(reader["Descuento"]),
                            Total = Convert.ToDecimal(reader["Total"])
                        };
                    }
                }
            }

            throw new Exception("La venta no pudo registrarse. Intente nuevamente.");
        }

        // precio de venta actual de cada producto (Id_Producto -> precio)
        public Dictionary<int, decimal> ObtenerPreciosVenta(IEnumerable<int> idsProductos)
        {
            Dictionary<int, decimal> precios = new Dictionary<int, decimal>();

            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_ObtenerPreciosVenta", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Ids", SqlDbType.NVarChar, -1)
                    .Value = JsonSerializer.Serialize(idsProductos);

                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        precios[Convert.ToInt32(reader["Id_Producto"])] = Convert.ToDecimal(reader["Precio_Venta"]);
                    }
                }
            }

            return precios;
        }

        // arma el json con los productos vendidos
        private static string SerializarDetalle(Venta venta)
        {
            List<object> items = new List<object>();

            foreach (DetalleVenta item in venta.Detalle)
            {
                items.Add(new
                {
                    item.Id_Producto,
                    item.Cantidad,
                    Precio = item.Precio_Unitario
                });
            }

            return JsonSerializer.Serialize(items);
        }

        // arma el json con los pagos (puede haber varios medios)
        private static string SerializarPagos(Venta venta)
        {
            List<object> pagos = new List<object>();

            foreach (PagoVenta pago in venta.Pagos)
            {
                pagos.Add(new
                {
                    pago.Id_MetodoPago,
                    pago.Importe
                });
            }

            return JsonSerializer.Serialize(pagos);
        }
    }
}
