namespace JustDoTheWork.Entity.DatabaseClasses
{
    public class ModeloRelatorio : BaseClass
    {
        public string Descricao { get; set; } = string.Empty;
        public int TipoModeloId { get; set; }
        public byte[]? Texto { get; set; }
        public bool Ativo { get; set; }
    }
}
