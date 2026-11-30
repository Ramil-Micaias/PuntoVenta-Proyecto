using Datos.Entidades;
using Logica;
using System;
using System.ComponentModel;
using Vista;

namespace GU_Tercero
{
    public partial class FormMenu : Form
    {
        private Usuario usuarioLogueado;
        public bool EsCierreSesion { get; private set; } = false;

        private bool abrirAlertasStock = false;

        private Label lblValorVentas = new Label();
        private Label lblDetalleVentas = new Label();
        private Label lblValorTaller = new Label();
        private Label lblDetalleTaller = new Label();
        private Label lblValorStock = new Label();
        private Label lblDetalleStock = new Label();
        private Label lblValorCompras = new Label();
        private Label lblDetalleCompras = new Label();
        private Label lblValorProgreso = new Label();
        private Label lblDetalleProgreso = new Label();
        private Label lblValorReparaciones = new Label();
        private Label lblDetalleReparaciones = new Label();
        private Label lblValorComision = new Label();
        private Label lblDetalleComision = new Label();

        public FormMenu(Usuario usuario)
        {
            InitializeComponent();
            usuarioLogueado = usuario;
            CrearPaneles();
            this.VisibleChanged += FormMenu_VisibleChanged;
        }

        // los que trabajan como tecnicos ven el resumen de su trabajo (sale del permiso, no del nombre del rol)
        private bool EsTecnico()
        {
            return Sesion.TienePermiso(CodigosPermiso.TECNICO_TALLER);
        }

        private void FormMenu_VisibleChanged(object sender, EventArgs e)
        {
            if (this.Visible)
            {
                CargarResumen();
            }
        }

        private void CrearPaneles()
        {
            if (EsTecnico())
            {
                CrearPanel("ÓRDENES DE TALLER", Color.FromArgb(16, 185, 129), 0, 0, lblValorTaller, lblDetalleTaller);
                CrearPanel("PROGRESO DE TRABAJO", Color.FromArgb(59, 130, 246), 1, 0, lblValorProgreso, lblDetalleProgreso);
                CrearPanel("TOTAL DE REPARACIONES", Color.FromArgb(79, 70, 229), 0, 1, lblValorReparaciones, lblDetalleReparaciones);
                CrearPanel("MI COMISIÓN (" + GestorResumen.TextoPorcentajeComision() + ")", Color.FromArgb(217, 119, 6), 1, 1, lblValorComision, lblDetalleComision);
                return;
            }

            // cada panel aparece solo si tiene el permiso de esa parte del sistema, y se acomodan en orden
            int posicion = 0;

            if (Sesion.TienePermiso(CodigosPermiso.VENTAS))
            {
                CrearPanel("VENTAS DEL DÍA", Color.FromArgb(59, 130, 246), posicion % 2, posicion / 2, lblValorVentas, lblDetalleVentas);
                posicion++;
            }

            if (Sesion.TienePermiso(CodigosPermiso.TALLER))
            {
                CrearPanel("ÓRDENES DE TALLER", Color.FromArgb(16, 185, 129), posicion % 2, posicion / 2, lblValorTaller, lblDetalleTaller);
                posicion++;
            }

            if (Sesion.TienePermiso(CodigosPermiso.CONSULTA_STOCK))
            {
                CrearPanel("ALERTAS DE STOCK", Color.FromArgb(239, 68, 68), posicion % 2, posicion / 2, lblValorStock, lblDetalleStock);
                posicion++;
            }

            if (Sesion.TienePermiso(CodigosPermiso.COMPRAS))
            {
                CrearPanel("COMPRAS DEL DÍA", Color.FromArgb(79, 70, 229), posicion % 2, posicion / 2, lblValorCompras, lblDetalleCompras);
                posicion++;
            }

            // si entran todos en la primera fila, la segunda no ocupa lugar
            if (posicion <= 2)
            {
                tlpPaneles.RowStyles[1].Height = 0;
            }
        }

        private void CrearPanel(string titulo, Color color, int columna, int fila, Label lblValor, Label lblDetalle)
        {
            Panel panel = new Panel();
            panel.BackColor = color;
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(8);
            panel.Padding = new Padding(20, 18, 20, 18);

            Label lblTituloPanel = new Label();
            lblTituloPanel.Text = titulo;
            lblTituloPanel.Dock = DockStyle.Top;
            lblTituloPanel.AutoSize = true;
            lblTituloPanel.ForeColor = Color.White;
            lblTituloPanel.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);

