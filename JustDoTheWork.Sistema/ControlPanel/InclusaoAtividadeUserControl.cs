using DevExpress.XtraEditors;
using JustDoTheWork.Controller;
using JustDoTheWork.DTO;
using JustDoTheWork.Sistema.Forms;
using JustDoTheWork.UI.Core;
using JustDoTheWork.UI.Core.Geral;

namespace JustDoTheWork.Sistema.ControlPanel
{
    public partial class InclusaoAtividadeUserControl : XtraUserControl
    {
        private readonly AtividadeController _atividadeController;
        private readonly ProjetoController _projetoController;
        private string _descricaoInicial;
        private bool _atividadeSalva;

        internal event EventHandler AtividadeIncluida;
        internal event EventHandler FechamentoSolicitado;

        public InclusaoAtividadeUserControl()
        {
            InitializeComponent();
            _atividadeController = CompositionRoot.CriarAtividadeController();
            _projetoController = CompositionRoot.CriarProjetoController();
            bindingSourceAtividade.DataSource = new AtividadeDTO();
        }

        void InclusaoAtividadeUserControl_Load(object sender, EventArgs e)
        {
            btnSalvarCadastroAtividade.Enabled = _atividadeController.PodeCadastrar;
            groupInfoAtividade.Text = "Dados da atividade — início pendente com Historiador";
            AtualizaComboBoxProjeto();
            _descricaoInicial = richEditDescricaoAtividade.RtfText;
        }

        void btnFecharCadastroAtividade_Click(object sender, EventArgs e)
            => FechamentoSolicitado?.Invoke(this, EventArgs.Empty);

        internal bool ConfirmaFechamento()
        {
            var temAlteracoes = !_atividadeSalva && (!string.IsNullOrEmpty(txtNomeAtividade.Text) ||
                comboProjeto.EditValue is int ||
                (_descricaoInicial != null && richEditDescricaoAtividade.RtfText != _descricaoInicial));

            return !temAlteracoes ||
                XtraMessageBox.Show(FindForm(), "Descartar os dados da nova atividade?", "Nova atividade",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void btnSalvarCadastroAtividade_Click(object sender, EventArgs e)
        {
            var atividadeDTO = bindingSourceAtividade.Current as AtividadeDTO;

            atividadeDTO.ProjetoId = comboProjeto.EditValue is int projetoId ? projetoId : null;
            atividadeDTO.Descricao = richEditDescricaoAtividade.Document.GetOpenXmlBytes(richEditDescricaoAtividade.Document.Range);
            atividadeDTO.UsuarioResponsavelId = CompositionRoot.UsuarioAtual?.EhTechLead == true ? null : CompositionRoot.UsuarioAtual?.Id;

            var mensagemRetornoInclusaoAtividade = _atividadeController.Inclusao(atividadeDTO);

            if (!string.IsNullOrEmpty(mensagemRetornoInclusaoAtividade))
            {
                MessageService.Atencao(mensagemRetornoInclusaoAtividade);
                return;
            }

            _atividadeSalva = true;
            MessageService.Sucesso("Atividade cadastrada com sucesso!");
            AtividadeIncluida?.Invoke(this, EventArgs.Empty);
        }

        void btnAdicionarProjeto_Click(object sender, EventArgs e)
        {
            using var formCadastroProjeto = new FormCadastroProjeto();
            if (formCadastroProjeto.ShowDialog(FindForm()) == DialogResult.OK)
                AtualizaComboBoxProjeto();
        }

        void AtualizaComboBoxProjeto()
            => UIMethodsService.AtualizaComboBoxProjeto(_projetoController, comboProjeto);

        void btnEditarTextoAtividade_Click(object sender, EventArgs e)
        {
            using var formEditaTexto = new FormEditaTexto(richEditDescricaoAtividade.RtfText);
            if (formEditaTexto.ShowDialog(FindForm()) == DialogResult.OK)
                richEditDescricaoAtividade.RtfText = formEditaTexto.TextoEditado;
        }
    }
}
