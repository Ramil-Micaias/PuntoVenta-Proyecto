using Datos.Entidades;
using Logica;

using Vista;

namespace GU_Tercero
{
    // configuracion del sistema y backup (solo administrador)
    public partial class FormConfiguracion : Form
    {
        // constructor
        public FormConfiguracion()
        {
            InitializeComponent();
        }
        // muestra los valores guardados
        private void CargarConfiguracion()
        {
            ConfiguracionNegocio negocio = new ConfiguracionNegocio();

            ConfiguracionSistema configuracion = negocio.ObtenerConfiguracion();

            nudCantidadMinimaCaracteres.Value = configuracion.Min_Caracteres;

            nudCantidadPreguntas.Value = Math.Max(nudCantidadPreguntas.Minimum, Math.Min(nudCantidadPreguntas.Maximum, configuracion.Cantidad_Preguntas));

            nudHistorialCantidadContraseña.Value = configuracion.Cantidad_HistorialPasswords;

            chkMayusculas.Checked = configuracion.Requiere_Mayusculas;

            chkNumeros.Checked = configuracion.Requiere_Numeros;

            chkEspecial.Checked = configuracion.Requiere_Especial;

            chk2FA.Checked = configuracion.Habilitar_2FA;

            chkNoRepetir.Checked = configuracion.No_RepetirPasswords;

            chkDatosPersonales.Checked = configuracion.Validar_DatosPersonales;
        }

        // lee los controles y guarda la configuracion
        private void GuardarConfiguracion()
        {
            try
            {
                ConfiguracionSistema configuracion = new ConfiguracionSistema();

                configuracion.Id_Configuracion = 1;

                configuracion.Min_Caracteres = (int)nudCantidadMinimaCaracteres.Value;

                configuracion.Cantidad_Preguntas = (int)nudCantidadPreguntas.Value;

                configuracion.Cantidad_HistorialPasswords = (int)nudHistorialCantidadContraseña.Value;

                configuracion.Requiere_Mayusculas = chkMayusculas.Checked;

                configuracion.Requiere_Numeros = chkNumeros.Checked;

                configuracion.Requiere_Especial = chkEspecial.Checked;

                configuracion.Habilitar_2FA = chk2FA.Checked;

                configuracion.No_RepetirPasswords = chkNoRepetir.Checked;

                configuracion.Validar_DatosPersonales = chkDatosPersonales.Checked;

                ConfiguracionNegocio negocio = new ConfiguracionNegocio();

                negocio.GuardarConfiguracion(configuracion);

                Mensajes.Exito(lblResultado, "La configuración fue guardada correctamente.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ocurrió un error al guardar la configuración.\n\n" + Errores.MensajeParaUsuario(ex), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // al abrir carga la configuracion
        private void FormConfiguracion_Load(object sender, EventArgs e)
        {
            CargarConfiguracion();
        }

        // boton Guardar
        private void btnGuardar_Click(object sender, EventArgs e)
        {
            GuardarConfiguracion();
        }

        // descarta los cambios y vuelve a mostrar lo guardado
        private void btnRestaurar_Click(object sender, EventArgs e)
        {
            CargarConfiguracion();
        }

        // elige la carpeta y genera el backup
        private void btnBackup_Click(object sender, EventArgs e)
        {
            GestorBackup gestor = new GestorBackup();

            using (FolderBrowserDialog dialogo = new FolderBrowserDialog())
            {
                dialogo.Description = "Elija la carpeta donde guardar el backup";
                dialogo.UseDescriptionForTitle = true;
                dialogo.SelectedPath = gestor.ObtenerCarpetaPorDefecto();

                if (dialogo.ShowDialog() != DialogResult.OK)
                    return;

                try
                {
                    Cursor = Cursors.WaitCursor;
                    string mensaje = gestor.GenerarBackup(dialogo.SelectedPath);
                    Mensajes.Exito(lblResultadoBackup, mensaje);
                }
                catch (Exception ex)
                {
                    Mensajes.Limpiar(lblResultadoBackup);
                    MessageBox.Show(Errores.MensajeParaUsuario(ex), "Backup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            }
        }

        // vuelve al inicio
        private void btnVolver_Click(object sender, EventArgs e)
        {
            Navegacion.Destino = Navegacion.MENU_PRINCIPAL;
            this.Close();
        }
    }
}