            lblValor.Text = "-";
            lblValor.Dock = DockStyle.Top;
            lblValor.AutoSize = true;
            lblValor.ForeColor = Color.White;
            lblValor.Font = new Font("Segoe UI", 20F, FontStyle.Bold);

            lblDetalle.Text = "";
            lblDetalle.Dock = DockStyle.Top;
            lblDetalle.AutoSize = true;
            lblDetalle.ForeColor = Color.FromArgb(241, 245, 249);
            lblDetalle.Font = new Font("Segoe UI", 9.5F);

            panel.Controls.Add(lblDetalle);
            panel.Controls.Add(lblValor);
            panel.Controls.Add(lblTituloPanel);

            tlpPaneles.Controls.Add(panel, columna, fila);
        }

        private void CargarResumen()
        {
            try
            {
                GestorResumen gestorResumen = new GestorResumen();
                ResumenDiario resumen = gestorResumen.ObtenerResumenDiario();

                lblValorVentas.Text = "$" + resumen.Total_Ventas_Dia.ToString("N2");
                lblDetalleVentas.Text = "Ventas registradas: " + resumen.Cantidad_Ventas_Dia;

                lblValorTaller.Text = resumen.Ordenes_Taller_Activas + " Activas";
                lblDetalleTaller.Text = "Órdenes sin entregar";

                lblValorStock.Text = resumen.Productos_Stock_Bajo + " Productos Bajos";
                lblDetalleStock.Text = "Stock en el mínimo o por debajo";

                lblValorCompras.Text = "$" + resumen.Total_Compras_Dia.ToString("N2");
                lblDetalleCompras.Text = "Compras registradas: " + resumen.Cantidad_Compras_Dia;

                if (EsTecnico())
                {
                    CargarResumenTecnico(gestorResumen);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo cargar el resumen diario: " + Errores.MensajeParaUsuario(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void CargarResumenTecnico(GestorResumen gestorResumen)
        {
            ResumenTecnico resumen = gestorResumen.ObtenerResumenTecnico(usuarioLogueado.Id_Usuario);

            int porcentaje = 0;
            if (resumen.Ordenes_Asignadas > 0)
            {
                porcentaje = resumen.Ordenes_Terminadas * 100 / resumen.Ordenes_Asignadas;
            }

            lblValorProgreso.Text = porcentaje + "% Terminado";
            lblDetalleProgreso.Text = resumen.Ordenes_Terminadas + " de " + resumen.Ordenes_Asignadas + " órdenes asignadas";

            lblValorReparaciones.Text = "$" + resumen.Total_Reparaciones.ToString("N2");
            lblDetalleReparaciones.Text = "Reparaciones terminadas: " + resumen.Ordenes_Terminadas;

            decimal comision = gestorResumen.CalcularComisionTecnico(resumen.Total_Reparaciones);
            lblValorComision.Text = "$" + comision.ToString("N2");
            lblDetalleComision.Text = GestorResumen.TextoPorcentajeComision() + " del total de tus reparaciones";
        }

        private void FormMenu_Load(object sender, EventArgs e)
        {
            lblNombreUsuario.Text = usuarioLogueado.Nombre_Usuario;
            lblNombreUsuario.Visible = true;
            lblNombreUsuario.Left = lblBienvenido.Right;
            if (EsTecnico())
            {
                lblResumen.Text = "Resumen de Mi Trabajo en el Taller";
            }
            CargarLogo();
            AplicarPermisos();
        }

        // muestra solo las opciones para las que el usuario tiene permiso
        private void AplicarPermisos()
        {
            gestionDeUsuariosToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.USUARIOS);
            productosToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.PRODUCTOS);
            consultaStockToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.CONSULTA_STOCK);
            proveedoresToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.PROVEEDORES);
            ventasToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.VENTAS);
            comprasToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.COMPRAS);
            cajaToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.CAJA);
            tallerToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.TALLER);
            bitacoraToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.BITACORA);
            miPerfilToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.MI_PERFIL);
            configuraciónDelSistemaToolStripMenuItem.Visible = Navegacion.PuedeVer(Navegacion.CONFIGURACION);

            btnAccesoVenta.Visible = Navegacion.PuedeVer(Navegacion.VENTAS);
            btnAccesoTaller.Visible = Navegacion.PuedeVer(Navegacion.TALLER);
            btnAccesoStock.Visible = Navegacion.PuedeVer(Navegacion.CONSULTA_STOCK);
            btnAccesoCompra.Visible = Navegacion.PuedeVer(Navegacion.COMPRAS);
        }

        private void CargarLogo()
        {
            // el logo se copia junto al programa al compilar y al instalar
            string ruta = System.IO.Path.Combine(Application.StartupPath, "logo_transparente.png");

            if (System.IO.File.Exists(ruta))
            {
                picLogoMenu.Image = System.Drawing.Image.FromFile(ruta);
                picLogoMenu.SizeMode = PictureBoxSizeMode.Zoom;
            }
        }

        private void AbrirPantalla(string pantalla)
        {
            this.Hide();

            while (pantalla != Navegacion.MENU_PRINCIPAL)
            {
                if (pantalla == Navegacion.CERRAR_SESION)
                {
                    EsCierreSesion = true;
                    this.Close();
                    return;
                }

                // antes de abrir cada pantalla se controla que un administrador no le haya cambiado
                // el usuario o los permisos; si los cambio, se cierra la sesion y tiene que volver a entrar
                if (!Sesion.SesionVigente())
                {
                    MessageBox.Show(Sesion.MENSAJE_SESION_VENCIDA, "Sesión finalizada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    EsCierreSesion = true;
                    this.Close();
                    return;
                }

                Navegacion.Destino = Navegacion.MENU_PRINCIPAL;

                using (Form form = CrearPantalla(pantalla))
                {
                    Navegacion.AgregarMenu(form, pantalla);
                    form.ShowDialog();
                }

                pantalla = Navegacion.Destino;
            }

            this.Show();
        }

        private Form CrearPantalla(string pantalla)
        {
            if (pantalla == Navegacion.USUARIOS) return new FormAdmin();
            if (pantalla == Navegacion.PRODUCTOS) return new FormProductos();
            if (pantalla == Navegacion.CONSULTA_STOCK)
            {
                bool soloBajoMinimo = abrirAlertasStock;
                abrirAlertasStock = false;
                return new FormConsultaStock(usuarioLogueado, soloBajoMinimo);
            }
            if (pantalla == Navegacion.PROVEEDORES) return new FormProveedores();
            if (pantalla == Navegacion.VENTAS) return new FormVentas(usuarioLogueado);
            if (pantalla == Navegacion.COMPRAS) return new FormCompras(usuarioLogueado);
            if (pantalla == Navegacion.CAJA) return new FormCaja(usuarioLogueado);
            if (pantalla == Navegacion.TALLER) return new FormTaller(usuarioLogueado);
            if (pantalla == Navegacion.BITACORA) return new FormBitacora();
            if (pantalla == Navegacion.MI_PERFIL) return new FormUsuario(usuarioLogueado);
            return new FormConfiguracion();
        }

        private void usuariosToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.USUARIOS);
        }

        private void configuraciónDelSistemaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.CONFIGURACION);
        }

        private void productoYStockToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.PRODUCTOS);
        }

        private void consultaStockToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.CONSULTA_STOCK);
        }

        private void btnAccesoStock_Click(object sender, EventArgs e)
        {
            abrirAlertasStock = true;
            AbrirPantalla(Navegacion.CONSULTA_STOCK);
        }

        private void cerrarSesionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            EsCierreSesion = true;
            this.Close();
        }

        private void FormMenu_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (!EsCierreSesion)
            {
                Application.Exit();
            }
        }

        private void proveedoresToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.PROVEEDORES);
        }

        private void ventasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.VENTAS);
        }

        private void comprasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.COMPRAS);
        }

        private void cajaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.CAJA);
        }

        private void miPerfilToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.MI_PERFIL);
        }

        private void bitacoraToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.BITACORA);
        }

        private void tallerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AbrirPantalla(Navegacion.TALLER);
        }
    }
}
