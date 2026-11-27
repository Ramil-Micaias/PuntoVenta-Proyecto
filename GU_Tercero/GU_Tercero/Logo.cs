using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Vista
{
    // carga el logo del sistema, que se copia a la carpeta del programa al compilar
    public static class Logo
    {
        public const string ARCHIVO = "logo_transparente.png";

        // pone el logo en el PictureBox; si el archivo no esta, la pantalla queda sin logo
        public static void Cargar(PictureBox picture)
        {
            string ruta = Path.Combine(Application.StartupPath, ARCHIVO);

            if (!File.Exists(ruta))
                return;

            try
            {
                picture.Image = Image.FromFile(ruta);
                picture.SizeMode = PictureBoxSizeMode.Zoom;
            }
            catch (OutOfMemoryException)
            {
                // Image.FromFile tira esta excepcion cuando el archivo no es una imagen valida
                picture.Image = null;
            }
        }
    }
}
