using Microsoft.Data.SqlClient;

namespace Logica
{
    public static class Errores
    {
        public const string MENSAJE_GENERAL =
            "No se pudo completar la operación por un problema del sistema. Intente nuevamente y, si el problema continúa, comuníquese con el administrador.";

        private const int NUMERO_ERROR_DE_SP = 50000;

        public static readonly string ARCHIVO_ERRORES = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AplBigStore", "errores.log");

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

        public static void Registrar(Exception ex)
        {
            RegistrarEnArchivo(ex.ToString());
            GestorBitacora.Registrar(GestorBitacora.SISTEMA,
                "Error técnico (" + ex.GetType().Name + "). El detalle quedó en el archivo de errores.", GestorBitacora.CRITICA);
        }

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
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
