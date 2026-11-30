using System;
using System.Drawing;
using System.Windows.Forms;
using Logica;

namespace Vista
{
    public static class Navegacion
    {
        public const string MENU_PRINCIPAL = "Inicio";
        public const string USUARIOS = "Usuarios";
        public const string PRODUCTOS = "Productos y Categorías";
        public const string CONSULTA_STOCK = "Consulta de Stock";
        public const string PROVEEDORES = "Proveedores";
        public const string VENTAS = "Ventas (POS)";
        public const string COMPRAS = "Compras";
        public const string CAJA = "Caja Diaria";
        public const string TALLER = "Taller";
        public const string BITACORA = "Bitácora";
        public const string MI_PERFIL = "Mi Perfil";
        public const string CONFIGURACION = "Configuración del Sistema";
        public const string CERRAR_SESION = "Cerrar Sesion";

        public static string Destino = MENU_PRINCIPAL;

        // cada pantalla se muestra solo si el usuario tiene su permiso (salen de la base, no del nombre del rol).
        // Si una pantalla no tiene permiso asignado no se muestra: lo que no esta permitido, esta prohibido
        public static bool PuedeVer(string pantalla)
        {
            if (pantalla == MENU_PRINCIPAL || pantalla == MI_PERFIL || pantalla == CERRAR_SESION)
                return true;

            if (pantalla == USUARIOS) return Sesion.TienePermiso(CodigosPermiso.GESTION_USUARIOS);
            if (pantalla == PRODUCTOS) return Sesion.TienePermiso(CodigosPermiso.GESTION_PRODUCTOS);
            if (pantalla == CONSULTA_STOCK) return Sesion.TienePermiso(CodigosPermiso.CONSULTA_STOCK);
            if (pantalla == PROVEEDORES) return Sesion.TienePermiso(CodigosPermiso.GESTION_PROVEEDORES);
            if (pantalla == VENTAS) return Sesion.TienePermiso(CodigosPermiso.VENTAS);
            if (pantalla == COMPRAS) return Sesion.TienePermiso(CodigosPermiso.COMPRAS);
            if (pantalla == CAJA) return Sesion.TienePermiso(CodigosPermiso.CAJA);
            if (pantalla == TALLER) return Sesion.TienePermiso(CodigosPermiso.TALLER);
            if (pantalla == BITACORA) return Sesion.TienePermiso(CodigosPermiso.VER_BITACORA);
            if (pantalla == CONFIGURACION) return Sesion.TienePermiso(CodigosPermiso.CONFIGURACION);

            return false;
        }

        public static void AgregarMenu(Form form, string pantallaActual)
        {
            MenuStrip menu = new MenuStrip();
            menu.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold | FontStyle.Italic);
            menu.Dock = DockStyle.Top;

            menu.Items.Add(CrearOpcion(MENU_PRINCIPAL, pantallaActual));

            menu.Items.Add(CrearOpcion(USUARIOS, pantallaActual));

            ToolStripMenuItem productoYStock = new ToolStripMenuItem("Producto y Stock");
            productoYStock.DropDownItems.Add(CrearOpcion(PRODUCTOS, pantallaActual));
            productoYStock.DropDownItems.Add(CrearOpcion(CONSULTA_STOCK, pantallaActual));
            menu.Items.Add(productoYStock);

            menu.Items.Add(CrearOpcion(PROVEEDORES, pantallaActual));
            menu.Items.Add(CrearOpcion(VENTAS, pantallaActual));
            menu.Items.Add(CrearOpcion(COMPRAS, pantallaActual));
            menu.Items.Add(CrearOpcion(CAJA, pantallaActual));
            menu.Items.Add(CrearOpcion(TALLER, pantallaActual));
            menu.Items.Add(CrearOpcion(BITACORA, pantallaActual));

            ToolStripMenuItem configuracion = new ToolStripMenuItem("Configuración");
            configuracion.DropDownItems.Add(CrearOpcion(MI_PERFIL, pantallaActual));
            configuracion.DropDownItems.Add(CrearOpcion(CONFIGURACION, pantallaActual));
            menu.Items.Add(configuracion);

            menu.Items.Add(CrearOpcion(CERRAR_SESION, pantallaActual));

            form.Controls.Add(menu);
            form.MainMenuStrip = menu;
            form.Load += Form_Load;
        }

        private static ToolStripMenuItem CrearOpcion(string pantalla, string pantallaActual)
        {
            ToolStripMenuItem opcion = new ToolStripMenuItem(pantalla);
            opcion.Tag = pantalla;
            opcion.Visible = PuedeVer(pantalla);
            opcion.Enabled = pantalla != pantallaActual;
            opcion.Click += Opcion_Click;
            return opcion;
        }

        private static void Opcion_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem opcion = (ToolStripMenuItem)sender;

            ToolStripItem item = opcion;
            while (item.OwnerItem != null)
            {
                item = item.OwnerItem;
            }
            Form form = item.Owner.FindForm();

            Destino = (string)opcion.Tag;
            form.Close();
        }

        private static void Form_Load(object sender, EventArgs e)
        {
            Form form = (Form)sender;
            int alto = form.MainMenuStrip.Height;

            if (form.MinimumSize.Height > 0)
            {
                form.MinimumSize = new Size(form.MinimumSize.Width, form.MinimumSize.Height + alto);
            }
            form.Height += alto;

            foreach (Control control in form.Controls)
            {
                if (control.Dock != DockStyle.None)
                {
                    continue;
                }

                bool anclaArriba = (control.Anchor & AnchorStyles.Top) == AnchorStyles.Top;
                bool anclaAbajo = (control.Anchor & AnchorStyles.Bottom) == AnchorStyles.Bottom;

                if (anclaArriba && anclaAbajo)
                {
                    control.Top += alto;
                    control.Height -= alto;
                }
                else if (!anclaAbajo)
                {
                    control.Top += alto;
                }
            }

            AjustarAPantalla(form);
        }

        public static void AjustarAPantalla(Form form)
        {
            Rectangle pantalla = Screen.FromControl(form).WorkingArea;

            if (form.Width <= pantalla.Width && form.Height <= pantalla.Height)
            {
                return;
            }

            form.MinimumSize = new Size(Math.Min(form.MinimumSize.Width, pantalla.Width), Math.Min(form.MinimumSize.Height, pantalla.Height));
            form.Bounds = new Rectangle(pantalla.Left, pantalla.Top, Math.Min(form.Width, pantalla.Width), Math.Min(form.Height, pantalla.Height));
        }
    }
}
