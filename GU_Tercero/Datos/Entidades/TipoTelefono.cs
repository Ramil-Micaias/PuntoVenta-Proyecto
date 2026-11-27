using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Datos.Entidades
{
    // tipo de telefono (celular, fijo)
    public class TipoTelefono
    {
        public int Id_TipoTelefono {  get; set; }
        public string Descripcion {  get; set; }
        public bool Activo {  get; set; }

    }
}
