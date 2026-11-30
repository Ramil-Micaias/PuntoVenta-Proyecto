using System.Net;
using System.Net.Mail;
using System.Text;

namespace Seguridad
{
    public static class EmailHelper
    {
        private const string ServidorSmtp = "smtp.gmail.com";
        private const int PuertoSmtp = 587;
        private const string Remitente = "sistemaanalista52@gmail.com";
        private const string CredencialRemitente = "joxy grrq mqdp kgky";
        private const int TimeoutMilisegundos = 20000;

        public static ResultadoEnvioEmail EnviarCorreo(string? destino, string asunto, string mensaje)
        {
            ResultadoEnvioEmail resultado = new ResultadoEnvioEmail();

            if (string.IsNullOrWhiteSpace(destino))
            {
                resultado.Error = "El usuario no tiene un correo electrónico registrado y activo.";

                return resultado;
            }

            try
            {
                using (MailMessage mail = new MailMessage())
                {
                    mail.From = new MailAddress(Remitente);
                    mail.To.Add(destino.Trim());
                    mail.Subject = asunto;
                    mail.Body = mensaje;
                    mail.BodyEncoding = Encoding.UTF8;
                    mail.IsBodyHtml = false;

                    SmtpClient smtp = new SmtpClient(ServidorSmtp, PuertoSmtp)
                    {
                        EnableSsl = true,
                        UseDefaultCredentials = false,
                        DeliveryMethod = SmtpDeliveryMethod.Network,
                        Timeout = TimeoutMilisegundos
                    };

                    smtp.Credentials = new NetworkCredential(Remitente, CredencialRemitente);

                    smtp.Send(mail);
                }

                resultado.Enviado = true;
            }
            // el detalle tecnico del servidor de correo se registra; al usuario se le muestra un mensaje claro
            catch (SmtpFailedRecipientsException ex)
            {
                Logica.Errores.Registrar(ex);
                resultado.Error = "El servidor de correo rechazó el envío a la dirección del usuario.";
            }
            catch (SmtpException ex)
            {
                Logica.Errores.Registrar(ex);
                resultado.Error = "No se pudo conectar con el servidor de correo.";
            }
            catch (Exception ex)
            {
                Logica.Errores.Registrar(ex);
                resultado.Error = "Ocurrió un error inesperado al enviar el correo.";
            }

            return resultado;
        }
    }
}
