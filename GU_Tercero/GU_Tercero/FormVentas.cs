using Datos.Entidades;
using Logica;
using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Vista
{
    // pantalla de ventas (POS)
    public partial class FormVentas : Form
    {
        private readonly GestorVentas gestorVentas = new GestorVentas();
        private readonly GestorCaja gestorCaja = new GestorCaja();
        // productos agregados a la venta
        private readonly DataTable carrito = new DataTable();
        // pagos cargados (se puede pagar con varios medios)
        private readonly DataTable pagos = new DataTable();
        private Usuario? usuarioLogueado;

        // constructor: arma las tablas y engancha los eventos
        public FormVentas()
        {
            InitializeComponent();

            this.btnBuscar.Click += btnBuscar_Click;
            this.btnAgregarCarrito.Click += btnAgregarCarrito_Click;
            this.btnQuitarSeleccionado.Click += btnQuitarSeleccionado_Click;
            this.btnConfirmarVenta.Click += btnConfirmarVenta_Click;
            this.btnCancelarOperacion.Click += btnCancelarOperacion_Click;
            this.btnVolver.Click += btnVolver_Click;
            this.numDescuento.ValueChanged += numDescuento_ValueChanged;
            this.txtBuscar.KeyDown += txtBuscar_KeyDown;
            this.dgvResultados.CellDoubleClick += dgvResultados_CellDoubleClick;
            this.btnAgregarPago.Click += btnAgregarPago_Click;
            this.txtImportePago.KeyDown += txtImportePago_KeyDown;
            this.dgvPagos.CellDoubleClick += dgvPagos_CellDoubleClick;
        }

        // recibe el usuario que vende
        public FormVentas(Usuario? usuario) : this()
        {
            usuarioLogueado = usuario;
        }

        // al abrir carga combos, grillas y avisa si no hay caja abierta
        private void FormVentas_Load(object sender, EventArgs e)
        {
            ConfigurarGrids();
            CrearCarrito();
            CrearPagos();
            CargarCategorias();
            CargarMetodosPago();
            BuscarProductos();
            ActualizarResumen();
            AvisarSiNoHayCaja();
            txtBuscar.Focus();
        }

        // para vender tiene que haber una caja abierta. Si no se puede consultar el error sube,
        // asi no se confunde un problema de conexion con "no hay caja abierta"
        private bool HayCajaAbierta()
        {
            Caja? caja = gestorCaja.ObtenerCajaActual();
            return caja != null && caja.Abierta;
        }

        // muestra el aviso en rojo si la caja esta cerrada o si no se pudo consultar
        private void AvisarSiNoHayCaja()
        {
            string aviso;

            try
            {
                if (HayCajaAbierta())
                {
                    return;
                }

                aviso = "No hay una caja abierta. Abra la caja del día en \"Caja Diaria\" para poder vender.";
            }
            catch (Exception ex)
            {
                aviso = "No se pudo verificar el estado de la caja. " + Errores.MensajeParaUsuario(ex);
            }

            lblResultado.Visible = false;
            lblAyuda.Visible = true;
            lblAyuda.ForeColor = Color.FromArgb(239, 68, 68);
            lblAyuda.Text = aviso;
        }

        // formato de las grillas
        private void ConfigurarGrids()
        {
            foreach (DataGridView grid in new DataGridView[] { dgvResultados, dgvCarrito, dgvPagos })
            {
                grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                grid.MultiSelect = false;
                grid.ReadOnly = true;
                grid.AllowUserToAddRows = false;
                grid.AllowUserToDeleteRows = false;
                grid.RowHeadersVisible = false;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                grid.EnableHeadersVisualStyles = false;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(15, 23, 42);
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
                grid.DefaultCellStyle.BackColor = Color.White;
                grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
                grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
                grid.RowTemplate.Height = Grillas.AltoFila(grid);
            }
        }

        // columnas de la tabla del carrito
        private void CrearCarrito()
        {
            carrito.Columns.Add("Id_Producto", typeof(int));
            carrito.Columns.Add("Codigo", typeof(string));
            carrito.Columns.Add("Producto", typeof(string));
            carrito.Columns.Add("Cantidad", typeof(int));
            carrito.Columns.Add("Precio_Unitario", typeof(decimal));
            carrito.Columns.Add("Subtotal", typeof(decimal));

            dgvCarrito.DataSource = carrito;

            OcultarColumna(dgvCarrito, "Id_Producto");
            OcultarColumna(dgvCarrito, "Codigo");
            EncabezadoColumna(dgvCarrito, "Producto", "Producto", 1);
            EncabezadoColumna(dgvCarrito, "Cantidad", "Cantidad", 2);
            EncabezadoColumna(dgvCarrito, "Precio_Unitario", "Precio Unit.", 3, "0.##");
            EncabezadoColumna(dgvCarrito, "Subtotal", "Subtotal", 4, "0.##");
        }

        // columnas de la tabla de pagos
        private void CrearPagos()
        {
            pagos.Columns.Add("Id_MetodoPago", typeof(int));
            pagos.Columns.Add("Metodo", typeof(string));
            pagos.Columns.Add("Importe", typeof(decimal));

            dgvPagos.DataSource = pagos;

            OcultarColumna(dgvPagos, "Id_MetodoPago");
            EncabezadoColumna(dgvPagos, "Metodo", "Método", 0);
            EncabezadoColumna(dgvPagos, "Importe", "Importe", 1, "0.##");
        }

        // combo de categorias para filtrar
        private void CargarCategorias()
        {
            try
            {
                DataTable categorias = gestorVentas.ObtenerCategorias();

                DataRow todas = categorias.NewRow();
                todas["Id_Categoria"] = DBNull.Value;
                todas["Nombre_Categoria"] = "Todas";
                categorias.Rows.InsertAt(todas, 0);

                cmbCategoria.DisplayMember = "Nombre_Categoria";
                cmbCategoria.ValueMember = "Id_Categoria";
                cmbCategoria.DataSource = categorias;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al cargar categorías: " + Errores.MensajeParaUsuario(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // combo de metodos de pago
        private void CargarMetodosPago()
        {
            try
            {
                cmbMetodoPago.DisplayMember = "Nombre";
                cmbMetodoPago.ValueMember = "Id_MetodoPago";
                cmbMetodoPago.DataSource = gestorVentas.ObtenerMetodosPago();

                cmbMetodoPago.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al cargar métodos de pago: " + Errores.MensajeParaUsuario(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // busca productos por nombre o codigo y categoria
        private void BuscarProductos()
        {
            try
            {
                int? idCategoria = null;

                object? valor = cmbCategoria.SelectedValue;
                if (valor != null && valor != DBNull.Value && int.TryParse(valor.ToString(), out int categoria))
                {
                    idCategoria = categoria;
                }

                DataTable productos = gestorVentas.BuscarProductos(txtBuscar.Text.Trim(), idCategoria);

                dgvResultados.DataSource = productos;
                ConfigurarColumnasProductos();

                if (productos.Rows.Count == 0)
                {
                    MessageBox.Show(
                        "El producto no existe en el catálogo para la búsqueda realizada.",
                        "Atención",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al buscar productos: " + Errores.MensajeParaUsuario(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // columnas de la grilla de resultados
        private void ConfigurarColumnasProductos()
        {
            OcultarColumna(dgvResultados, "Id_Producto");
            OcultarColumna(dgvResultados, "Nombre_Producto");
            OcultarColumna(dgvResultados, "Descripcion");
            OcultarColumna(dgvResultados, "Precio_Costo");
            OcultarColumna(dgvResultados, "Stock_Minimo");
            OcultarColumna(dgvResultados, "Id_Categoria");

            OcultarColumna(dgvResultados, "Codigo");
            EncabezadoColumna(dgvResultados, "Producto", "Producto", 1);
            EncabezadoColumna(dgvResultados, "Precio_Venta", "Precio", 2, "0.##");
            EncabezadoColumna(dgvResultados, "Stock_Actual", "Stock", 3);
            EncabezadoColumna(dgvResultados, "NombreCategoria", "Categoría", 4);
        }

        // oculta una columna si existe
        private static void OcultarColumna(DataGridView grid, string nombre)
        {
            if (grid.Columns.Contains(nombre))
            {
                grid.Columns[nombre].Visible = false;
            }
        }

        // titulo, orden y formato de una columna
        private static void EncabezadoColumna(DataGridView grid, string nombre, string texto, int posicion, string? formato = null)
        {
            if (!grid.Columns.Contains(nombre))
            {
                return;
            }

            DataGridViewColumn columna = grid.Columns[nombre];
            columna.HeaderText = texto;
            columna.DisplayIndex = posicion;

            if (!string.IsNullOrEmpty(formato))
            {
                columna.DefaultCellStyle.Format = formato;
            }
        }

        // agrega el producto elegido al carrito controlando el stock
        private void AgregarAlCarrito()
        {
            if (dgvResultados.CurrentRow == null)
            {
                MessageBox.Show(
                    "Debe seleccionar un producto de la lista.",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            OcultarResultado();

            DataRow fila = ((DataRowView)dgvResultados.CurrentRow.DataBoundItem).Row;

            int idProducto = Convert.ToInt32(fila["Id_Producto"]);
            string codigo = Convert.ToString(fila["Codigo"]) ?? string.Empty;
            string producto = Convert.ToString(fila["Producto"]) ?? string.Empty;
            decimal precio = Convert.ToDecimal(fila["Precio_Venta"]);
            int stockDisponible = Convert.ToInt32(fila["Stock_Actual"]);
            int cantidad = (int)numCantidad.Value;

            DataRow? existente = null;

            foreach (DataRow item in carrito.Rows)
            {
                if (Convert.ToInt32(item["Id_Producto"]) == idProducto)
                {
                    existente = item;
                    break;
                }
            }

            int cantidadActual = existente == null ? 0 : Convert.ToInt32(existente["Cantidad"]);
            int cantidadTotal = cantidadActual + cantidad;

            // no se puede vender mas de lo que hay en stock
            if (cantidadTotal > stockDisponible)
            {
                MessageBox.Show(
                    "Stock insuficiente para \"" + producto + "\".\n" +
                    "Stock disponible: " + stockDisponible + " unidades. Cantidad solicitada: " + cantidadTotal + ".",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            // si ya estaba en el carrito se suma la cantidad
            if (existente == null)
            {
                DataRow nuevo = carrito.NewRow();
                nuevo["Id_Producto"] = idProducto;
                nuevo["Codigo"] = codigo;
                nuevo["Producto"] = producto;
                nuevo["Cantidad"] = cantidad;
                nuevo["Precio_Unitario"] = precio;
                nuevo["Subtotal"] = cantidad * precio;
                carrito.Rows.Add(nuevo);
            }
            else
            {
                existente["Cantidad"] = cantidadTotal;
                existente["Subtotal"] = cantidadTotal * precio;
            }

            ActualizarResumen();
        }

        // oculta el mensaje de la ultima venta
        private void OcultarResultado()
        {
            lblResultado.Visible = false;
            lblAyuda.Visible = true;
        }

        // saca del carrito el producto elegido
        private void QuitarSeleccionado()
        {
            if (dgvCarrito.CurrentRow == null)
            {
                MessageBox.Show(
                    "Debe seleccionar un producto del carrito.",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            if (dgvCarrito.CurrentRow.DataBoundItem is DataRowView vista)
            {
                carrito.Rows.Remove(vista.Row);
                ActualizarResumen();
            }
        }

        // recalcula subtotal, descuento y total
        private void ActualizarResumen()
        {
            decimal subtotal = 0;
            int unidades = 0;

            foreach (DataRow item in carrito.Rows)
            {
                subtotal += Convert.ToDecimal(item["Subtotal"]);
                unidades += Convert.ToInt32(item["Cantidad"]);
            }

            decimal descuento = Venta.CalcularDescuento(subtotal, numDescuento.Value);

            lblSubtotalValor.Text = FormatoMoneda(subtotal);
            lblTotalNeto.Text = FormatoMoneda(subtotal - descuento);
            lblResumenCarrito.Text = "Artículos: " + unidades + "   Subtotal: " + FormatoMoneda(subtotal);

            ActualizarPagos();
        }

        // total con el descuento aplicado
        private decimal CalcularTotalNeto()
        {
            decimal subtotal = 0;

            foreach (DataRow item in carrito.Rows)
            {
                subtotal += Convert.ToDecimal(item["Subtotal"]);
            }

            return subtotal - Venta.CalcularDescuento(subtotal, numDescuento.Value);
        }

        // suma de los pagos cargados
        private decimal CalcularTotalPagado()
        {
            decimal pagado = 0;

            foreach (DataRow pago in pagos.Rows)
            {
                pagado += Convert.ToDecimal(pago["Importe"]);
            }

            return pagado;
        }

        // muestra cuanto falta pagar o si se paso
        private void ActualizarPagos()
        {
            if (pagos.Rows.Count == 0)
            {
                lblFaltaPagar.Text = "Se cobra todo con el método elegido.";
                lblFaltaPagar.ForeColor = Color.FromArgb(100, 116, 139);
                return;
            }

            decimal falta = CalcularTotalNeto() - CalcularTotalPagado();

            if (falta > 0)
            {
                lblFaltaPagar.Text = "Falta pagar: " + FormatoMoneda(falta);
                lblFaltaPagar.ForeColor = Color.FromArgb(217, 119, 6);
            }
            else if (falta < 0)
            {
                lblFaltaPagar.Text = "Los pagos superan el total en " + FormatoMoneda(-falta);
                lblFaltaPagar.ForeColor = Color.FromArgb(239, 68, 68);
            }
            else
            {
                lblFaltaPagar.Text = "Pagos completos.";
                lblFaltaPagar.ForeColor = Color.FromArgb(16, 185, 129);
            }
        }

        // agrega un pago con el medio y el importe elegidos
        private void AgregarPago()
        {
            if (carrito.Rows.Count == 0)
            {
                MessageBox.Show("Primero agregue productos al carrito.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cmbMetodoPago.SelectedValue == null || cmbMetodoPago.SelectedValue == DBNull.Value)
            {
                MessageBox.Show("Debe seleccionar un método de pago.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal falta = CalcularTotalNeto() - CalcularTotalPagado();

            if (falta <= 0)
            {
                MessageBox.Show("Los pagos ya cubren el total de la venta.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal importe = falta;

            if (txtImportePago.Text.Trim().Length > 0)
            {
                if (!IntentarParsearDecimal(txtImportePago.Text, out importe) || importe <= 0)
                {
                    MessageBox.Show("Ingrese un importe mayor a cero.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtImportePago.Focus();
                    return;
                }

                importe = Math.Round(importe, 2, MidpointRounding.AwayFromZero);

                if (importe > falta)
                {
                    MessageBox.Show(
                        "El importe supera lo que falta pagar (" + FormatoMoneda(falta) + ").",
                        "Atención",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    txtImportePago.Focus();
                    return;
                }
            }

            int idMetodo = Convert.ToInt32(cmbMetodoPago.SelectedValue);

            DataRow? existente = null;
            foreach (DataRow pago in pagos.Rows)
            {
                if (Convert.ToInt32(pago["Id_MetodoPago"]) == idMetodo)
                {
                    existente = pago;
                    break;
                }
            }

            if (existente == null)
            {
                pagos.Rows.Add(idMetodo, cmbMetodoPago.Text, importe);
            }
            else
            {
                existente["Importe"] = Convert.ToDecimal(existente["Importe"]) + importe;
            }

            txtImportePago.Clear();
            ActualizarPagos();
        }

        // saca un pago de la lista
        private void QuitarPago(int fila)
        {
            if (fila >= 0 && fila < pagos.Rows.Count)
            {
                pagos.Rows.RemoveAt(fila);
                ActualizarPagos();
            }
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

        // valida todo, arma la venta y la guarda
        private void ConfirmarVenta()
        {
            if (carrito.Rows.Count == 0)
            {
                MessageBox.Show(
                    "Debe agregar al menos un producto al carrito.",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            if (pagos.Rows.Count == 0 && (cmbMetodoPago.SelectedValue == null || cmbMetodoPago.SelectedValue == DBNull.Value))
            {
                MessageBox.Show(
                    "Debe seleccionar un método de pago.",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            bool hayCaja;

            try
            {
                hayCaja = HayCajaAbierta();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo verificar el estado de la caja.\n" + Errores.MensajeParaUsuario(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            if (!hayCaja)
            {
                MessageBox.Show(
                    "No hay una caja abierta. Abra la caja del día en \"Caja Diaria\" antes de vender.",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            if (usuarioLogueado == null)
            {
                MessageBox.Show(
                    "Debe iniciar sesión para registrar una venta.",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            decimal totalNeto = CalcularTotalNeto();

            if (pagos.Rows.Count > 0 && CalcularTotalPagado() != totalNeto)
            {
                MessageBox.Show(
                    "La suma de los pagos (" + FormatoMoneda(CalcularTotalPagado()) + ") no coincide con el total de la venta (" + FormatoMoneda(totalNeto) + ").\n" +
                    "Agregue o quite pagos (doble clic en un pago para quitarlo).",
                    "Atención",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            Venta venta = new Venta
            {
                Numero_Factura = null,
                Id_Usuario_Vendedor = usuarioLogueado.Id_Usuario,
                DescuentoPorcentaje = numDescuento.Value,
                Fecha_Venta = DateTime.Now
            };

            // si no cargo pagos se toma el metodo del combo por el total
            if (pagos.Rows.Count == 0)
            {
                venta.Pagos.Add(new PagoVenta
                {
                    Id_MetodoPago = Convert.ToInt32(cmbMetodoPago.SelectedValue),
                    MetodoPago = cmbMetodoPago.Text,
                    Importe = totalNeto
                });
            }
            else
            {
                foreach (DataRow pago in pagos.Rows)
                {
                    venta.Pagos.Add(new PagoVenta
                    {
                        Id_MetodoPago = Convert.ToInt32(pago["Id_MetodoPago"]),
                        MetodoPago = Convert.ToString(pago["Metodo"]) ?? string.Empty,
                        Importe = Convert.ToDecimal(pago["Importe"])
                    });
                }
            }

            PagoVenta principal = venta.Pagos[0];
            // el metodo principal de la venta es el del pago mas grande
            foreach (PagoVenta pago in venta.Pagos)
            {
                if (pago.Importe > principal.Importe)
                {
                    principal = pago;
                }
            }
            venta.Id_MetodoPago = principal.Id_MetodoPago;

            foreach (DataRow fila in carrito.Rows)
            {
                venta.Detalle.Add(new DetalleVenta
                {
                    Id_Producto = Convert.ToInt32(fila["Id_Producto"]),
                    Codigo = Convert.ToString(fila["Codigo"]) ?? string.Empty,
                    Producto = Convert.ToString(fila["Producto"]) ?? string.Empty,
                    Cantidad = Convert.ToInt32(fila["Cantidad"]),
                    Precio_Unitario = Convert.ToDecimal(fila["Precio_Unitario"])
                });
            }

            try
            {
                ResultadoOperacion resultado = gestorVentas.RegistrarVenta(venta);

                string detallePagos = string.Empty;
                foreach (PagoVenta pago in venta.Pagos)
                {
                    detallePagos += (detallePagos.Length == 0 ? "" : " + ") + pago.MetodoPago + " " + FormatoMoneda(pago.Importe);
                }

                LimpiarVenta();
                BuscarProductos();

                lblAyuda.Visible = false;
                Mensajes.Exito(lblResultado,
                    "Venta registrada con éxito.\n" +
                    "Comprobante: " + (resultado.Comprobante ?? string.Empty) + " - Total: " + FormatoMoneda(resultado.Total) + "\n" +
                    "Pagos: " + detallePagos);
            }
            catch (PrecioModificadoException ex)
            {
                ActualizarPreciosCarrito(ex.Cambios);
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

        // pone en el carrito los precios actuales y le avisa al usuario que productos cambiaron
        private void ActualizarPreciosCarrito(List<PrecioModificado> cambios)
        {
            string detalle = string.Empty;

            foreach (PrecioModificado cambio in cambios)
            {
                foreach (DataRow item in carrito.Rows)
                {
                    if (Convert.ToInt32(item["Id_Producto"]) == cambio.Id_Producto)
                    {
                        item["Precio_Unitario"] = cambio.Precio_Actual;
                        item["Subtotal"] = Convert.ToInt32(item["Cantidad"]) * cambio.Precio_Actual;
                    }
                }

                detalle += "\n• " + cambio.Producto + ": antes " + FormatoMoneda(cambio.Precio_Anterior)
                    + ", ahora " + FormatoMoneda(cambio.Precio_Actual);
            }

            ActualizarResumen();
            BuscarProductos();

            MessageBox.Show(
                "El precio de los siguientes productos fue modificado:" + detalle + "\n\n" +
                "Se actualizó el carrito con los precios actuales. Revise el total y los pagos y vuelva a confirmar la venta.",
                "Precio modificado",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
        }

        // deja todo listo para una venta nueva
        private void LimpiarVenta()
        {
            carrito.Rows.Clear();
            pagos.Rows.Clear();
            txtImportePago.Clear();
            numCantidad.Value = 1;
            numDescuento.Value = 0;
            txtBuscar.Clear();

            if (cmbCategoria.Items.Count > 0)
            {
                cmbCategoria.SelectedIndex = 0;
            }

            cmbMetodoPago.SelectedIndex = -1;

            ActualizarResumen();
            txtBuscar.Focus();
        }

        // formato de pesos
        private static string FormatoMoneda(decimal valor)
        {
            return "$" + valor.ToString("0.##");
        }

        // boton Buscar
        private void btnBuscar_Click(object sender, EventArgs e)
        {
            BuscarProductos();
        }

        // Enter busca
        private void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                BuscarProductos();
                e.Handled = true;
            }
        }

        // boton Agregar al carrito
        private void btnAgregarCarrito_Click(object sender, EventArgs e)
        {
            AgregarAlCarrito();
        }

        // doble click en un producto tambien lo agrega
        private void dgvResultados_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                AgregarAlCarrito();
            }
        }

        // boton Quitar seleccionado
        private void btnQuitarSeleccionado_Click(object sender, EventArgs e)
        {
            QuitarSeleccionado();
        }

        // al cambiar el descuento se recalcula el total
        private void numDescuento_ValueChanged(object sender, EventArgs e)
        {
            ActualizarResumen();
        }

        // boton Confirmar venta
        private void btnConfirmarVenta_Click(object sender, EventArgs e)
        {
            ConfirmarVenta();
        }

        // descarta toda la venta (pide confirmacion)
        private void btnCancelarOperacion_Click(object sender, EventArgs e)
        {
            DialogResult respuesta = MessageBox.Show(
                "¿Desea cancelar la operación y descartar los datos ingresados?",
                "Confirmar",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (respuesta == DialogResult.Yes)
            {
                LimpiarVenta();
                OcultarResultado();
            }
        }

        // boton Agregar pago
        private void btnAgregarPago_Click(object? sender, EventArgs e)
        {
            AgregarPago();
        }

        // Enter en el importe agrega el pago
        private void txtImportePago_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                AgregarPago();
                e.SuppressKeyPress = true;
            }
        }

        // doble click en un pago lo quita
        private void dgvPagos_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            QuitarPago(e.RowIndex);
        }

        // vuelve al menu
        private void btnVolver_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
