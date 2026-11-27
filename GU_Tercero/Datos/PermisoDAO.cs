using Microsoft.Data.SqlClient;
using System.Data;

namespace Datos
{
    // acceso a datos de los permisos de los usuarios
    public class PermisoDAO
    {
        // codigos de los permisos que tiene el usuario (los de su rol y los suyos propios)
        public List<string> ObtenerPermisosUsuario(int idUsuario)
        {
            List<string> permisos = new List<string>();

            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_ObtenerPermisosUsuario", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = idUsuario;

                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        permisos.Add(reader["Codigo"].ToString() ?? string.Empty);
                    }
                }
            }

            return permisos;
        }

        // true si despues del cambio sigue habiendo algun usuario activo con ese permiso
        // (rol, activo o bloqueado en null mantienen el valor actual)
        public bool QuedaUsuarioConPermiso(int idUsuario, string codigo, int? idRol, bool? activo, bool? bloqueado)
        {
            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_QuedaUsuarioConPermiso", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = idUsuario;
                cmd.Parameters.Add("@Codigo", SqlDbType.NVarChar, 100).Value = codigo;
                cmd.Parameters.Add("@Id_Rol", SqlDbType.Int).Value = (object?)idRol ?? DBNull.Value;
                cmd.Parameters.Add("@Activo", SqlDbType.Bit).Value = (object?)activo ?? DBNull.Value;
                cmd.Parameters.Add("@Bloqueado", SqlDbType.Bit).Value = (object?)bloqueado ?? DBNull.Value;

                conn.Open();
                object? resultado = cmd.ExecuteScalar();
                return resultado == null || resultado == DBNull.Value || Convert.ToBoolean(resultado);
            }
        }
    }
}
