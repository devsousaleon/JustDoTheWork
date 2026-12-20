using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using JustDoTheWork.Infrastructure;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class PermissoesFluxoTests
{
    [Fact]
    public void RetornoExclusivoFicaVisivelSomenteAoDesenvolvedorResponsavel()
    {
        var responsavel = new UsuarioSessaoDTO { Id = 1, TipoUsuario = FluxoAtividade.Desenvolvedor };
        var outroDev = new UsuarioSessaoDTO { Id = 2, TipoUsuario = FluxoAtividade.Desenvolvedor };
        var correcao = new Atividade
        {
            Id = 1,
            Etapa = EtapaAtividade.Desenvolvedor,
            Status = StatusAtividade.Pendente,
            UsuarioResponsavelId = responsavel.Id,
            RetornoExclusivo = true
        };
        var atividades = new[] { correcao }.AsQueryable();

        Assert.Same(correcao, Assert.Single(ConsultaAtividade.Filtrar(atividades, responsavel)));
        Assert.Empty(ConsultaAtividade.Filtrar(atividades, outroDev));
        Assert.True(ConsultaAtividade.PodeAssumir(correcao, responsavel));
        Assert.False(ConsultaAtividade.PodeAssumir(correcao, outroDev));
    }

    [Fact]
    public void AutorMantemAcessoAoPeriodoAposTrocaDeResponsavel()
    {
        var dev = new UsuarioSessaoDTO { Id = 1, TipoUsuario = FluxoAtividade.Desenvolvedor };
        var qa = new UsuarioSessaoDTO { Id = 2, TipoUsuario = FluxoAtividade.QATester };
        var atividade = new Atividade { Id = 1, UsuarioResponsavelId = qa.Id, Etapa = EtapaAtividade.QATester };
        var periodoDev = new Execucao { Id = 1, AtividadeId = atividade.Id, UsuarioId = dev.Id, Etapa = EtapaAtividade.Desenvolvedor };
        var periodoQa = new Execucao { Id = 2, AtividadeId = atividade.Id, UsuarioId = qa.Id, Etapa = EtapaAtividade.QATester };
        var atividades = new[] { atividade }.AsQueryable();
        var periodos = new[] { periodoDev, periodoQa }.AsQueryable();

        Assert.Same(periodoDev, Assert.Single(ConsultaExecucao.Filtrar(periodos, atividades, dev)));
        Assert.Same(periodoQa, Assert.Single(ConsultaExecucao.Filtrar(periodos, atividades, qa)));
    }
}
