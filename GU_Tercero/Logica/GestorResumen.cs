using Datos;
using Datos.Entidades;

namespace Logica
{
    public class GestorResumen
    {
        public const decimal PORCENTAJE_COMISION_TECNICO = 0.10m;

        private readonly ResumenDAO resumenDAO = new ResumenDAO();

        public ResumenDiario ObtenerResumenDiario()
        {
            return resumenDAO.ObtenerResumenDiario();
        }

        public ResumenTecnico ObtenerResumenTecnico(int idTecnico)
        {
            return resumenDAO.ObtenerResumenTecnico(idTecnico);
        }

        public decimal CalcularComisionTecnico(decimal totalReparaciones)
        {
            return totalReparaciones * PORCENTAJE_COMISION_TECNICO;
        }

        public static string TextoPorcentajeComision()
        {
            return (PORCENTAJE_COMISION_TECNICO * 100).ToString("0.##") + "%";
        }
    }
}
