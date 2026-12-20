namespace JustDoTheWork.Entity.DatabaseClasses
{
    public class Usuario : BaseClass
    {
        public string Nome { get; set; } = string.Empty;
        public string Logon { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
        public int TipoUsuarioId { get; set; }
    }
}
