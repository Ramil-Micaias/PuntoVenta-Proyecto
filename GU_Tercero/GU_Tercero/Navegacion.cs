using System;
using System.Drawing;
using System.Windows.Forms;
using Logica;

namespace Vista
{
    // menu superior de todas las pantallas y permisos de cada una
    public static class Navegacion
    {
        // nombres de las pantallas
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

        // pantalla a la que hay que ir despues de cerrar la actual
        public static string Destino = MENU_PRINCIPAL;

        // permiso que hace falta para entrar a cada pantalla
        private static readonly Dictionary<string, string> PERMISO_DE_PANTALLA = new Dictionary<string, string>
        {
            [USUARIOS] = CodigosPermiso.GESTION_USUARIOS,
            [PRODUCTOS] = CodigosPermiso.GESTION_PRODUCTOS,
            [CONSULTA_STOCK] = CodigosPermiso.CONSULTA_STOCK,
            [PROVEEDORES] = CodigosPermiso.GESTION_PROVEEDORES,
            [VENTAS] = CodigosPermiso.VENTAS,
            [COMPRAS] = CodigosPermiso.COMPRAS,
            [CAJA] = CodigosPermiso.CAJA,
            [TALLER] = CodigosPermiso.TALLER,
            [BITACORA] = CodigosPermiso.VER_BITACORA,
            [CONFIGURACION] = CodigosPermiso.CONFIGURACION,
        };

        // se fija si el usuario tiene el permiso de la pantalla. Lo que no tiene permiso no se muestra
        public static bool PuedeVer(string pantalla)
        {
            if (pantalla == MENU_PRINCIPAL || pantalla == MI_PERFIL || pantalla == CERRAR_SESION)
            {
                return true;
            }

            return PERMISO_DE_PANTALLA.TryGetValue(pantalla, out string? permiso) && Sesion.TienePermiso(permiso);
        }

        // agrega el menu superior al formulario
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
            productoYStock.Visible = PuedeVer(PRODUCTOS) || PuedeVer(CONSULTA_STOCK);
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

        // crea una opcion del menu, oculta si el usuario no tiene el permiso
        private static ToolStripMenuItem CrearOpcion(string pantalla, string pantallaActual)
        {
            ToolStripMenuItem opcion = new ToolStripMenuItem(pantalla);
            opcion.Tag = pantalla;
            opcion.Visible = PuedeVer(pantalla);
            opcion.Enabled = pantalla != pantallaActual;
            opcion.Click += Opcion_Click;
            return opcion;
        }

        // guarda el destino y cierra el formulario actual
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

        // agranda el formulario y baja los controles para que el menu no tape nada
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

        // si el formulario no entra en el monitor lo achica al tamanio de la pantalla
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
