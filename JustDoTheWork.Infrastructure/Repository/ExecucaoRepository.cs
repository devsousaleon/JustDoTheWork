using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using JustDoTheWork.Infrastructure.InterfaceRepository;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Repository
{
    public class ExecucaoRepository : IExecucaoRepository
    {
        private readonly JustDoTheWorkDbContextFactory _dbContextFactory;
        private readonly UsuarioSessaoDTO? _usuario;

        public ExecucaoRepository(JustDoTheWorkDbContextFactory dbContextFactory, UsuarioSessaoDTO? usuario = null)
        {
            _dbContextFactory = dbContextFactory;
            _usuario = usuario;
        }

        public IEnumerable<ExecucaoDTO> BuscarPorAtividadeId(int atividadeId)
        {
            using var context = _dbContextFactory.CreateDbContext();
            return ConsultaExecucao.Filtrar(context.Execucoes.AsNoTracking(), context.Atividades, _usuario)
                             .Where(e => e.AtividadeId == atividadeId)
                             .OrderByDescending(e => e.DataInicio).ThenByDescending(e => e.Id)
                             .Select(e => new ExecucaoDTO
                             {
                                 Id = e.Id,
                                 AtividadeId = e.AtividadeId,
                                 UsuarioId = e.UsuarioId,
                                 Etapa = e.Etapa,
                                 Usuario = context.Usuarios.Where(usuario => usuario.Id == e.UsuarioId).Select(usuario => usuario.Nome).FirstOrDefault() ?? "Autoria não registrada",
                                 DataFim = e.DataFim,
                                 DataInicio = e.DataInicio
                             }).ToList();
        }
    }
}
