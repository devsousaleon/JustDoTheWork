using DevExpress.Utils;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using DevExpress.XtraTab.ViewInfo;
using DevExpress.Images;
using JustDoTheWork.Sistema.ControlPanel;
using JustDoTheWork.Sistema.Services;
using JustDoTheWork.Controller;
using JustDoTheWork.Entity;

namespace JustDoTheWork.Sistema.Forms
{
    public partial class FormPrincipal : XtraForm
    {
        private readonly int? _usuarioId;

        public FormPrincipal() : this(null)
        {
        }

        public FormPrincipal(int? usuarioId)
        {
            InitializeComponent();
            _usuarioId = usuarioId;
            btnTemaClaro.ImageOptions.SvgImage = ImageResourceCache.Default.GetSvgImage("svgimages/icon%20builder/weather_sunny.svg");
            btnTemaEscuro.ImageOptions.SvgImage = ImageResourceCache.Default.GetSvgImage("svgimages/icon%20builder/weather_moon.svg");
            var botaoTemaAtual = TemaService.Escuro ? btnTemaEscuro : btnTemaClaro;
            botaoTemaAtual.Checked = true;
        }

        void btnTema_Click(object sender, EventArgs e)
        {
            var botaoTema = (CheckButton)sender;
            TemaService.Altera(botaoTema == btnTemaEscuro);
            botaoTema.Checked = true;
        }

        void FormPrincipal_Load(object sender, EventArgs e)
        {
            var usuario = CompositionRoot.UsuarioAtual ?? throw new InvalidOperationException("É necessário entrar no sistema com um usuário cadastrado.");
            Text = $"JustDoTheWork — {usuario.Nome} ({usuario.TipoUsuario})";
            accordionElementUsuarios.Visible = usuario.EhTechLead;
            var podeAdministrar = usuario.EhTechLead || string.Equals(usuario.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase);
            accordionElementCadastro.Visible = podeAdministrar;
            accordionElementAtividades.Visible = podeAdministrar;
            accordionElementModeloRelatorio.Visible = podeAdministrar;
            accordionElementRelatorioExecucao.Text = podeAdministrar ? "Relatório de Execuções" : "Minhas execuções";
            CarregaTelaPrincipalExecucao(new VisualizaExecucaoUserControl());
        }

        void CarregaTelaPrincipalExecucao(XtraUserControl xtraUserControl)
        {
            tabTarefas.Controls.Clear();
            tabTarefas.Controls.Add(xtraUserControl);
            xtraUserControl.Dock = DockStyle.Fill;

            tabTarefas.ShowCloseButton = DefaultBoolean.False;
        }

        XtraTabPage CarregaDadosTabControl(string nomeTab, Func<XtraUserControl> criaControle)
        {
            var aba = tabControlPrincipal.TabPages.Cast<XtraTabPage>()
                .FirstOrDefault(pagina => string.Equals(pagina.Text, nomeTab, StringComparison.OrdinalIgnoreCase));
            if (aba == null)
            {
                var controle = criaControle();
                controle.Dock = DockStyle.Fill;
                aba = tabControlPrincipal.TabPages.Add();
                aba.Text = nomeTab;
                aba.Controls.Add(controle);
            }

            tabControlPrincipal.SelectedTabPage = aba;
            accordionControlMenu.OptionsMinimizing.State = AccordionControlState.Minimized;
            return aba;
        }

        XtraTabPage CarregaCadastroAtividade()
            => CarregaDadosTabControl("Cadastro de Atividades", () =>
            {
                var cadastroAtividadeUserControl = new CadastroAtividadeUserControl();
                cadastroAtividadeUserControl.InclusaoSolicitada += CadastroAtividadeUserControl_InclusaoSolicitada;
                return cadastroAtividadeUserControl;
            });

        void CadastroAtividadeUserControl_InclusaoSolicitada(object sender, EventArgs e)
            => CarregaDadosTabControl("Nova atividade", () =>
            {
                var inclusaoAtividadeUserControl = new InclusaoAtividadeUserControl();
                inclusaoAtividadeUserControl.AtividadeIncluida += InclusaoAtividadeUserControl_AtividadeIncluida;
                inclusaoAtividadeUserControl.FechamentoSolicitado += InclusaoAtividadeUserControl_FechamentoSolicitado;
                return inclusaoAtividadeUserControl;
            });

        void InclusaoAtividadeUserControl_AtividadeIncluida(object sender, EventArgs e)
        {
            var inclusaoAtividadeUserControl = (InclusaoAtividadeUserControl)sender;
            FechaAba((XtraTabPage)inclusaoAtividadeUserControl.Parent);

            var abaCadastro = CarregaCadastroAtividade();
            var cadastroAtividadeUserControl = (CadastroAtividadeUserControl)abaCadastro.Controls[0];
            cadastroAtividadeUserControl.AtualizaAposInclusao();
        }

        void InclusaoAtividadeUserControl_FechamentoSolicitado(object sender, EventArgs e)
            => SolicitaFechamentoAba((XtraTabPage)((InclusaoAtividadeUserControl)sender).Parent);

        void AbreNovaJanela_Click(object sender, EventArgs e)
        {
            if (sender is not AccordionControlElement elemento)
                return;
            var usuario = CompositionRoot.UsuarioAtual;
            var podeAdministrar = usuario?.EhTechLead == true || string.Equals(usuario?.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase);
            if ((elemento.Tag is "Atividades" or "ModelosRelatorio" && !podeAdministrar) || (elemento.Tag is "Usuarios" && usuario?.EhTechLead != true))
                return;

            switch (elemento.Tag)
            {
                case "Atividades": CarregaCadastroAtividade(); return;
                case "ModelosRelatorio": CarregaDadosTabControl("Modelos de Relatório", () => new CadastroModeloRelatorioUserControl()); return;
                case "Usuarios": CarregaDadosTabControl("Cadastro de Usuários", () => new CadastroUsuarioUserControl()); return;
                case "RelatorioExecucao": CarregaDadosTabControl("Execuções realizadas", () => new HistoricoUserControl(_usuarioId)); return;
            }
        }

        private void tabControlPrincipal_CloseButtonClick(object sender, EventArgs e)
        {
            if (e is not ClosePageButtonEventArgs argumentos)
                return;

            if (argumentos.Page is not XtraTabPage aba)
                return;

            SolicitaFechamentoAba(aba);
        }

        void SolicitaFechamentoAba(XtraTabPage aba)
        {
            if (aba == tabTarefas || !ConfirmaFechamentoAba(aba))
                return;

            FechaAba(aba);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel)
                return;

            e.Cancel = tabControlPrincipal.TabPages.Cast<XtraTabPage>().Any(aba => !ConfirmaFechamentoAba(aba));
        }

        static bool ConfirmaFechamentoAba(XtraTabPage aba)
            => aba.Controls.OfType<InclusaoAtividadeUserControl>().All(controle => controle.ConfirmaFechamento());

        void FechaAba(XtraTabPage aba)
        {
            tabControlPrincipal.TabPages.Remove(aba);
            aba.Dispose();
        }
    }
}
