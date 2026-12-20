using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.Images;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using JustDoTheWork.Controller;
using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Sistema.Forms;
using JustDoTheWork.Sistema.Services;
using JustDoTheWork.UI.Core;
using JustDoTheWork.UI.Core.Geral;
using System.Diagnostics;
using Timer = System.Windows.Forms.Timer;

namespace JustDoTheWork.Sistema.ControlPanel
{
    public partial class VisualizaExecucaoUserControl : XtraUserControl
    {
        readonly AtividadeController _atividadeController;
        readonly Timer timerAtualizaGrid;
        readonly LabelControl _avisoAtualizacao;
        readonly CancellationTokenSource _vidaDoPainel = new();
        bool _atualizandoGrid;
        bool _novaConsultaSolicitada;

        public VisualizaExecucaoUserControl()
        {
            InitializeComponent();
            DesignGrid.Configurar(gridPendentes, (colAtividadeId, 65), (colNomeAtividade, 250), (colNomeProjeto, 180));
            DesignGrid.Configurar(gridExecutando, (colAtividadeIdExecutando, 65), (colNomeAtividadeExecutando, 350), (colNomeProjetoExecutando, 220));
            DesignGrid.Configurar(gridPausado, (colAtividadeIdPausado, 65), (colNomeAtividadePausado, 350), (colNomeProjetoPausado, 220));
            var mostrarResponsavel = CompositionRoot.UsuarioAtual?.EhTechLead == true ||
                string.Equals(CompositionRoot.UsuarioAtual?.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase);
            DesignGrid.ConfigurarEtapaResponsavel(gridPendentes, mostrarResponsavel);
            DesignGrid.ConfigurarEtapaResponsavel(gridExecutando, mostrarResponsavel);
            DesignGrid.ConfigurarEtapaResponsavel(gridPausado, mostrarResponsavel);
            ConfigurarBotoesAcao(gridPendentes, colAcaoPendente, repositoryButtonAcaoPendente, ("Executar", StatusAtividade.Executando, "svgimages/arrows/next.svg"));
            ConfigurarBotoesAcao(gridExecutando, colAcaoExecutando, repositoryButtonAcaoExecutando, ("Pausar", StatusAtividade.Pausado, "svgimages/arrows/pause.svg"), ("Voltar para pendente", StatusAtividade.Pendente, "svgimages/history/undo.svg"), ("Avançar etapa / finalizar QA", StatusAtividade.Finalizado, "svgimages/icon%20builder/actions_check.svg"));
            ConfigurarBotoesAcao(gridPausado, colAcaoPausado, repositoryButtonAcaoPausado, ("Executar", StatusAtividade.Executando, "svgimages/arrows/next.svg"), ("Voltar para pendente", StatusAtividade.Pendente, "svgimages/history/undo.svg"));
            _atividadeController = CompositionRoot.CriarAtividadeController();
            if (CompositionRoot.UsuarioAtual?.EhTechLead == true)
            {
                ConfigurarBotoesAcao(gridPendentes, colAcaoPendente, repositoryButtonAcaoPendente);
                ConfigurarBotoesAcao(gridExecutando, colAcaoExecutando, repositoryButtonAcaoExecutando);
                ConfigurarBotoesAcao(gridPausado, colAcaoPausado, repositoryButtonAcaoPausado);
            }
            ConfigurarPermissoesLinha(gridPendentes, colAcaoPendente, repositoryButtonAcaoPendente);
            ConfigurarPermissoesLinha(gridExecutando, colAcaoExecutando, repositoryButtonAcaoExecutando);
            ConfigurarPermissoesLinha(gridPausado, colAcaoPausado, repositoryButtonAcaoPausado);
            colAtividadeId.MinWidth = 40;
            colNomeAtividade.MinWidth = 80;
            colNomeProjeto.MinWidth = 60;
            gridPendentes.Columns["NomeEtapa"].MinWidth = 90;
            gridPendentes.Columns["Responsavel"].MinWidth = 90;
            repositoryButtonAcaoPendente.ButtonClick += repositoryButtonAcaoPendente_ButtonClick;
            repositoryButtonAcaoExecutando.ButtonClick += repositoryButtonAcaoExecutando_ButtonClick;
            repositoryButtonAcaoPausado.ButtonClick += repositoryButtonAcaoPausado_ButtonClick;
            
            timerAtualizaGrid = new Timer(components) { Interval = 10000 };
            timerAtualizaGrid.Tick += timerAtualizaGrid_Tick;

            _avisoAtualizacao = new LabelControl
            {
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Top,
                Height = 28,
                Padding = new Padding(8, 0, 0, 0),
                Text = "Não foi possível atualizar o quadro. Nova tentativa em instantes.",
                Visible = false
            };
            Controls.Add(_avisoAtualizacao);
            Disposed += (_, _) =>
            {
                _vidaDoPainel.Cancel();
                _vidaDoPainel.Dispose();
            };
        }        

