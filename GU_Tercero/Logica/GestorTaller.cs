using Datos;
using Datos.Entidades;
using System;
using System.Data;

namespace Logica
{
    public class GestorTaller
    {
        private readonly TallerDAO tallerDAO = new TallerDAO();

        // codigos fijos de los estados de la orden (columna Codigo de EstadoOrden).
        // Las reglas usan el codigo y no el nombre, asi el nombre se puede cambiar en la base sin romperlas
        public const string ESTADO_INGRESADO = "INGRESADO";
        public const string ESTADO_REPARADO = "REPARADO";
        public const string ESTADO_ENTREGADO = "ENTREGADO";
        public const string ESTADO_CANCELADO = "CANCELADO";

        // total del presupuesto: repuestos mas mano de obra
        public static decimal CalcularTotalOrden(decimal totalRepuestos, decimal manoDeObra)
        {
            return totalRepuestos + manoDeObra;
        }

        // una orden entregada o cancelada ya no se puede modificar
        public static bool EstaCerrada(string codigoEstado)
        {
            return codigoEstado == ESTADO_ENTREGADO || codigoEstado == ESTADO_CANCELADO;
        }

        // la orden esta vencida si paso la fecha prometida y todavia no se termino
        public static bool EstaVencida(object prometida, object codigoEstado)
        {
            if (prometida == null || prometida == DBNull.Value)
                return false;

            string codigo = Convert.ToString(codigoEstado);

            if (codigo == ESTADO_REPARADO || EstaCerrada(codigo))
                return false;

            return Convert.ToDateTime(prometida).Date < DateTime.Today;
        }

        public DataTable ObtenerClientes()
        {
            return tallerDAO.ObtenerClientes();
        }

        public int RegistrarCliente(string apellido, string nombre, string dni, string telefono)
        {
            ValidarCliente(ref apellido, ref nombre, ref dni, ref telefono);

            return tallerDAO.InsertarCliente(apellido, nombre, dni, telefono);
        }

        public DataTable ObtenerCliente(int idCliente)
        {
            return tallerDAO.ObtenerCliente(idCliente);
        }

        public void ModificarCliente(int idCliente, string apellido, string nombre, string dni, string telefono)
        {
            if (idCliente <= 0)
                throw new ReglaNegocioException("Debe seleccionar un cliente.");

            ValidarCliente(ref apellido, ref nombre, ref dni, ref telefono);

            tallerDAO.ModificarCliente(idCliente, apellido, nombre, dni, telefono);
        }

        private static void ValidarCliente(ref string apellido, ref string nombre, ref string dni, ref string telefono)
        {
            apellido = (apellido ?? string.Empty).Trim();
            nombre = (nombre ?? string.Empty).Trim();
            dni = (dni ?? string.Empty).Trim();
            telefono = (telefono ?? string.Empty).Trim();

            if (apellido == "" || nombre == "")
                throw new ReglaNegocioException("El apellido y el nombre del cliente son obligatorios.");

            if (dni == "")
                throw new ReglaNegocioException("El DNI del cliente es obligatorio.");

            if (!SoloNumeros(dni) || dni.Length < 7 || dni.Length > 8)
                throw new ReglaNegocioException("El DNI debe tener 7 u 8 números, sin puntos.");

            if (telefono.Length > 15)
                throw new ReglaNegocioException("El teléfono no puede superar los 15 caracteres.");
        }

        public DataTable ObtenerEquipos(int idCliente)
        {
            return tallerDAO.ObtenerEquipos(idCliente);
        }

        public int RegistrarEquipo(int idCliente, string tipo, string marca, string modelo, string numeroSerie, string imei, string color)
        {
            if (idCliente <= 0)
                throw new ReglaNegocioException("Primero seleccione el cliente dueño del equipo.");

            tipo = (tipo ?? string.Empty).Trim();
            marca = (marca ?? string.Empty).Trim();
            modelo = (modelo ?? string.Empty).Trim();
            imei = (imei ?? string.Empty).Trim();

            if (tipo == "" || marca == "" || modelo == "")
                throw new ReglaNegocioException("El tipo, la marca y el modelo del equipo son obligatorios.");

            if (imei != "" && (!SoloNumeros(imei) || imei.Length != 15))
                throw new ReglaNegocioException("El IMEI debe tener 15 números.");

            return tallerDAO.InsertarEquipo(idCliente, tipo, marca, modelo, numeroSerie, imei, color);
        }

