using Logica;
using System;
using System.Windows.Forms;

namespace Vista
{
    // alta de un equipo para un cliente
    public partial class FormNuevoEquipo : Form
    {
        private int idCliente;

        // id del equipo guardado
        public int IdEquipoNuevo { get; private set; }

        // recibe el cliente al que se le carga el equipo
        public FormNuevoEquipo(int idCliente, string nombreCliente)
        {
            InitializeComponent();

            this.idCliente = idCliente;
            lblCliente.Text = "Cliente: " + nombreCliente;
            cmbTipo.SelectedIndex = 0;
        }

        // valida y guarda el equipo
        private void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                GestorTaller gestor = new GestorTaller();

                IdEquipoNuevo = gestor.RegistrarEquipo(
                    idCliente,
                    cmbTipo.Text,
                    txtMarca.Text,
                    txtModelo.Text,
                    txtSerie.Text,
                    txtImei.Text,
                    txtColor.Text
                );

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    Errores.MensajeParaUsuario(ex),
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }
    }
}
