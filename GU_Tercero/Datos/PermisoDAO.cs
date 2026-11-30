using Microsoft.Data.SqlClient;
using System.Data;

namespace Datos
{
    public class PermisoDAO
    {
        // codigos de los permisos que tiene el usuario (los de su rol y los que se le dieron a el)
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
    }
}
