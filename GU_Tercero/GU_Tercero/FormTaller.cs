using Datos.Entidades;
using Logica;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Vista;

namespace GU_Tercero
{
    public partial class FormTaller : Form
    {
        private readonly GestorTaller gestorTaller = new GestorTaller();
        private Usuario? usuarioLogueado;

        private readonly Color colorVencida = Color.FromArgb(254, 226, 226);

        public FormTaller()
        {
            InitializeComponent();
            Leyenda.Agregar(dgvOrdenes,
                (Leyenda.FONDO_ROJO, true, "Orden vencida (pasó la fecha prometida)"));

            this.Load += FormTaller_Load;
            this.btnBuscar.Click += btnBuscar_Click;
            this.txtBuscar.KeyDown += txtBuscar_KeyDown;
            this.chkSoloPendientes.CheckedChanged += Filtro_CheckedChanged;
            this.chkMisOrdenes.CheckedChanged += Filtro_CheckedChanged;
            this.btnNuevaOrden.Click += btnNuevaOrden_Click;
            this.btnVerOrden.Click += btnVerOrden_Click;
            this.btnVolver.Click += btnVolver_Click;
            this.dgvOrdenes.CellDoubleClick += dgvOrdenes_CellDoubleClick;
            this.dgvOrdenes.CellFormatting += dgvOrdenes_CellFormatting;
        }

        public FormTaller(Usuario? usuario) : this()
        {
            usuarioLogueado = usuario;
        }

        // los que trabajan como tecnicos pueden filtrar solo sus ordenes (sale del permiso, no del nombre del rol)
        private bool EsTecnico()
        {
            return Sesion.TienePermiso(CodigosPermiso.TECNICO_TALLER);
        }

        private void FormTaller_Load(object sender, EventArgs e)
        {
            Grillas.Configurar(dgvOrdenes);
            CargarFiltros();

            if (EsTecnico())
            {
                chkMisOrdenes.Visible = true;
                chkMisOrdenes.Checked = false;
            }

            CargarOrdenes();
            txtBuscar.Focus();
        }

        private void CargarFiltros()
        {
            try
            {
                DataTable estados = gestorTaller.ObtenerEstados();
                DataRow todos = estados.NewRow();
                todos["Id_Estado"] = DBNull.Value;
                todos["Nombre_Estado"] = "Todos";
                estados.Rows.InsertAt(todos, 0);

                cmbEstado.DisplayMember = "Nombre_Estado";
                cmbEstado.ValueMember = "Id_Estado";
                cmbEstado.DataSource = estados;

                DataTable tecnicos = gestorTaller.ObtenerTecnicos();
                DataRow todosTecnicos = tecnicos.NewRow();
                todosTecnicos["Id_Usuario"] = DBNull.Value;
                todosTecnicos["Tecnico"] = "Todos";
                tecnicos.Rows.InsertAt(todosTecnicos, 0);

                cmbTecnico.DisplayMember = "Tecnico";
                cmbTecnico.ValueMember = "Id_Usuario";
                cmbTecnico.DataSource = tecnicos;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al cargar los filtros: " + Errores.MensajeParaUsuario(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private static int? ValorSeleccionado(ComboBox combo)
        {
            object? valor = combo.SelectedValue;

            if (valor != null && valor != DBNull.Value && int.TryParse(valor.ToString(), out int numero))
            {
                return numero;
            }

            return null;
        }

        private void CargarOrdenes()
        {
            try
            {
                int? idEstado = ValorSeleccionado(cmbEstado);
                int? idTecnico = ValorSeleccionado(cmbTecnico);

                int? idUsuarioPropio = null;

                cmbTecnico.Enabled = !chkMisOrdenes.Checked;
                if (chkMisOrdenes.Checked && usuarioLogueado != null)
                {
                    idTecnico = null;
                    idUsuarioPropio = usuarioLogueado.Id_Usuario;
                }

                DataTable ordenes = gestorTaller.ConsultarOrdenes(
                    txtBuscar.Text.Trim(),
                    idEstado,
                    idTecnico,
                    chkSoloPendientes.Checked,
                    idUsuarioPropio
                );

                dgvOrdenes.DataSource = ordenes;
                ConfigurarColumnas();

                if (ordenes.Rows.Count == 0)
                {
                    lblResumen.Text = "No se encontraron órdenes para la búsqueda realizada.";
                }
                else
                {
                    lblResumen.Text = "Órdenes: " + ordenes.Rows.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al consultar las órdenes: " + Errores.MensajeParaUsuario(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void ConfigurarColumnas()
        {
            if (dgvOrdenes.Columns.Contains("Ingreso"))
                dgvOrdenes.Columns["Ingreso"].DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";

            if (dgvOrdenes.Columns.Contains("Prometida"))
                dgvOrdenes.Columns["Prometida"].DefaultCellStyle.Format = "dd/MM/yyyy";

            if (dgvOrdenes.Columns.Contains("Tecnico"))
                dgvOrdenes.Columns["Tecnico"].HeaderText = "Técnico";

            if (dgvOrdenes.Columns.Contains("Recibio"))
                dgvOrdenes.Columns["Recibio"].HeaderText = "Recibió";

            if (dgvOrdenes.Columns.Contains("Total"))
                dgvOrdenes.Columns["Total"].DefaultCellStyle.Format = "0.##";

            if (dgvOrdenes.Columns.Contains("Codigo_Estado"))
                dgvOrdenes.Columns["Codigo_Estado"].Visible = false;
        }

        private void dgvOrdenes_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !dgvOrdenes.Columns.Contains("Prometida"))
                return;

            DataGridViewRow fila = dgvOrdenes.Rows[e.RowIndex];

            if (GestorTaller.EstaVencida(fila.Cells["Prometida"].Value, fila.Cells["Codigo_Estado"].Value))
            {
                e.CellStyle.BackColor = colorVencida;
                e.CellStyle.SelectionBackColor = Color.FromArgb(220, 38, 38);
            }
        }

        private void AbrirOrden(int idOrden)
        {
            if (usuarioLogueado == null)
            {
                MessageBox.Show(
                    "Debe iniciar sesión para trabajar con órdenes.",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            Mensajes.Limpiar(lblResultado);

            using (FormOrdenReparacion formOrden = new FormOrdenReparacion(usuarioLogueado, idOrden))
            {
                if (formOrden.ShowDialog() == DialogResult.OK)
                {
                    CargarOrdenes();

                    Mensajes.Exito(lblResultado, formOrden.MensajeResultado);
                }
            }
        }

        private void VerOrdenSeleccionada()
        {
            if (dgvOrdenes.CurrentRow == null)
            {
                MessageBox.Show(
                    "Debe seleccionar una orden de la lista.",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            int idOrden = Convert.ToInt32(dgvOrdenes.CurrentRow.Cells["Id_Orden"].Value);
            AbrirOrden(idOrden);
        }

        private void btnBuscar_Click(object sender, EventArgs e)
        {
            CargarOrdenes();
        }

        private void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CargarOrdenes();
                e.SuppressKeyPress = true;
            }
        }

        private void Filtro_CheckedChanged(object sender, EventArgs e)
        {
            if (this.Visible)
                CargarOrdenes();
        }

        private void btnNuevaOrden_Click(object sender, EventArgs e)
        {
            AbrirOrden(0);
        }

        private void btnVerOrden_Click(object sender, EventArgs e)
        {
            VerOrdenSeleccionada();
        }

        private void dgvOrdenes_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                VerOrdenSeleccionada();
            }
        }

        private void btnVolver_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
