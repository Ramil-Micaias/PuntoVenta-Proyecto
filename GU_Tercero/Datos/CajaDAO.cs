using Datos.Entidades;
using Microsoft.Data.SqlClient;
using System;
using System.Data;

namespace Datos
{
    // acceso a datos de la caja diaria
    public class CajaDAO
    {
        // trae la caja abierta, si no hay ninguna devuelve null
        public Caja? ObtenerCajaActual()
        {
            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_ObtenerCajaActual", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                conn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        return new Caja
                        {
                            Id_Caja = Convert.ToInt32(dr["Id_Caja"]),
                            Fecha_Apertura = Convert.ToDateTime(dr["Fecha_Apertura"]),
                            Saldo_Inicial = Convert.ToDecimal(dr["Saldo_Inicial"]),
                            Abierta = Convert.ToBoolean(dr["Abierta"]),
                            Fecha_Cierre = dr["Fecha_Cierre"] == DBNull.Value
                                ? null
                                : Convert.ToDateTime(dr["Fecha_Cierre"]),
                            Usuario_Apertura = dr["Usuario_Apertura"].ToString() ?? string.Empty,
                            Ingresos = Convert.ToDecimal(dr["Ingresos"]),
                            Egresos = Convert.ToDecimal(dr["Egresos"]),
                            Saldo_Disponible = Convert.ToDecimal(dr["Saldo_Disponible"])
                        };
                    }
                }
            }

            return null;
        }

        // movimientos de una caja (ingresos, egresos y ventas)
        public DataTable ListarMovimientos(int idCaja)
        {
            DataTable tabla = new DataTable();

            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_ListarMovimientosCaja", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Id_Caja", idCaja);

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(tabla);
            }

            return tabla;
        }

        // abre la caja del dia con el saldo inicial
        public void AbrirCaja(int idUsuario, decimal saldoInicial)
        {
            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_AbrirCaja", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = idUsuario;
                cmd.Parameters.Add("@Saldo_Inicial", SqlDbType.Decimal).Value = saldoInicial;
                cmd.Parameters["@Saldo_Inicial"].Precision = 12;
                cmd.Parameters["@Saldo_Inicial"].Scale = 2;

                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // cierra la caja y devuelve el saldo final que calcula el sp
        public decimal CerrarCaja(int idCaja, int idUsuario)
        {
            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_CerrarCaja", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Id_Caja", SqlDbType.Int).Value = idCaja;
                cmd.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = idUsuario;

                conn.Open();
                return Convert.ToDecimal(cmd.ExecuteScalar());
            }
        }

        // cajas abiertas entre dos fechas, para el historial
        public DataTable ListarCajas(DateTime desde, DateTime hasta)
        {
            DataTable tabla = new DataTable();

            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_ListarCajas", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@Desde", SqlDbType.Date).Value = desde.Date;
                cmd.Parameters.Add("@Hasta", SqlDbType.Date).Value = hasta.Date;

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(tabla);
            }

            return tabla;
        }

        // todos los movimientos de un periodo, se puede filtrar por medio de pago
        public DataTable ListarMovimientosPeriodo(DateTime desde, DateTime hasta, int? idMetodoPago)
        {
            DataTable tabla = new DataTable();

            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_ListarMovimientosPeriodo", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@Desde", SqlDbType.DateTime).Value = desde;
                cmd.Parameters.Add("@Hasta", SqlDbType.DateTime).Value = hasta;
                cmd.Parameters.Add("@Id_MetodoPago", SqlDbType.Int).Value =
                    idMetodoPago.HasValue ? idMetodoPago.Value : DBNull.Value;

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(tabla);
            }

            return tabla;
        }

        // vuelve a abrir una caja que ya estaba cerrada
        public void ReabrirCaja(int idCaja, int idUsuario)
        {
            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_ReabrirCaja", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Id_Caja", SqlDbType.Int).Value = idCaja;
                cmd.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = idUsuario;

                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // guarda un ingreso o egreso manual y devuelve el saldo actualizado
        public decimal RegistrarMovimiento(MovimientoCaja movimiento)
        {
            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_RegistrarMovimientoCaja", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Id_Caja", SqlDbType.Int).Value = movimiento.Id_Caja;
                cmd.Parameters.Add("@Tipo", SqlDbType.NVarChar, 10).Value = movimiento.Tipo;
                cmd.Parameters.Add("@Importe", SqlDbType.Decimal).Value = movimiento.Importe;
                cmd.Parameters["@Importe"].Precision = 12;
                cmd.Parameters["@Importe"].Scale = 2;
                cmd.Parameters.Add("@Motivo", SqlDbType.NVarChar, 200).Value = movimiento.Motivo.Trim();
                cmd.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = movimiento.Id_Usuario;

                conn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        return Convert.ToDecimal(dr["Saldo_Disponible"]);
                    }
                }
            }

            throw new Exception("El movimiento no pudo registrarse. Intente nuevamente.");
        }
    }
}
