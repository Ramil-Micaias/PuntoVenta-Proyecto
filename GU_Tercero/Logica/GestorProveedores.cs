using Datos;
using Datos.Entidades;
using System;
using System.Data;

namespace Logica
{
    // logica de proveedores
    public class GestorProveedores
    {
        private readonly ProveedoresDAO proveedoresDAO = new ProveedoresDAO();

        // valida y da de alta el proveedor
        public bool RegistrarProveedor(Proveedor proveedor)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_PROVEEDORES);

            ValidarProveedor(proveedor);
            bool reactivado = proveedoresDAO.RegistrarProveedor(proveedor);

            GestorBitacora.Registrar(GestorBitacora.PROVEEDORES,
                (reactivado ? "Reactivación del proveedor " : "Alta del proveedor ") + proveedor.Razon_Social + ".",
                GestorBitacora.INFORMATIVA, null, GestorBitacora.EstadoDeObjeto(proveedor));

            return reactivado;
        }

        // valida y modifica el proveedor
        public void ModificarProveedor(Proveedor proveedor)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_PROVEEDORES);

            if (proveedor.Id_Proveedor <= 0)
                throw new ReglaNegocioException("Debe seleccionar un proveedor válido para modificar.");

            ValidarProveedor(proveedor);

            var antes = GestorBitacora.EstadoDeFila(proveedoresDAO.ObtenerTodosProveedores(), "Id_Proveedor", proveedor.Id_Proveedor);

            proveedoresDAO.ModificarProveedor(proveedor);

            GestorBitacora.RegistrarCambios(GestorBitacora.PROVEEDORES, "Modificación del proveedor " + proveedor.Razon_Social + ".",
                GestorBitacora.ADVERTENCIA, antes,
                GestorBitacora.EstadoDeFila(proveedoresDAO.ObtenerTodosProveedores(), "Id_Proveedor", proveedor.Id_Proveedor));
        }

        // baja logica del proveedor
        public void InactivarProveedor(int idProveedor)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_PROVEEDORES);

            if (idProveedor <= 0)
                throw new ReglaNegocioException("Debe seleccionar un proveedor válido.");

            var antes = GestorBitacora.EstadoDeFila(proveedoresDAO.ObtenerTodosProveedores(), "Id_Proveedor", idProveedor);

            proveedoresDAO.InactivarProveedor(idProveedor);

            GestorBitacora.RegistrarCambios(GestorBitacora.PROVEEDORES, "Baja del proveedor " + antes?["Razon_Social"] + ".",
                GestorBitacora.ADVERTENCIA, antes,
                GestorBitacora.EstadoDeFila(proveedoresDAO.ObtenerTodosProveedores(), "Id_Proveedor", idProveedor));
        }

        // vuelve a activar el proveedor
        public void ActivarProveedor(int idProveedor)
        {
            Sesion.ExigirPermiso(CodigosPermiso.GESTION_PROVEEDORES);

            if (idProveedor <= 0)
                throw new ReglaNegocioException("Debe seleccionar un proveedor válido.");

            DataTable todos = proveedoresDAO.ObtenerTodosProveedores();
            var antes = GestorBitacora.EstadoDeFila(todos, "Id_Proveedor", idProveedor);
            string razonSocial = antes?["Razon_Social"]?.ToString() ?? "";

            foreach (DataRow fila in todos.Rows)
            {
                bool otroActivo = Convert.ToInt32(fila["Id_Proveedor"]) != idProveedor
                    && fila["Activo"] != DBNull.Value && Convert.ToBoolean(fila["Activo"]);

                if (otroActivo && string.Equals(fila["Razon_Social"]?.ToString(), razonSocial, StringComparison.OrdinalIgnoreCase))
                    throw new ReglaNegocioException("Ya existe otro proveedor activo con la razón social \"" + razonSocial + "\".");
            }

            proveedoresDAO.ReactivarProveedor(idProveedor);

            GestorBitacora.RegistrarCambios(GestorBitacora.PROVEEDORES, "Activación del proveedor " + razonSocial + ".",
                GestorBitacora.ADVERTENCIA, antes,
                GestorBitacora.EstadoDeFila(proveedoresDAO.ObtenerTodosProveedores(), "Id_Proveedor", idProveedor));
        }

        // activos e inactivos
        public DataTable ObtenerTodosProveedores()
        {
            return proveedoresDAO.ObtenerTodosProveedores();
        }

        // controla razon social, CUIT, telefono y correo
        private void ValidarProveedor(Proveedor proveedor)
        {
            if (proveedor == null)
                throw new ReglaNegocioException("El proveedor no puede ser nulo.");

            if (string.IsNullOrWhiteSpace(proveedor.Razon_Social))
                throw new ReglaNegocioException("La razón social es obligatoria.");

            proveedor.Razon_Social = proveedor.Razon_Social.Trim();

            if (proveedor.Razon_Social.Length > 100)
                throw new ReglaNegocioException("La razón social no puede exceder los 100 caracteres.");

            if (!string.IsNullOrWhiteSpace(proveedor.CUIT))
            {
                if (!Validaciones.EsCuitValido(proveedor.CUIT, out string cuitNormalizado))
                    throw new ReglaNegocioException("El CUIT no es válido. Debe tener 11 números (por ejemplo 30-12345678-9) y el dígito verificador correcto.");

                proveedor.CUIT = cuitNormalizado;
            }
            else
            {
                proveedor.CUIT = null;
            }

            if (!string.IsNullOrWhiteSpace(proveedor.Telefono))
            {
                proveedor.Telefono = proveedor.Telefono.Trim();
                if (proveedor.Telefono.Length > 30)
                    throw new ReglaNegocioException("El teléfono no puede exceder los 30 caracteres.");

                if (!Validaciones.EsTelefonoValido(proveedor.Telefono))
                    throw new ReglaNegocioException("El teléfono no es válido. Use solo números (puede llevar espacios, guiones, + o paréntesis) y entre 8 y 15 dígitos.");
            }
            else
            {
                proveedor.Telefono = null;
            }

            if (!string.IsNullOrWhiteSpace(proveedor.Email))
            {
                proveedor.Email = proveedor.Email.Trim();
                if (proveedor.Email.Length > 100)
                    throw new ReglaNegocioException("El email no puede exceder los 100 caracteres.");

                if (!Validaciones.EsEmailValido(proveedor.Email))
                    throw new ReglaNegocioException("El email no es válido. Debe tener el formato nombre@dominio.com.");
            }
            else
            {
                proveedor.Email = null;
            }

            if (!string.IsNullOrWhiteSpace(proveedor.Direccion))
            {
                proveedor.Direccion = proveedor.Direccion.Trim();
                if (proveedor.Direccion.Length > 150)
                    throw new ReglaNegocioException("La dirección no puede exceder los 150 caracteres.");
            }
            else
            {
                proveedor.Direccion = null;
            }
        }
    }
}
