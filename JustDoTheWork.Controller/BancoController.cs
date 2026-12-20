using JustDoTheWork.DTO;
using JustDoTheWork.Infrastructure.Repository;

namespace JustDoTheWork.Controller
{
    public class BancoController
    {
        private readonly BancoRepository _bancoRepository;

        public BancoController(BancoRepository repository)
        {
            _bancoRepository = repository;
        }

        public (string ConnectionString, string Mensagem) TestarConexao(BancoDTO conexao)
            => _bancoRepository.TestarConexao(conexao);
    }
}
