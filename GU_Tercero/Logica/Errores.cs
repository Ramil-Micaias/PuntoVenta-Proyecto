using Microsoft.Data.SqlClient;

namespace Logica
{
    // decide que mensaje ve el usuario segun el tipo de error y guarda los errores tecnicos en un archivo
    public static class Errores
    {
        public const string MENSAJE_BASE_DE_DATOS =
            "No se pudo completar la operación por un problema con la base de datos. Intente nuevamente y, si el problema continúa, comuníquese con el administrador.";

        public const string MENSAJE_GENERAL =
            "Ocurrió un error inesperado. Intente nuevamente y, si el problema continúa, comuníquese con el administrador.";

        // los sp avisan las reglas del negocio con RAISERROR, que llega con este numero
        private const int NUMERO_ERROR_DE_SP = 50000;

        // archivo donde quedan los errores tecnicos y los movimientos que no se pudieron guardar en la bitacora
        public static readonly string ARCHIVO_ERRORES = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AplBigStore", "errores.log");

        // mensaje para mostrar: las reglas del negocio se muestran tal cual; los errores tecnicos
        // (texto de SQL Server, nombres de tablas, conexion) se guardan en el archivo y se muestra un mensaje general
        public static string MensajeParaUsuario(Exception ex)
        {
            if (ex is ReglaNegocioException)
                return ex.Message;

            if (ex is SqlException sql)
            {
                if (sql.Number == NUMERO_ERROR_DE_SP)
                    return sql.Message;

                Registrar(ex);
                return MENSAJE_BASE_DE_DATOS;
            }

            // los Exception comunes los tiran las validaciones de la capa de datos con un mensaje para el usuario
            if (ex.GetType() == typeof(Exception))
                return ex.Message;

            Registrar(ex);
            return MENSAJE_GENERAL;
        }

        // guarda el error en el archivo de errores
        public static void Registrar(Exception ex)
        {
            RegistrarTexto(ex.GetType().Name + ": " + ex.Message + Environment.NewLine + ex.StackTrace);
        }

        // agrega una linea con fecha y hora al archivo de errores
        public static void RegistrarTexto(string texto)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ARCHIVO_ERRORES)!);
                File.AppendAllText(ARCHIVO_ERRORES,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " - " + texto + Environment.NewLine);
            }
            catch (IOException)
            {
                // si tampoco se puede escribir el archivo no hay otro lugar donde dejarlo
            }
            catch (UnauthorizedAccessException)
            {
                // idem: sin permiso de escritura en la carpeta del usuario
            }
        }
    }
}
