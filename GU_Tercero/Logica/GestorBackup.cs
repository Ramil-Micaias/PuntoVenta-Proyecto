using Datos;
using Microsoft.Data.SqlClient;
using System;
using System.IO;

namespace Logica
{
    // logica del backup de la base de datos
    public class GestorBackup
    {
        // carpeta que se propone para guardar los backups
        public const string CARPETA_POR_DEFECTO = @"C:\BackupsAplBigStore";

        private readonly BackupDAO backupDAO = new BackupDAO();

        // crea la carpeta por defecto si no existe y la devuelve
        public string ObtenerCarpetaPorDefecto()
        {
            // si no se puede crear se propone igual: el usuario puede elegir otra carpeta,
            // y al generar el backup se le avisa si no se puede escribir. El motivo queda en el archivo de errores
            try
            {
                Directory.CreateDirectory(CARPETA_POR_DEFECTO);
            }
            catch (UnauthorizedAccessException ex)
            {
                Errores.Registrar(ex);
            }
            catch (IOException ex)
            {
                Errores.Registrar(ex);
            }
            return CARPETA_POR_DEFECTO;
        }

        // genera el backup, lo registra en la bitacora y devuelve el mensaje para mostrar
        public string GenerarBackup(string carpeta)
        {
            Sesion.ExigirPermiso(CodigosPermiso.CONFIGURACION);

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

                throw new ReglaNegocioException("No se pudo generar el backup: " + ex.Message);
            }
        }
    }
}
