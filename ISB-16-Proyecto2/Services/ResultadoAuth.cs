namespace ISB_16_Proyecto2.Services
{
    public class ResultadoAuth
    {
        public bool Exito { get; set; }
        public string? Rol { get; set; }
        public List<string> Errores { get; set; } = new();
    }
}