using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using JustDoTheWork.Infrastructure;
using JustDoTheWork.Infrastructure.Repository;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class FluxoAtividadeTests
{
    const string SqlServer = "SqlServer";
    const string Postgres = "Postgres";

    [BancoDeTeste(SqlServer)]
    public Task DoisDesenvolvedoresAssumemUmaPendenciaNoSqlServer() => VerificarDisputa(SqlServer);

    [BancoDeTeste(Postgres)]
    public Task DoisDesenvolvedoresAssumemUmaPendenciaNoPostgres() => VerificarDisputa(Postgres);

    [BancoDeTeste(SqlServer)]
    public Task QaDevolveAoUltimoDesenvolvedorNoSqlServer() => VerificarDevolucao(SqlServer);

    [BancoDeTeste(Postgres)]
    public Task QaDevolveAoUltimoDesenvolvedorNoPostgres() => VerificarDevolucao(Postgres);

    [BancoDeTeste(SqlServer)]
    public void HistoricoMantemAutoriaNoSqlServer() => VerificarAutoria(SqlServer);

    [BancoDeTeste(Postgres)]
    public void HistoricoMantemAutoriaNoPostgres() => VerificarAutoria(Postgres);

    [BancoDeTeste(SqlServer)]
    public Task EsquemaPublicadoTemVersaoCompativelNoSqlServer() => VerificarVersao(SqlServer);

    [BancoDeTeste(Postgres)]
    public Task EsquemaPublicadoTemVersaoCompativelNoPostgres() => VerificarVersao(Postgres);

    private static async Task VerificarDisputa(string provedor)
    {
        using var dados = new DadosFluxo(CriarFabrica(provedor));
        var primeiro = dados.Como(dados.DevA);
        var segundo = dados.Como(dados.DevB);
        var versaoA = primeiro.BuscarPorId(dados.AtividadeId);
        var versaoB = segundo.BuscarPorId(dados.AtividadeId);
        using var inicio = new Barrier(2);

        Task<(int UsuarioId, string Mensagem)> Assumir(AtividadeRepository repository, AtividadeDTO versao, int usuarioId)
            => Task.Run(() =>
            {
                Assert.True(inicio.SignalAndWait(TimeSpan.FromSeconds(10)));
                return (usuarioId, repository.AlterarStatus(versao, (int)StatusAtividade.Executando));
            });

        var resultados = await Task.WhenAll(Assumir(primeiro, versaoA, dados.DevA.Id), Assumir(segundo, versaoB, dados.DevB.Id));
        var vencedor = Assert.Single(resultados, resultado => resultado.Mensagem == "");

        using var context = dados.Fabrica.CreateDbContext();
        var atividade = context.Atividades.Single(a => a.Id == dados.AtividadeId);
        Assert.Equal(StatusAtividade.Executando, atividade.Status);
        Assert.Equal(vencedor.UsuarioId, atividade.UsuarioResponsavelId);
        var execucao = Assert.Single(context.Execucoes.Where(e => e.AtividadeId == dados.AtividadeId));
        Assert.Equal(vencedor.UsuarioId, execucao.UsuarioId);
        Assert.Null(execucao.DataFim);
        Assert.Equal(EtapaAtividade.Desenvolvedor, execucao.Etapa);
    }

    private static async Task VerificarDevolucao(string provedor)
    {
        using var dados = new DadosFluxo(CriarFabrica(provedor));
        dados.AvancarParaQa();
        var qa = dados.Como(dados.Qa);
        var versao = qa.BuscarPorId(dados.AtividadeId);
        Assert.Equal("", qa.AlterarStatus(versao, (int)StatusAtividade.Executando));
        Assert.Equal("", qa.DevolverDesenvolvedor(qa.BuscarPorId(dados.AtividadeId)));

        var pendentesDevB = await dados.Como(dados.DevB).PesquisarPorStatusAsync([(int)StatusAtividade.Pendente], default);
        var pendentesDevA = await dados.Como(dados.DevA).PesquisarPorStatusAsync([(int)StatusAtividade.Pendente], default);
        var atividade = Assert.Single(pendentesDevB, linha => linha.Id == dados.AtividadeId);
        Assert.True(atividade.RetornoExclusivo);
        Assert.Equal(EtapaAtividade.Desenvolvedor, atividade.Etapa);
        Assert.Equal(dados.DevB.Id, atividade.UsuarioResponsavelId);
        Assert.DoesNotContain(pendentesDevA, linha => linha.Id == dados.AtividadeId);

        using var context = dados.Fabrica.CreateDbContext();
        var execucaoQa = Assert.Single(context.Execucoes.Where(e => e.AtividadeId == dados.AtividadeId && e.UsuarioId == dados.Qa.Id));
        Assert.NotNull(execucaoQa.DataFim);
    }

    private static void VerificarAutoria(string provedor)
    {
        using var dados = new DadosFluxo(CriarFabrica(provedor));
        dados.AvancarParaQa();
        var qa = dados.Como(dados.Qa);
        Assert.Equal("", qa.AlterarStatus(qa.BuscarPorId(dados.AtividadeId), (int)StatusAtividade.Executando));

        var periodoDev = Assert.Single(new ExecucaoRepository(dados.Fabrica, dados.DevB).BuscarPorAtividadeId(dados.AtividadeId));
        Assert.Equal(dados.DevB.Id, periodoDev.UsuarioId);
        Assert.Equal(EtapaAtividade.Desenvolvedor, periodoDev.Etapa);
        Assert.NotNull(periodoDev.DataFim);
        var historico = Assert.Single(dados.Como(dados.DevB).PesquisarHistorico(new FiltroPesquisaHistoricoDTO { ProjetoId = dados.ProjetoId }));
        Assert.Equal(periodoDev.Id, historico.ExecucaoId);
        Assert.Empty(new ExecucaoRepository(dados.Fabrica, dados.DevA).BuscarPorAtividadeId(dados.AtividadeId));
        var periodoQa = Assert.Single(new ExecucaoRepository(dados.Fabrica, dados.Qa).BuscarPorAtividadeId(dados.AtividadeId));
        Assert.Equal(dados.Qa.Id, periodoQa.UsuarioId);
    }

    private static async Task VerificarVersao(string provedor)
        => Assert.Equal(1, await new BancoRepository().ObterVersaoEstruturaAsync(CriarFabrica(provedor)));

    private static JustDoTheWorkDbContextFactory CriarFabrica(string provedor)
    {
        var fabrica = new JustDoTheWorkDbContextFactory(
            Environment.GetEnvironmentVariable(BancoDeTesteAttribute.VariavelConexao(provedor))!, provedor);
        using var context = fabrica.CreateDbContext();
        var nomeBanco = context.Database.GetDbConnection().Database;
        Assert.StartsWith("justdothework_tests", nomeBanco, StringComparison.OrdinalIgnoreCase);
        return fabrica;
    }

    private sealed class DadosFluxo : IDisposable
    {
        public JustDoTheWorkDbContextFactory Fabrica { get; }
        public int ProjetoId { get; }
        public int AtividadeId { get; }
        public UsuarioSessaoDTO DevA { get; }
        public UsuarioSessaoDTO DevB { get; }
        public UsuarioSessaoDTO Qa { get; }

        public DadosFluxo(JustDoTheWorkDbContextFactory fabrica)
        {
            Fabrica = fabrica;
            using var context = fabrica.CreateDbContext();
            using var transacao = context.Database.BeginTransaction();
            var prefixo = $"teste-{Guid.NewGuid():N}"[..24];
            var tipoDev = context.TiposUsuario.Single(tipo => tipo.Tipo == FluxoAtividade.Desenvolvedor);
            var tipoQa = context.TiposUsuario.Single(tipo => tipo.Tipo == FluxoAtividade.QATester);
            var desenvolvedorA = new Usuario { Nome = prefixo + "-a", Logon = prefixo + "-a", Senha = "teste", TipoUsuarioId = tipoDev.Id };
            var desenvolvedorB = new Usuario { Nome = prefixo + "-b", Logon = prefixo + "-b", Senha = "teste", TipoUsuarioId = tipoDev.Id };
            var tester = new Usuario { Nome = prefixo + "-qa", Logon = prefixo + "-qa", Senha = "teste", TipoUsuarioId = tipoQa.Id };
            var projeto = new Projeto { Nome = prefixo };
            context.AddRange(desenvolvedorA, desenvolvedorB, tester, projeto);
            context.SaveChanges();

            var atividade = new Atividade
            {
                Nome = prefixo,
                ProjetoId = projeto.Id,
                Status = StatusAtividade.Pendente,
                Etapa = EtapaAtividade.Desenvolvedor,
                UsuarioResponsavelId = desenvolvedorA.Id,
                DataCriacao = RelogioAplicacao.Agora
            };
            context.Atividades.Add(atividade);
            context.SaveChanges();
            transacao.Commit();
            ProjetoId = projeto.Id;
            AtividadeId = atividade.Id;
            DevA = Sessao(desenvolvedorA, tipoDev);
            DevB = Sessao(desenvolvedorB, tipoDev);
            Qa = Sessao(tester, tipoQa);
        }

        public AtividadeRepository Como(UsuarioSessaoDTO usuario) => new(Fabrica, usuario);

        public void AvancarParaQa()
        {
            var dev = Como(DevB);
            Assert.Equal("", dev.AlterarStatus(dev.BuscarPorId(AtividadeId), (int)StatusAtividade.Executando));
            Assert.Equal("", dev.AvancarAtividade(dev.BuscarPorId(AtividadeId), Qa.Id));
        }

        public void Dispose()
        {
            using var context = Fabrica.CreateDbContext();
            using var transacao = context.Database.BeginTransaction();
            context.Execucoes.Where(e => e.AtividadeId == AtividadeId).ExecuteDelete();
            context.Atividades.Where(a => a.Id == AtividadeId).ExecuteDelete();
            context.Projetos.Where(p => p.Id == ProjetoId).ExecuteDelete();
            context.Usuarios.Where(u => u.Id == DevA.Id || u.Id == DevB.Id || u.Id == Qa.Id).ExecuteDelete();
            transacao.Commit();
        }

        private static UsuarioSessaoDTO Sessao(Usuario usuario, TipoUsuario tipo)
            => new() { Id = usuario.Id, Nome = usuario.Nome, TipoUsuarioId = tipo.Id, TipoUsuario = tipo.Tipo };
    }
}

public sealed class BancoDeTesteAttribute : FactAttribute
{
    public BancoDeTesteAttribute(string provedor)
    {
        var variavel = VariavelConexao(provedor);
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variavel)))
            Skip = $"Configure {variavel} para executar cenários de integração com {provedor}.";
    }

    internal static string VariavelConexao(string provedor)
        => provedor == "SqlServer" ? "JDTW_TEST_SQLSERVER" : "JDTW_TEST_POSTGRES";
}
