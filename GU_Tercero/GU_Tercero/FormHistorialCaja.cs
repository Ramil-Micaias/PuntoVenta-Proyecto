using Logica;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Vista
{
    // historial de cajas y movimientos de un periodo
    public partial class FormHistorialCaja : Form
    {
        private readonly GestorCaja gestorCaja = new GestorCaja();

        private DataTable movimientosActuales = new DataTable();
        private string tituloActual = string.Empty;

        // constructor: referencia de colores y eventos
        public FormHistorialCaja()
        {
            InitializeComponent();
            Leyenda.Agregar(dgvMovimientos,
                (Leyenda.LETRA_VERDE, false, "Ingreso o venta"),
                (Leyenda.LETRA_ROJA, false, "Egreso"),
                (Leyenda.LETRA_GRIS_OSCURO, false, "Compra"));

            this.Load += FormHistorialCaja_Load;
            this.btnBuscar.Click += btnBuscar_Click;
            this.btnVolver.Click += btnVolver_Click;
            this.dgvCajas.CellClick += dgvCajas_CellClick;
            this.dgvMovimientos.CellFormatting += dgvMovimientos_CellFormatting;
            this.txtTexto.KeyDown += Filtro_KeyDown;
            this.txtImporteDesde.KeyDown += Filtro_KeyDown;
            this.txtImporteHasta.KeyDown += Filtro_KeyDown;
        }

        // al abrir arranca con el mes actual
        private void FormHistorialCaja_Load(object? sender, EventArgs e)
        {
            Navegacion.AjustarAPantalla(this);
            Grillas.Configurar(dgvCajas);
            Grillas.Configurar(dgvMovimientos);

            dtpDesde.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtpHasta.Value = DateTime.Today;

            dtpHoraDesde.Value = DateTime.Today;
            dtpHoraHasta.Value = DateTime.Today.AddHours(23).AddMinutes(59);

            CargarMediosDePago();
            Buscar();
        }

        // llena el combo de medios de pago
        private void CargarMediosDePago()
        {
            try
            {
                DataTable medios = gestorCaja.ObtenerMetodosPago();

                DataRow todos = medios.NewRow();
                todos["Id_MetodoPago"] = DBNull.Value;
                todos["Nombre"] = "Todos";
                medios.Rows.InsertAt(todos, 0);

                cmbMedio.DisplayMember = "Nombre";
                cmbMedio.ValueMember = "Id_MetodoPago";
                cmbMedio.DataSource = medios;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar los medios de pago: " + Errores.MensajeParaUsuario(ex), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // id del medio elegido o null si es Todos
        private int? MedioSeleccionado()
        {
            object? valor = cmbMedio.SelectedValue;

            if (valor != null && valor != DBNull.Value && int.TryParse(valor.ToString(), out int id))
            {
                return id;
            }

            return null;
        }

        // busca las cajas y los movimientos del periodo
        private void Buscar()
        {
            try
            {
                DataTable cajas = gestorCaja.ListarCajas(dtpDesde.Value, dtpHasta.Value);
                dgvCajas.DataSource = cajas;
                FormatoColumna(dgvCajas, "Fecha_Apertura", "Apertura", "dd/MM/yyyy HH:mm");
                FormatoColumna(dgvCajas, "Fecha_Cierre", "Cierre", "dd/MM/yyyy HH:mm");
                FormatoColumna(dgvCajas, "Abrio", "Abrió", "");
                FormatoColumna(dgvCajas, "Saldo_Inicial", "Saldo Inicial", "N2");
                FormatoColumna(dgvCajas, "Ingresos", "Ingresos", "N2");
                FormatoColumna(dgvCajas, "Egresos", "Egresos", "N2");
                FormatoColumna(dgvCajas, "Saldo", "Saldo (efectivo)", "N2");
                dgvCajas.ClearSelection();

                DataTable movimientos = gestorCaja.ListarMovimientosPeriodo(dtpDesde.Value, dtpHasta.Value, MedioSeleccionado());
                MostrarMovimientos(movimientos,
                    "Todo el período: del " + dtpDesde.Value.ToString("dd/MM/yyyy") + " al " + dtpHasta.Value.ToString("dd/MM/yyyy"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(Errores.MensajeParaUsuario(ex), "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // al elegir una caja muestra solo sus movimientos
        private void dgvCajas_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow fila = dgvCajas.Rows[e.RowIndex];

            DateTime inicio = Convert.ToDateTime(fila.Cells["Id_Desde"].Value);
            DateTime fin = Convert.ToDateTime(fila.Cells["Id_Hasta"].Value);
            DateTime apertura = Convert.ToDateTime(fila.Cells["Fecha_Apertura"].Value);

            try
            {
                DataTable movimientos = gestorCaja.ListarMovimientosDeCaja(inicio, fin, MedioSeleccionado());
                MostrarMovimientos(movimientos, "Caja del " + apertura.ToString("dd/MM/yyyy") + " (abierta a las " + apertura.ToString("HH:mm") + ")");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Errores.MensajeParaUsuario(ex), "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // carga los movimientos en la grilla
        private void MostrarMovimientos(DataTable movimientos, string titulo)
        {
            movimientosActuales = movimientos;
            tituloActual = titulo;
            AplicarFiltros();
        }

        // filtra los movimientos por hora, texto e importe
        private void AplicarFiltros()
        {
            TimeSpan horaDesde = dtpHoraDesde.Value.TimeOfDay;
            TimeSpan horaHasta = dtpHoraHasta.Value.TimeOfDay.Add(TimeSpan.FromSeconds(59));
            string texto = txtTexto.Text.Trim().ToLower();

            if (horaDesde > horaHasta)
            {
                MessageBox.Show("La hora desde no puede ser posterior a la hora hasta.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!LeerImporte(txtImporteDesde.Text, out decimal? importeDesde) || !LeerImporte(txtImporteHasta.Text, out decimal? importeHasta))
            {
                MessageBox.Show("El importe debe ser un número. Ej: 5000", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable filtrados = movimientosActuales.Clone();

            foreach (DataRow fila in movimientosActuales.Rows)
            {
                TimeSpan hora = Convert.ToDateTime(fila["Fecha"]).TimeOfDay;
                decimal importe = Convert.ToDecimal(fila["Importe"]);

                if (hora < horaDesde || hora > horaHasta)
                    continue;

                if (importeDesde.HasValue && importe < importeDesde.Value)
                    continue;

                if (importeHasta.HasValue && importe > importeHasta.Value)
                    continue;

                if (texto.Length > 0)
                {
                    string contenido = (Convert.ToString(fila["Comprobante"]) + " " + Convert.ToString(fila["Detalle"]) + " " +
                                        Convert.ToString(fila["Usuario"]) + " " + Convert.ToString(fila["Medio"])).ToLower();

                    if (!contenido.Contains(texto))
                        continue;
                }

                filtrados.ImportRow(fila);
            }

            bool hayFiltro = filtrados.Rows.Count != movimientosActuales.Rows.Count;
            lblMostrando.Text = tituloActual + (hayFiltro ? "  (con filtros: " + filtrados.Rows.Count + " de " + movimientosActuales.Rows.Count + ")" : string.Empty);

            dgvMovimientos.DataSource = filtrados;
            FormatoColumna(dgvMovimientos, "Fecha", "Fecha y Hora", "dd/MM/yyyy HH:mm");
            FormatoColumna(dgvMovimientos, "Importe", "Importe", "N2");

            if (dgvMovimientos.Columns.Contains("Detalle"))
            {
                dgvMovimientos.Columns["Detalle"].HeaderText = "Productos / Motivo";
                dgvMovimientos.Columns["Detalle"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                dgvMovimientos.Columns["Detalle"].FillWeight = 200;
                dgvMovimientos.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            }

            if (filtrados.Rows.Count == 0)
            {
                lblResumen.Text = "No hay ventas ni movimientos para el período o el filtro indicado.";
                return;
            }

            lblResumen.Text = ArmarResumen(filtrados);
        }

        // lee un importe del filtro, vacio quiere decir sin filtro
        private static bool LeerImporte(string texto, out decimal? importe)
        {
            importe = null;
            texto = (texto ?? string.Empty).Trim().Replace("$", string.Empty).Trim();

            if (texto.Length == 0)
                return true;

            if (decimal.TryParse(texto, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal valor)
                || decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out valor))
            {
                importe = valor;
                return true;
            }

            return false;
        }

        // Enter en un filtro aplica los filtros
        private void Filtro_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                AplicarFiltros();
                e.SuppressKeyPress = true;
            }
        }

        // arma el texto con los totales de los movimientos que se ven
        private static string ArmarResumen(DataTable movimientos)
        {
            HashSet<string> ventas = new HashSet<string>();
            Dictionary<string, decimal> porMedio = new Dictionary<string, decimal>();
            decimal totalVendido = 0;
            decimal totalCompras = 0;
            decimal ingresosManuales = 0;
            decimal egresosManuales = 0;

            foreach (DataRow fila in movimientos.Rows)
            {
                string origen = Convert.ToString(fila["Origen"]) ?? string.Empty;
                string medio = Convert.ToString(fila["Medio"]) ?? string.Empty;
                decimal importe = Convert.ToDecimal(fila["Importe"]);

                if (origen == "Venta")
                {
                    ventas.Add(Convert.ToString(fila["Comprobante"]) ?? string.Empty);
                    totalVendido += importe;

                    if (!porMedio.ContainsKey(medio))
                    {
                        porMedio[medio] = 0;
                    }
                    porMedio[medio] += importe;
                }
                else if (origen == "Compra")
                {
                    totalCompras += importe;
                }
                else if (Convert.ToString(fila["Tipo"]) == "Ingreso")
                {
                    ingresosManuales += importe;
                }
                else
                {
                    egresosManuales += importe;
                }
            }

            decimal ticketPromedio = ventas.Count == 0 ? 0 : totalVendido / ventas.Count;

            string detalleMedios = string.Empty;
            foreach (KeyValuePair<string, decimal> medio in porMedio)
            {
                decimal porcentaje = totalVendido == 0 ? 0 : medio.Value * 100 / totalVendido;
                detalleMedios += (detalleMedios.Length == 0 ? "" : "   |   ") +
                    medio.Key + ": $" + medio.Value.ToString("N2") + " (" + porcentaje.ToString("0") + "%)";
            }

            return "Ventas: " + ventas.Count +
                   "   Total vendido: $" + totalVendido.ToString("N2") +
                   "   Ticket promedio: $" + ticketPromedio.ToString("N2") + "\n" +
                   (detalleMedios.Length == 0 ? "Sin ventas en el período." : "Por medio de pago: " + detalleMedios) + "\n" +
                   "Compras: $" + totalCompras.ToString("N2") +
                   "   Movimientos manuales: ingresos $" + ingresosManuales.ToString("N2") +
                   ", egresos $" + egresosManuales.ToString("N2");
        }

        // titulo y formato de una columna
        private static void FormatoColumna(DataGridView grid, string nombre, string titulo, string formato)
        {
            if (!grid.Columns.Contains(nombre))
            {
                return;
            }

            grid.Columns[nombre].HeaderText = titulo;
            grid.Columns[nombre].DefaultCellStyle.Format = formato;
        }

        // importe verde ingreso, rojo egreso y gris compra
        private void dgvMovimientos_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !dgvMovimientos.Columns.Contains("Importe") || e.ColumnIndex != dgvMovimientos.Columns["Importe"].Index)
            {
                return;
            }

            string tipo = Convert.ToString(dgvMovimientos.Rows[e.RowIndex].Cells["Tipo"].Value) ?? string.Empty;

            e.CellStyle!.ForeColor = tipo == "Egreso"
                ? Color.FromArgb(239, 68, 68)
                : tipo == "Compra"
                    ? Color.FromArgb(100, 116, 139)
                    : Color.FromArgb(16, 185, 129);
        }

        // boton Buscar
        private void btnBuscar_Click(object? sender, EventArgs e)
        {
            Buscar();
        }

        // cierra el historial
        private void btnVolver_Click(object? sender, EventArgs e)
        {
            this.Close();
        }
    }
}
