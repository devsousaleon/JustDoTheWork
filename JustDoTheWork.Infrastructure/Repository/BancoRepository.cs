using JustDoTheWork.DTO;
using Microsoft.Data.SqlClient;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace JustDoTheWork.Infrastructure.Repository
{
    public class BancoRepository
    {
        public async Task<int?> ObterVersaoEstruturaAsync(JustDoTheWorkDbContextFactory factory)
        {
            await using var context = factory.CreateDbContext();
            var sqlServer = context.Database.IsSqlServer();
            await context.Database.OpenConnectionAsync().ConfigureAwait(false);
            await using var comando = context.Database.GetDbConnection().CreateCommand();
            comando.CommandText = sqlServer
                ? "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'VersaoEsquema' AND TABLE_TYPE = 'BASE TABLE'"
                : "SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'versaoesquema' AND table_type = 'BASE TABLE'";
            if (await comando.ExecuteScalarAsync().ConfigureAwait(false) == null)
                return null;

            comando.CommandText = sqlServer
                ? "SELECT Versao FROM dbo.VersaoEsquema WHERE Id = 1"
                : "SELECT versao FROM public.versaoesquema WHERE id = 1";
            return (int?)await comando.ExecuteScalarAsync().ConfigureAwait(false);
        }

        public (string ConnectionString, string Mensagem) TestarConexao(BancoDTO dados)
        {
            try
            {
                var (conexaoTeste, configuracao) = DatabaseProviderResolver.Resolve(dados.Tipo) switch
                {
                    DatabaseProvider.SqlServer => CriarConexaoSqlServer(dados),
                    DatabaseProvider.Postgres => CriarConexaoPostgres(dados),
                    _ => throw new NotSupportedException("O provedor do banco de dados não é suportado.")
                };
                using var conexao = conexaoTeste;
                conexao.Open();
                return (configuracao, string.Empty);
            }
            catch (SqlException exception)
            {
                return (string.Empty, $"Não foi possível conectar ao SQL Server.\n{exception.Message}");
            }
            catch (NpgsqlException exception)
            {
                return (string.Empty, $"Não foi possível conectar ao PostgreSQL.\n{exception.Message}");
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException or TimeoutException)
            {
                return (string.Empty, $"Ocorreu um erro ao testar a conexão.\n{exception.Message}");
            }
        }

        private static (DbConnection Conexao, string Configuracao) CriarConexaoSqlServer(BancoDTO dados)
        {
            var opcoes = new SqlConnectionStringBuilder
            {
                DataSource = dados.Servidor,
                InitialCatalog = dados.Banco,
                UserID = dados.Usuario,
                Password = dados.Senha,
                TrustServerCertificate = true
            };
            var configuracao = opcoes.ConnectionString;
            opcoes.ConnectTimeout = 5;
            return (new SqlConnection(opcoes.ConnectionString), configuracao);
        }

        private static (DbConnection Conexao, string Configuracao) CriarConexaoPostgres(BancoDTO dados)
        {
            var opcoes = new NpgsqlConnectionStringBuilder
            {
                Host = dados.Servidor,
                Database = dados.Banco,
                Username = dados.Usuario,
                Password = dados.Senha
            };
            var configuracao = opcoes.ConnectionString;
            opcoes.Timeout = 5;
            return (new NpgsqlConnection(opcoes.ConnectionString), configuracao);
        }
    }
}
