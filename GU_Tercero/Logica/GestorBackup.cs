using Datos;
using Microsoft.Data.SqlClient;
using System;
using System.IO;

namespace Logica
{
    public class GestorBackup
    {
        public const string CARPETA_POR_DEFECTO = @"C:\BackupsAplBigStore";

        private readonly BackupDAO backupDAO = new BackupDAO();

        public string ObtenerCarpetaPorDefecto()
        {
            try
            {
                Directory.CreateDirectory(CARPETA_POR_DEFECTO);
            }
            catch (IOException ex)
            {
                // si no se puede crear la carpeta se registra; al generar el backup se avisa que no existe
                Errores.Registrar(ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                Errores.Registrar(ex);
            }
            return CARPETA_POR_DEFECTO;
        }

        public string GenerarBackup(string carpeta)
        {
            if (string.IsNullOrWhiteSpace(carpeta))
                throw new ReglaNegocioException("Debe elegir la carpeta donde guardar el backup.");

            if (!Directory.Exists(carpeta))
                throw new ReglaNegocioException("La carpeta elegida no existe.");

            try
            {
                var (ruta, tamanioBytes) = backupDAO.GenerarBackup(carpeta);

                decimal megas = Math.Round(tamanioBytes / 1024m / 1024m, 2);
                GestorBitacora.Registrar(GestorBitacora.BACKUP, "Backup de la base de datos generado.", GestorBitacora.INFORMATIVA, null,
                    new System.Collections.Generic.Dictionary<string, object?> { ["Archivo"] = ruta, ["Tamanio_MB"] = megas });
                return "Backup generado: " + Path.GetFileName(ruta) + " (" + megas + " MB).";
            }
            catch (SqlException ex)
            {
                GestorBitacora.Registrar(GestorBitacora.BACKUP, "Error al generar el backup en " + carpeta + ".", GestorBitacora.CRITICA);

                if (ex.Message.Contains("error 5"))
                    throw new ReglaNegocioException("SQL Server no tiene permiso para escribir en esa carpeta. Elija otra, por ejemplo " + CARPETA_POR_DEFECTO + ".");

                if (ex.Message.Contains("error 112"))
                    throw new ReglaNegocioException("No hay espacio suficiente en el disco para guardar el backup.");

                Errores.Registrar(ex);
                throw new ReglaNegocioException("No se pudo generar el backup. El detalle del error quedó registrado para el administrador.");
            }
        }
    }
}