        public DataTable ObtenerTecnicos()
        {
            return tallerDAO.ObtenerTecnicos();
        }

        public DataTable ObtenerEstados()
        {
            return tallerDAO.ObtenerEstados();
        }

        public DataTable ObtenerRepuestos()
        {
            return tallerDAO.ObtenerRepuestos();
        }

        public ResultadoOperacion GuardarOrden(OrdenReparacion orden)
        {
            ValidarOrden(orden);
            return tallerDAO.GuardarOrden(orden);
        }

        public DataTable ConsultarOrdenes(string filtro, int? idEstado, int? idTecnico, bool soloPendientes, int? idUsuarioPropio = null)
        {
            return tallerDAO.ConsultarOrdenes(filtro, idEstado, idTecnico, soloPendientes, idUsuarioPropio);
        }

        public DataTable ObtenerOrden(int idOrden)
        {
            return tallerDAO.ObtenerOrden(idOrden);
        }

        public DataTable ObtenerRepuestosOrden(int idOrden)
        {
            return tallerDAO.ObtenerRepuestosOrden(idOrden);
        }

        public DataTable ObtenerHistorialOrden(int idOrden)
        {
            return tallerDAO.ObtenerHistorialOrden(idOrden);
        }

        private void ValidarOrden(OrdenReparacion orden)
        {
            if (orden == null)
                throw new ReglaNegocioException("La orden no puede ser nula.");

            if (orden.Id_Equipo <= 0)
                throw new ReglaNegocioException("Debe seleccionar el cliente y el equipo.");

            if (orden.Id_Estado <= 0)
                throw new ReglaNegocioException("Debe seleccionar el estado de la orden.");

            if (orden.Id_Usuario <= 0)
                throw new ReglaNegocioException("Debe iniciar sesión para guardar la orden.");

            if (string.IsNullOrWhiteSpace(orden.Falla_Declarada))
                throw new ReglaNegocioException("Debe describir la falla que informa el cliente.");

            orden.Falla_Declarada = orden.Falla_Declarada.Trim();

            if (orden.Falla_Declarada.Length > 500)
                throw new ReglaNegocioException("La falla declarada no puede superar los 500 caracteres.");

            if (orden.Diagnostico != null && orden.Diagnostico.Trim().Length > 500)
                throw new ReglaNegocioException("El diagnóstico no puede superar los 500 caracteres.");

            if (orden.Patron_Clave != null && orden.Patron_Clave.Trim().Length > 50)
                throw new ReglaNegocioException("El patrón o clave no puede superar los 50 caracteres.");

            if (orden.Costo_Mano_Obra < 0)
                throw new ReglaNegocioException("La mano de obra no puede ser negativa.");

            if (orden.Fecha_Prometida.HasValue)
            {
                DateTime registro = DateTime.Today;

                if (orden.Id_Orden > 0)
                {
                    DataTable existente = tallerDAO.ObtenerOrden(orden.Id_Orden);
                    if (existente.Rows.Count > 0 && existente.Rows[0]["Fecha_Ingreso"] != DBNull.Value)
                        registro = Convert.ToDateTime(existente.Rows[0]["Fecha_Ingreso"]).Date;
                }

                if (orden.Fecha_Prometida.Value.Date < registro)
                    throw new ReglaNegocioException("La fecha prometida no puede ser anterior a la fecha de registro de la orden (" + registro.ToString("dd/MM/yyyy") + ").");
            }

            foreach (DetalleOrdenRepuesto item in orden.Repuestos)
            {
                if (item.Cantidad <= 0)
                    throw new ReglaNegocioException("La cantidad de " + item.Repuesto + " debe ser mayor a cero.");

                if (item.Precio_Unitario < 0)
                    throw new ReglaNegocioException("El precio de " + item.Repuesto + " no puede ser negativo.");
            }
        }

        private static bool SoloNumeros(string texto)
        {
            foreach (char c in texto)
            {
                if (!char.IsDigit(c))
                    return false;
            }

            return true;
        }
    }
}
