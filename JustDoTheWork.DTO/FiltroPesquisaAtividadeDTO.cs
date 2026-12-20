namespace JustDoTheWork.DTO
{
    public class FiltroPesquisaAtividadeDTO
    {
        public string Nome { get; set; } = string.Empty;
        public int? ProjetoId { get; set; }
        public int? Status { get; set; }
        public DateTime? DataCriacao { get; set; }
    }
}
