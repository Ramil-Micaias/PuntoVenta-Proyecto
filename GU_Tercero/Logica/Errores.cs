using Microsoft.Data.SqlClient;

namespace Logica
{
    // Decide que mensaje ve el usuario segun el tipo de error, y registra los errores tecnicos
    public static class Errores
    {
        public const string MENSAJE_GENERAL =
            "No se pudo completar la operación por un problema del sistema. Intente nuevamente y, si el problema continúa, comuníquese con el administrador.";

        // los procedimientos almacenados avisan las reglas del negocio con RAISERROR, que llega con este numero
        private const int NUMERO_ERROR_DE_SP = 50000;

        // archivo donde queda el detalle tecnico completo de los errores
        public static readonly string ARCHIVO_ERRORES = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AplBigStore", "errores.log");

        // Mensaje para mostrar en pantalla:
        // - reglas del negocio y validaciones: el mensaje tal cual
        // - errores tecnicos: se registran (archivo + bitacora) y se muestra un mensaje general,
        //   asi el usuario no ve textos de SQL Server, nombres de tablas ni datos de conexion
        public static string MensajeParaUsuario(Exception ex)
        {
            if (ex is ReglaNegocioException)
                return ex.Message;

            SqlException? errorSql = ex as SqlException;

            if (errorSql != null && errorSql.Number == NUMERO_ERROR_DE_SP)
                return ex.Message;

            Registrar(ex);
            return MENSAJE_GENERAL;
        }

        // registra un error tecnico: el detalle completo va al archivo y un aviso a la bitacora
        public static void Registrar(Exception ex)
        {
            RegistrarEnArchivo(ex.ToString());
            GestorBitacora.Registrar(GestorBitacora.SISTEMA,
                "Error técnico (" + ex.GetType().Name + "). El detalle quedó en el archivo de errores.", GestorBitacora.CRITICA);
        }

        // agrega el texto con fecha y hora al archivo de errores
        public static void RegistrarEnArchivo(string texto)
        {
            try
            {
                Directory.CreateDirectory(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AplBigStore"));
                File.AppendAllText(ARCHIVO_ERRORES,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " - " + texto + Environment.NewLine + Environment.NewLine);
            }
            catch (IOException)
            {
                // si tampoco se puede escribir el archivo ya no queda otro lugar donde dejarlo
            }
            catch (UnauthorizedAccessException)
            {
                // idem: sin permiso para escribir en la carpeta del usuario
            }
        }
    }
}
