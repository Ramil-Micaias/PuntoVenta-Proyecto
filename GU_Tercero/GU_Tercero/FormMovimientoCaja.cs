using Datos.Entidades;
using Logica;
using System;
using System.Globalization;
using System.Windows.Forms;

namespace Vista
{
    // ventana para registrar un ingreso o egreso de caja
    public partial class FormMovimientoCaja : Form
    {
        private readonly GestorCaja gestorCaja = new GestorCaja();
        private readonly Caja caja;
        private readonly Usuario usuario;

        // recibe la caja abierta y el usuario
        public FormMovimientoCaja(Caja caja, Usuario usuario)
        {
            InitializeComponent();

            this.caja = caja;
            this.usuario = usuario;

            lblSaldo.Text = "Saldo disponible: $" + caja.Saldo_Disponible.ToString("N2");

            this.btnGuardar.Click += btnGuardar_Click;
            this.btnCancelar.Click += btnCancelar_Click;
        }

        // valida el importe y el motivo y guarda el movimiento
        private void Guardar()
        {
            if (!rbIngreso.Checked && !rbEgreso.Checked)
            {
                Avisar("Debe seleccionar el tipo de movimiento (Ingreso o Egreso).");
                rbIngreso.Focus();
                return;
            }

            if (!IntentarParsearDecimal(txtImporte.Text, out decimal importe) || importe <= 0)
            {
                Avisar("El importe debe ser un número mayor a cero.");
                txtImporte.Focus();
                return;
            }

            MovimientoCaja movimiento = new MovimientoCaja
            {
                Id_Caja = caja.Id_Caja,
                Tipo = rbIngreso.Checked ? MovimientoCaja.INGRESO : MovimientoCaja.EGRESO,
                Importe = importe,
                Motivo = txtMotivo.Text,
                Id_Usuario = usuario.Id_Usuario,
                Fecha = DateTime.Now
            };

            try
            {
                gestorCaja.RegistrarMovimiento(movimiento, caja.Saldo_Disponible);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                Avisar(Errores.MensajeParaUsuario(ex));
            }
        }

        // muestra un aviso
        private static void Avisar(string mensaje)
        {
            MessageBox.Show(mensaje, "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // convierte el texto a numero aceptando coma o punto
        private static bool IntentarParsearDecimal(string texto, out decimal valor)
        {
            valor = 0;
            texto = (texto ?? string.Empty).Trim().Replace("$", string.Empty).Trim();

            if (texto.Length == 0)
            {
                return false;
            }

            if (decimal.TryParse(texto, NumberStyles.Number, CultureInfo.CurrentCulture, out valor))
            {
                return true;
            }

            return decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out valor);
        }

        // boton Guardar
        private void btnGuardar_Click(object? sender, EventArgs e)
        {
            Guardar();
        }

        // cierra sin guardar
        private void btnCancelar_Click(object? sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
