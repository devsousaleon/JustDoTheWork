namespace JustDoTheWork.DTO
{
    public class ResultadoPesquisaModeloRelatorioDTO
    {
        public int Id { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public string TipoModelo { get; set; } = string.Empty;
        public bool Ativo { get; set; }
    }
}
