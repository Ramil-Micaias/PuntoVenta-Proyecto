namespace Logica
{
    // Error de una regla del negocio o de una validacion (falta un dato, un valor no es valido, etc.).
    // Su mensaje esta pensado para el usuario y se muestra tal cual.
    // Cualquier otro error (base caida, error de SQL, etc.) es tecnico: se registra y se muestra un mensaje general.
    public class ReglaNegocioException : Exception
    {
        public ReglaNegocioException(string mensaje) : base(mensaje)
        {
        }
    }
}
