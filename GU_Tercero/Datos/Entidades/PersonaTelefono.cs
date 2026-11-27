using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Datos.Entidades
{
    // relacion entre persona y telefono
    public class PersonaTelefono
    {
        public int Id_PersonaTelefono { get; set; }
        public int Id_Persona { get; set; }
        public int Id_Telefono { get; set; }
    }
}
