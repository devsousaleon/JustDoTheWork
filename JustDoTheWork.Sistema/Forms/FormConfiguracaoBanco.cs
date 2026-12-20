using DevExpress.XtraEditors;
using JustDoTheWork.Controller;
using JustDoTheWork.DTO;
using JustDoTheWork.UI.Core.Geral;
using System.Configuration;
using System.IO;
using System.Security.Cryptography;

namespace JustDoTheWork.Sistema.Forms
{
    public partial class FormConfiguracaoBanco : XtraForm
    {
        private readonly BancoController _bancoController;

        public FormConfiguracaoBanco()
        {
            InitializeComponent();
            _bancoController = CompositionRoot.CriarBancoController();
        }

        void FormConfiguracaoBanco_Load(object sender, EventArgs e)
            => AtualizarCamposHabilitados();

        void comboTipoBanco_SelectedIndexChanged(object sender, EventArgs e)
            => AtualizarCamposHabilitados();

        private void AtualizarCamposHabilitados()
        {
            bool habilitado = comboTipoBanco.SelectedIndex is 0 or 1;
            txtServidor.Enabled = habilitado;
            txtBanco.Enabled = habilitado;
            txtSenhaBanco.Enabled = habilitado;
            txtUsuarioBanco.Enabled = habilitado;
        }

        void comboTipoBanco_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode is Keys.Delete or Keys.Back)
                comboTipoBanco.SelectedIndex = -1;
        }

        void btnFecharConfiguracaoBanco_Click(object sender, EventArgs e)
            => MessageService.Cancelar(this, "Deseja realmente cancelar esta configuração?\nAs informações preenchidas serão descartadas.");

        void btnSalvarConfiguracaoBanco_Click(object sender, EventArgs e)
            => TestarConfiguracao(salvar: true);

        private void btnTestarConexao_Click(object sender, EventArgs e)
            => TestarConfiguracao(salvar: false);

        private void TestarConfiguracao(bool salvar)
        {
            var (nome, provedor) = comboTipoBanco.SelectedIndex switch
            {
                0 => ("SqlServer", "Microsoft.Data.SqlClient"),
                1 => ("Postgres", "Npgsql"),
                _ => (string.Empty, string.Empty)
            };
            var dados = new BancoDTO
            {
                Tipo = provedor,
                Servidor = txtServidor.Text,
                Banco = txtBanco.Text,
                Usuario = txtUsuarioBanco.Text,
                Senha = txtSenhaBanco.Text
            };

            var mensagem = ValidarDados(dados);
            if (mensagem.Length > 0)
            {
                MessageService.Atencao(mensagem);
                return;
            }

            var (connectionString, erroConexao) = _bancoController.TestarConexao(dados);
            if (erroConexao.Length > 0)
            {
                MessageService.Erro(erroConexao);
                return;
            }

            if (!salvar)
            {
                MessageService.Sucesso("Conexão estabelecida com sucesso!");
                return;
            }

            try
            {
                SalvarConnectionString(nome, connectionString, provedor);
            }
            catch (Exception erro) when (erro is ConfigurationErrorsException or IOException or UnauthorizedAccessException or CryptographicException)
            {
                MessageService.Erro("Não foi possível salvar a configuração do banco. Verifique o acesso ao arquivo de configuração.");
                return;
            }

            MessageService.Sucesso("Configuração realizada corretamente!\nO Sistema será encerrado e poderá ser iniciado novamente já configurado.");
            Application.Exit();
        }

        private static string ValidarDados(BancoDTO dados)
        {
            if (dados.Tipo.Length == 0)
                return "Necessário informar o tipo do banco de dados!";

            if (string.IsNullOrWhiteSpace(dados.Servidor))
                return "Necessário informar o nome do servidor!";

            if (string.IsNullOrWhiteSpace(dados.Banco))
                return "Necessário informar o banco de dados!";

            if (string.IsNullOrWhiteSpace(dados.Usuario))
                return "Necessário informar o usuário para acesso ao banco!";

            if (string.IsNullOrWhiteSpace(dados.Senha))
                return "Necessário informar a senha para acesso ao banco!";

            return string.Empty;
        }

        private static void SalvarConnectionString(string nome, string connectionString, string providerName)
        {
            var configurationManager = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            var connectionStringsSection = configurationManager.ConnectionStrings;
            var connectionStrings = connectionStringsSection.ConnectionStrings;

            connectionStrings.Remove("SqlServer");
            connectionStrings.Remove("Postgres");

            var settings = new ConnectionStringSettings(nome, connectionString, providerName);

            connectionStrings.Add(settings);

            if (!connectionStringsSection.SectionInformation.IsProtected)
                connectionStringsSection.SectionInformation.ProtectSection("DataProtectionConfigurationProvider");

            connectionStringsSection.SectionInformation.ForceSave = true;

            configurationManager.Save(ConfigurationSaveMode.Modified);
        }
    }
}