        async void VisualizaExecucaoUserControl_Load(object sender, EventArgs e)
        { 
            timerAtualizaGrid.Start();
            await AtualizaGridAsync();
        }

        async Task AtualizaGridAsync(bool solicitarNovaConsulta = false)
        {
            if (IsDisposed || Disposing)
                return;

            if (_atualizandoGrid)
            {
                _novaConsultaSolicitada |= solicitarNovaConsulta;
                return;
            }

            var cancelamento = _vidaDoPainel.Token;
            _atualizandoGrid = true;
            try
            {
                do
                {
                    _novaConsultaSolicitada = false;
                    List<ResultadoPesquisaAtividadeDTO> atividades;
                    try
                    {
                        atividades = await _atividadeController.PesquisarPorStatusAsync(
                            [(int)StatusAtividade.Pendente, (int)StatusAtividade.Executando, (int)StatusAtividade.Pausado], cancelamento);
                    }
                    catch (OperationCanceledException) when (cancelamento.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception erro)
                    {
                        if (!cancelamento.IsCancellationRequested)
                            _avisoAtualizacao.Visible = true;
                        Trace.TraceWarning("Não foi possível atualizar o quadro de atividades. {0}", erro.GetType().Name);
                        continue;
                    }

                    if (cancelamento.IsCancellationRequested || _novaConsultaSolicitada)
                        continue;

                    var dados = atividades.ToLookup(atividade => atividade.Status);
                    AtualizaDadosGrid(gridPendentes, dados[StatusAtividade.Pendente]);
                    AtualizaDadosGrid(gridExecutando, dados[StatusAtividade.Executando]);
                    AtualizaDadosGrid(gridPausado, dados[StatusAtividade.Pausado]);
                    _avisoAtualizacao.Visible = false;
                } while (_novaConsultaSolicitada && !cancelamento.IsCancellationRequested);
            }
            finally
            {
                _atualizandoGrid = false;
            }
        }

        static void AtualizaDadosGrid(GridView grid, IEnumerable<ResultadoPesquisaAtividadeDTO> atividades)
        {
            var idEmFoco = (grid.GetFocusedRow() as ResultadoPesquisaAtividadeDTO)?.Id;
            grid.GridControl.DataSource = atividades.ToList();
            if (idEmFoco.HasValue)
            {
                var linha = grid.LocateByValue(nameof(ResultadoPesquisaAtividadeDTO.Id), idEmFoco.Value);
                if (grid.IsDataRow(linha))
                    grid.FocusedRowHandle = linha;
            }
        }

        void ConfigurarBotoesAcao(GridView gridView, GridColumn coluna, RepositoryItemButtonEdit repository, params (string legenda, StatusAtividade novoStatus, string icone)[] acoes)
        {
            const int larguraBotao = 28;
            const int espacoPorBotao = 40;
            repository.BorderStyle = BorderStyles.NoBorder;
            repository.Buttons.Clear();
            repository.Buttons.Add(new EditorButton(ButtonPredefines.Search)
            {
                ToolTip = "Visualizar atividade e histórico de execução",
                Width = larguraBotao
            });

            foreach (var (legenda, novoStatus, icone) in acoes)
            {
                var botao = new EditorButton(ButtonPredefines.Glyph)
                {
                    ToolTip = legenda,
                    Tag = novoStatus,
                    Width = larguraBotao
                };
                botao.ImageOptions.SvgImage = ImageResourceCache.Default.GetSvgImage(icone);
                botao.ImageOptions.SvgImageSize = new Size(16, 16);
                botao.ImageOptions.Location = ImageLocation.MiddleCenter;
                repository.Buttons.Add(botao);
            }

            // Reserva folga para o tamanho mínimo dos botões no tema da grid.
            var larguraColuna = repository.Buttons.Count * espacoPorBotao + 8;
            coluna.Caption = "Ações";
            coluna.OptionsColumn.FixedWidth = true;
            coluna.OptionsColumn.AllowSize = false;
            coluna.MinWidth = larguraColuna;
            coluna.MaxWidth = larguraColuna;
            coluna.Width = larguraColuna;
            gridView.RowHeight = 32;
        }

