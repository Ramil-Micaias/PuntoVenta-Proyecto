using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Datos.Entidades;
using Logica;

namespace GU_Tercero
{
    // recuperar la contrasenia respondiendo las preguntas de seguridad
    public partial class FormRecuperoContraseña : Form
    {
        private ConfiguracionSistema configuracion = null!;
        private List<int> idsPreguntasCargadas = new List<int>();
        private string? avisoSinPreguntas;
        private bool operacionEnCurso = false;

        // constructor: engancha los eventos
        public FormRecuperoContraseña()
        {
            InitializeComponent();

            txtNombreUsuario.TextChanged += txtNombreUsuario_TextChanged;
        }

        // Enter aprieta Validar
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Enter && !btnCancelar.Focused && btnValidar.Enabled)
            {
                btnValidar.PerformClick();
                return true;
            }

            return base.ProcessDialogKey(keyData);
        }

        // al abrir lee la configuracion y oculta las preguntas hasta que busque el usuario
        private void FormRecuperoContraseña_Load(object sender, EventArgs e)
        {
            ConfiguracionNegocio configuracionNegocio = new ConfiguracionNegocio();
            configuracion = configuracionNegocio.ObtenerConfiguracion();

            OcultarPreguntas();

            btnValidar.Visible = true;
            btnCancelar.Visible = true;
            ReubicarControles();

            txtNombreUsuario.Focus();
        }

        // si cambia el usuario se esconden las preguntas
        private void txtNombreUsuario_TextChanged(object? sender, EventArgs e)
        {
            if (idsPreguntasCargadas.Count > 0)
            {
                OcultarPreguntas();
            }
        }

        // trae las preguntas del usuario (la cantidad que dice la configuracion)
        private void CargarPreguntasDelUsuario()
        {
            string usuario = txtNombreUsuario.Text.Trim();

            OcultarPreguntas();

            if (string.IsNullOrEmpty(usuario))
            {
                return;
            }

            UsuarioNegocio negocio = new UsuarioNegocio();

            avisoSinPreguntas = null;

            // los intentos se guardan en la base, si ya los agoto no se le muestran las preguntas
            if (negocio.UsuarioBloqueadoOInactivo(usuario))
            {
                avisoSinPreguntas = "El usuario está bloqueado o inactivo. Solicite al administrador que lo habilite.";

                return;
            }

            DataTable preguntas = negocio.ObtenerPreguntasUsuario(usuario);

            if (preguntas.Rows.Count == 0)
            {
                avisoSinPreguntas = "El usuario ingresado no existe o no tiene preguntas de seguridad configuradas. "
                    + "Verifique el nombre de usuario o solicite ayuda al administrador.";

                return;
            }

            idsPreguntasCargadas.Clear();

            int cantidad = Math.Min(preguntas.Rows.Count, configuracion.Cantidad_Preguntas == 2 ? 2 : 3);

            for (int i = 0; i < cantidad; i++)
            {
                int idPregunta = Convert.ToInt32(preguntas.Rows[i]["Id_Pregunta"]);

                idsPreguntasCargadas.Add(idPregunta);

                AsignarPregunta(i, PrepararTextoPregunta(preguntas.Rows[i]["Pregunta"].ToString() ?? string.Empty));
            }

            OcultarPreguntasNoUsadas();
        }

        // deja la pregunta con los signos de pregunta
        private static string PrepararTextoPregunta(string texto)
        {
            string limpio = texto.Replace("\u00C2", string.Empty).Trim();

            if (!limpio.StartsWith("¿"))
            {
                limpio = "¿" + limpio;
            }

            if (!limpio.EndsWith("?"))
            {
                limpio = limpio + "?";
            }

            return limpio;
        }

        // muestra una pregunta en su label
        private void AsignarPregunta(int indice, string texto)
        {
            switch (indice)
            {
                case 0:
                    lblPregunta1.Text = texto;
                    break;
                case 1:
                    lblPregunta2.Text = texto;
                    break;
                case 2:
                    lblPregunta3.Text = texto;
                    break;
            }
        }

        // esconde todas las preguntas
        private void OcultarPreguntas()
        {
            idsPreguntasCargadas.Clear();

            OcultarPreguntasNoUsadas();
        }

        // esconde las que sobran si se piden menos de 3
        private void OcultarPreguntasNoUsadas()
        {
            bool mostrarPrimera = idsPreguntasCargadas.Count >= 1;
            bool mostrarSegunda = idsPreguntasCargadas.Count >= 2;
            bool mostrarTercera = idsPreguntasCargadas.Count >= 3;

            lblPregunta1.Visible = mostrarPrimera;
            txtRespuesta1.Visible = mostrarPrimera;
            lblPregunta2.Visible = mostrarSegunda;
            txtRespuesta2.Visible = mostrarSegunda;
            lblPregunta3.Visible = mostrarTercera;
            txtRespuesta3.Visible = mostrarTercera;

            btnValidar.Visible = true;
            btnValidar.Enabled = !operacionEnCurso;

            ReubicarControles();
        }

        // acomoda los botones segun cuantas preguntas se muestran
        private void ReubicarControles()
        {
            Label[] etiquetas = { lblPregunta1, lblPregunta2, lblPregunta3 };
            TextBox[] campos = { txtRespuesta1, txtRespuesta2, txtRespuesta3 };

            int margenIzquierdo = txtNombreUsuario.Left;
            int anchoDisponible = ClientSize.Width - (margenIzquierdo * 2);
            int separacion = LogicalToDeviceUnits(26);

            int y = txtNombreUsuario.Bottom + LogicalToDeviceUnits(24);

            for (int i = 0; i < etiquetas.Length; i++)
            {
                if (!etiquetas[i].Visible)
                {
                    continue;
                }

                int altoEtiqueta = etiquetas[i].GetPreferredSize(new Size(anchoDisponible, 0)).Height;

                etiquetas[i].Location = new Point(margenIzquierdo, y);

                y += altoEtiqueta + LogicalToDeviceUnits(6);

                campos[i].Location = new Point(margenIzquierdo, y);

                y += campos[i].Height + separacion;
            }

            btnValidar.Location = new Point(margenIzquierdo, y);
            btnCancelar.Location = new Point(btnValidar.Right + LogicalToDeviceUnits(15), y);
        }

        // primero busca el usuario y despues valida las respuestas y manda la contrasenia nueva
        private void btnValidar_Click(object sender, EventArgs e)
        {
            string usuario = txtNombreUsuario.Text.Trim();

            if (string.IsNullOrEmpty(usuario))
            {
                MessageBox.Show("Por favor, ingrese su nombre de usuario.", "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtNombreUsuario.Focus();
                return;
            }

            if (idsPreguntasCargadas.Count == 0)
            {
                CargarPreguntasDelUsuario();

                if (idsPreguntasCargadas.Count == 0)
                {
                    MessageBox.Show(avisoSinPreguntas, "Recuperación no disponible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNombreUsuario.Focus();
                    txtNombreUsuario.SelectAll();
                    return;
                }

                txtRespuesta1.Focus();
                return;
            }

            string[] respuestas = { txtRespuesta1.Text, txtRespuesta2.Text, txtRespuesta3.Text };

            for (int i = 0; i < idsPreguntasCargadas.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(respuestas[i]))
                {
                    MessageBox.Show("Por favor, responda todas las preguntas de seguridad indicadas.", "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtRespuesta1.Focus();
                    return;
                }
            }

            operacionEnCurso = true;
            btnValidar.Enabled = false;
            Cursor = Cursors.WaitCursor;

            try
            {
                UsuarioNegocio negocio = new UsuarioNegocio();

                bool esValido = true;

                for (int i = 0; i < idsPreguntasCargadas.Count; i++)
                {
                    if (!negocio.ValidarPreguntaSeguridad(usuario, idsPreguntasCargadas[i], respuestas[i]))
                    {
                        esValido = false;
                        break;
                    }
                }

                if (!esValido)
                {
                    int intentosRestantes = negocio.RegistrarRespuestasIncorrectas(usuario);

                    if (intentosRestantes <= 0)
                    {
                        MessageBox.Show(
                            "Superó el máximo de intentos permitidos y el usuario quedó bloqueado. Solicite al administrador que lo desbloquee.",
                            "Acceso restringido",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);

                        this.Close();
                        return;
                    }

                    MessageBox.Show(
                        "Una o más respuestas no son correctas. Le quedan " + intentosRestantes + " intento(s).",
                        "Error de validación",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    LimpiarRespuestas();

                    return;
                }

                ResultadoRecuperacionPassword resultado = negocio.RecuperarPassword(usuario);

                MostrarResultado(resultado);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ocurrió un error inesperado al recuperar la contraseña: " + Errores.MensajeParaUsuario(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                operacionEnCurso = false;

                if (!IsDisposed)
                {
                    Cursor = Cursors.Default;
                    btnValidar.Enabled = true;
                }
            }
        }

        // muestra si se mando el mail o el error
        private void MostrarResultado(ResultadoRecuperacionPassword resultado)
        {
            if (resultado.Exitoso)
            {
                MessageBox.Show(
                    "Se envió una contraseña temporal al correo " + resultado.CorreoDestinatario + ".\n\n"
                    + "Al ingresar con ella, el sistema le solicitará definir una nueva contraseña.",
                    "Éxito",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                this.Close();

                return;
            }

            if (!string.IsNullOrEmpty(resultado.PasswordTemporalParaMostrar))
            {
                DialogResult confirmacion = MessageBox.Show(
                    "No se pudo enviar el correo de recuperación.\n\n"
                    + resultado.Error + "\n\n"
                    + "Para que no quede sin acceso al sistema, su contraseña temporal es:\n\n"
                    + resultado.PasswordTemporalParaMostrar + "\n\n"
                    + "Anótela ahora. Al ingresar con ella el sistema le solicitará definir una nueva contraseña.\n\n"
                    + "¿Desea volver al inicio de sesión con esta contraseña?",
                    "Contraseña temporal generada",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (confirmacion == DialogResult.Yes)
                {
                    this.Close();
                }
                else
                {
                    LimpiarRespuestas();
                }

                return;
            }

            MessageBox.Show(resultado.Error, "No se pudo recuperar la contraseña", MessageBoxButtons.OK, MessageBoxIcon.Error);

            LimpiarRespuestas();
        }

        // borra las respuestas
        private void LimpiarRespuestas()
        {
            txtRespuesta1.Clear();
            txtRespuesta2.Clear();
            txtRespuesta3.Clear();
            txtRespuesta1.Focus();
        }

        // vuelve al login
        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
