using Microsoft.Data.SqlClient;
using System.Data;

namespace Datos
{
    public class PermisoDAO
    {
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
                        permisos.Add(reader["Codigo"].ToString());
                    }
                }
            }

            return permisos;
        }

        public bool QuedaUsuarioQueAdministre(int idUsuario, int? idRol, bool? activo, bool? bloqueado)
        {
            using (SqlConnection conn = new SqlConnection(ConexionBD.cadenaConexion))
            {
                SqlCommand cmd = new SqlCommand("sp_QuedaUsuarioQueAdministre", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = idUsuario;

                cmd.Parameters.Add("@Id_Rol", SqlDbType.Int).Value = DBNull.Value;
                cmd.Parameters.Add("@Activo", SqlDbType.Bit).Value = DBNull.Value;
                cmd.Parameters.Add("@Bloqueado", SqlDbType.Bit).Value = DBNull.Value;

                if (idRol.HasValue)
                    cmd.Parameters["@Id_Rol"].Value = idRol.Value;
                if (activo.HasValue)
                    cmd.Parameters["@Activo"].Value = activo.Value;
                if (bloqueado.HasValue)
                    cmd.Parameters["@Bloqueado"].Value = bloqueado.Value;

                conn.Open();
                return Convert.ToBoolean(cmd.ExecuteScalar());
            }
        }
    }
}