        async void repositoryButtonAcaoPendente_ButtonClick(object sender, ButtonPressedEventArgs e)
            => await ExecutaAcaoGridAsync(gridPendentes, e.Button);

        async void repositoryButtonAcaoExecutando_ButtonClick(object sender, ButtonPressedEventArgs e)
            => await ExecutaAcaoGridAsync(gridExecutando, e.Button);

        async void repositoryButtonAcaoPausado_ButtonClick(object sender, ButtonPressedEventArgs e)
            => await ExecutaAcaoGridAsync(gridPausado, e.Button);

        void ConfigurarPermissoesLinha(GridView grid, GridColumn coluna, RepositoryItemButtonEdit original)
        {
            var somenteLeitura = (RepositoryItemButtonEdit)original.Clone();
            while (somenteLeitura.Buttons.Count > 1)
                somenteLeitura.Buttons.RemoveAt(1);
            grid.GridControl.RepositoryItems.Add(somenteLeitura);
            somenteLeitura.ButtonClick += async (_, e) => await ExecutaAcaoGridAsync(grid, e.Button);
            grid.CustomRowCellEdit += (_, e) =>
            {
                if (e.Column != coluna || grid.GetRow(e.RowHandle) is not ResultadoPesquisaAtividadeDTO linha)
                    return;
                var atividade = VersaoDaLinha(linha);
                if (!_atividadeController.PodeMovimentar(atividade) && !_atividadeController.PodeAssumir(atividade))
                    e.RepositoryItem = somenteLeitura;
            };
        }

        static AtividadeDTO VersaoDaLinha(ResultadoPesquisaAtividadeDTO atividade)
            => new() { Id = atividade.Id, Status = atividade.Status, Etapa = atividade.Etapa,
                UsuarioResponsavelId = atividade.UsuarioResponsavelId, RetornoExclusivo = atividade.RetornoExclusivo };

        async Task ExecutaAcaoGridAsync(GridView gridView, EditorButton botao)
        {
            if (!gridView.IsDataRow(gridView.FocusedRowHandle) || gridView.GetFocusedRow() is not ResultadoPesquisaAtividadeDTO atividade || atividade.Id <= 0)
                return;

            if (botao.Kind == ButtonPredefines.Search)
            {
                using var formVisualizaAtividade = new FormVisualizaAtividade(atividade.Id);
                formVisualizaAtividade.ShowDialog(FindForm());
                await AtualizaGridAsync(solicitarNovaConsulta: true);
                return;
            }

            if (botao.Tag is StatusAtividade novoStatus)
            {
                if (novoStatus == StatusAtividade.Finalizado)
                {
                    var dados = _atividadeController.BuscarPorId(atividade.Id);
                    if (dados != null && FluxoAtividadeService.AvancarAtividade(_atividadeController, dados, FindForm()))
                        await AtualizaGridAsync(solicitarNovaConsulta: true);
                    return;
                }
                await ExecutaAcaoAlterarStatusAsync(atividade, novoStatus);
            }
        }

        async Task ExecutaAcaoAlterarStatusAsync(ResultadoPesquisaAtividadeDTO atividade, StatusAtividade novoStatus)
        {
            var mensagemRetornoAlteracaoStatus = _atividadeController.AlterarStatus(VersaoDaLinha(atividade), (int)novoStatus);

            if (!string.IsNullOrWhiteSpace(mensagemRetornoAlteracaoStatus))
            {
                MessageService.Atencao(mensagemRetornoAlteracaoStatus);
                return;
            }

            await AtualizaGridAsync(solicitarNovaConsulta: true);
        }

        async void timerAtualizaGrid_Tick(object sender, EventArgs e)
            => await AtualizaGridAsync();
    }        
}
