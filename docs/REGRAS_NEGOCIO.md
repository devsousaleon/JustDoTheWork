# Regras de negócio do JustDoTheWork

Versão de referência **1.6.0 — desktop**. Conferência realizada em **20/11/2026**, com base no código do repositório, no commit `9eaa48d`.

Este documento reúne as regras implementadas para projetos, atividades, execução do trabalho, usuários, histórico e impressão. A conferência foi feita por leitura dos controllers, repositories, entidades, serviços e formulários. A seção final indica os arquivos que fundamentam as regras.

## 1. Conceitos do sistema

| Conceito | Significado |
| --- | --- |
| Projeto | Agrupa atividades relacionadas. |
| Atividade | Unidade de trabalho com nome, requisitos, projeto, status, etapa e responsável atual. |
| Status | Situação operacional da atividade, como Pendente, Executando ou Pausado. |
| Etapa | Posição da atividade no fluxo Historiador → Desenvolvedor → QA Tester → Finalizada. |
| Responsável atual | Usuário vinculado à atividade na etapa atual. Nas filas compartilhadas, a indicação pode ser substituída por quem assumir a pendência. |
| Execução | Período de trabalho de uma atividade, com início, fim, autor e etapa. Uma atividade pode acumular vários períodos. |
| Retorno exclusivo | Reserva de uma correção para o desenvolvedor anterior após uma devolução pelo QA. |
| Modelo de relatório | Documento formatado usado para gerar a impressão dos períodos de execução. |

Uma atividade tem um responsável atual por vez. O histórico mantém a autoria dos períodos anteriores mesmo depois da troca desse responsável.

## 2. Perfis e permissões

Os quatro perfis reconhecidos são **Historiador**, **Desenvolvedor**, **QA Tester** e **Tech Lead**. O sistema identifica o perfil pela descrição cadastrada em `TipoUsuario`, desconsiderando diferenças entre maiúsculas e minúsculas. Os IDs dos perfis são consultados no banco.

### 2.1. Visibilidade das atividades

| Perfil | Atividades acessíveis |
| --- | --- |
| Historiador | Todas, de qualquer etapa, responsável ou status, incluindo canceladas e finalizadas. |
| Tech Lead | Todas, de qualquer etapa, responsável ou status, incluindo canceladas e finalizadas. |
| Desenvolvedor | Pendentes da etapa Desenvolvedor na fila compartilhada. Em Executando ou Pausado, somente as atribuídas ao próprio usuário. Correções com retorno exclusivo ficam visíveis apenas ao desenvolvedor reservado. |
| QA Tester | Pendentes da etapa QA Tester na fila compartilhada. Em Executando ou Pausado, somente as atribuídas ao próprio usuário. |

O mesmo escopo é aplicado à pesquisa, ao painel e à abertura de uma atividade por ID. Os filtros informados na tela são aplicados sobre o conjunto que o perfil pode consultar.

### 2.2. Operações por perfil

| Operação | Historiador | Desenvolvedor | QA Tester | Tech Lead |
| --- | --- | --- | --- | --- |
| Cadastrar atividade | Permitido | Bloqueado | Bloqueado | Permitido |
| Assumir pendência compartilhada | Atua na própria atribuição de Historiador | Permitido na etapa Desenvolvedor, respeitando retorno exclusivo | Permitido na etapa QA Tester | Bloqueado |
| Executar, pausar e retomar | Própria atividade na etapa Historiador | Própria atividade na etapa Desenvolvedor | Própria atividade na etapa QA Tester | Bloqueado |
| Editar atividade | Própria atividade aberta na etapa Historiador | Própria atividade em execução ou pausada na etapa Desenvolvedor | Própria atividade em execução ou pausada na etapa QA Tester | Qualquer atividade, inclusive cancelada ou finalizada |
| Avançar etapa | Própria atividade aberta na etapa Historiador | Própria atividade em execução ou pausada na etapa Desenvolvedor | Conclui a própria atividade em execução ou pausada na etapa QA Tester | Bloqueado |
| Devolver ao desenvolvedor | Bloqueado | Bloqueado | Própria atividade em execução ou pausada na etapa QA Tester | Bloqueado |
| Cancelar atividade | Própria atividade aberta na etapa Historiador | Própria atividade em execução ou pausada na etapa Desenvolvedor | Própria atividade em execução ou pausada na etapa QA Tester | Qualquer atividade aberta |
| Excluir atividade | Conforme as condições da seção 7 | Bloqueado | Bloqueado | Conforme as condições da seção 7 |
| Vincular responsável a atividade aberta sem atribuição | Bloqueado | Bloqueado | Bloqueado | Permitido, com perfil compatível com a etapa |
| Consultar histórico | Todos os períodos | Próprios períodos e registros legados acessíveis | Próprios períodos e registros legados acessíveis | Todos os períodos |
| Gerenciar modelos e imprimir histórico | Permitido | Bloqueado | Bloqueado | Permitido |
| Administrar usuários | Bloqueado | Bloqueado | Bloqueado | Permitido |

Para movimentar uma atividade, o usuário precisa ser seu responsável, ter o perfil correspondente à etapa e atuar em um status aberto. Desenvolvedor e QA precisam assumir a pendência por **Executar** antes de editar, encaminhar, cancelar ou concluir.

O menu de Historiador e Tech Lead disponibiliza os cadastros de atividades e modelos e o **Relatório de Execuções**. O cadastro de usuários é exclusivo do Tech Lead. Desenvolvedor e QA acessam o quadro de tarefas e **Minhas execuções**. Os repositories também verificam as permissões ao gravar alterações.

## 3. Cadastro de projetos e atividades

### 3.1. Projetos

- O nome é obrigatório e aceita até **50 caracteres** na inclusão pelo controller. Espaços nas extremidades são removidos ao gravar.
- A interface permite criar um projeto durante o cadastro da atividade e atualizar a lista de projetos para seleção.
- O repository exige sessão válida para consultar, incluir, editar ou excluir projetos. O formulário de inclusão é acessado pelo cadastro de atividades.
- A exclusão é recusada quando existe qualquer atividade vinculada ao projeto.

### 3.2. Inclusão de atividades

- Historiador e Tech Lead podem cadastrar atividades.
- O nome é obrigatório e aceita até **50 caracteres**. Espaços nas extremidades são removidos ao gravar.
- O projeto é obrigatório e precisa existir no banco.
- A descrição guarda os requisitos em documento Open XML, com tamanho de até **10 MiB**.
- O cadastro inicial aceita descrição vazia. O avanço exige conteúdo válido, conforme a seção 5.
- Toda nova atividade inicia com status **Pendente**, etapa **Historiador**, data de criação preenchida e data de finalização vazia.
- Quando o Historiador cadastra, ele é definido como responsável inicial.
- Pela tela atual, o Tech Lead cadastra sem responsável inicial e pode usar **Vincular responsável** para indicar um Historiador. A persistência também aceita um Historiador válido informado na inclusão.

Atividades antigas sem projeto permanecem consultáveis, identificadas como **Sem projeto**. Salvar uma edição, avançar ou devolver exige vincular um projeto existente.

### 3.3. Edição de atividades

A edição atualiza nome, projeto e descrição. As permissões da seção 2 determinam quem pode salvar. Status, etapa e atribuição são modificados pelas operações específicas do fluxo.

Quando a descrição permanece sem edição, o formulário preserva os bytes originais do documento. Uma ficha desatualizada pode ter a gravação recusada, conforme a seção 13.

## 4. Status, etapas e períodos de execução

### 4.1. Status persistidos

| ID | Status | Comportamento |
| --- | --- | --- |
| 1 | Análise | Status legado, contemplado na atualização de bases e na regra de exclusão inicial. |
| 2 | Pendente | Aguardando início ou retomada pela fila. |
| 3 | Executando | Trabalho iniciado, com período de execução aberto. |
| 4 | Pausado | Trabalho interrompido, com o período anterior encerrado. |
| 5 | Cancelado | Atividade encerrada por cancelamento, com data de finalização. |
| 6 | Finalizado | Atividade concluída pelo QA, com etapa Finalizada e data de finalização. |

O fluxo considera **Pendente**, **Executando** e **Pausado** como status abertos. O quadro principal reúne esses três grupos e atualiza a consulta a cada **10 segundos**.

### 4.2. Etapas persistidas

| ID | Etapa | Perfil responsável pelo trabalho |
| --- | --- | --- |
| 1 | Historiador | Historiador |
| 2 | Desenvolvedor | Desenvolvedor |
| 3 | QA Tester | QA Tester |
| 4 | Finalizada | Registra a conclusão do fluxo |

### 4.3. Transições operacionais

| Status atual | Ação | Novo status | Efeito no histórico |
| --- | --- | --- | --- |
| Pendente | Executar | Executando | Abre um novo período e registra autor e etapa. Em Desenvolvimento e QA, atribui a atividade a quem assumiu. |
| Executando | Pausar | Pausado | Encerra o período aberto. |
| Executando | Voltar para pendente | Pendente | Encerra o período aberto e devolve a atividade à fila da etapa. |
| Pausado | Executar | Executando | Abre um novo período para a retomada. |
| Pausado | Voltar para pendente | Pendente | Devolve a atividade à fila, preservando os períodos já encerrados. |

Cada início ou retomada gera um registro de execução. Antes de abrir um período, o sistema verifica se a atividade já possui uma execução sem data de fim e, nesse caso, recusa a ação.

Avanço, devolução, cancelamento e vinculação de responsável encerram os períodos que estiverem abertos na atividade, dentro da mesma transação da mudança. A conclusão é realizada pelo avanço da etapa de QA.

## 5. Encaminhamento e conclusão

```mermaid
flowchart LR
    H[Historiador] -->|Indicar Desenvolvedor| D[Desenvolvedor]
    D -->|Indicar QA Tester| Q[QA Tester]
    Q -->|Aprovar e finalizar| F[Finalizada]
    Q -->|Devolver para correção exclusiva| D
```

### 5.1. Condições para avançar

- O usuário deve estar autorizado a movimentar a atividade na etapa atual.
- Nome e projeto precisam atender às validações do cadastro.
- A descrição deve ser um documento Open XML válido com texto visível ou imagem. Conteúdo composto apenas por espaços ou caracteres invisíveis tratados pela validação é recusado.
- Ao encaminhar do Historiador, é obrigatório indicar um usuário existente do perfil Desenvolvedor.
- Ao encaminhar do Desenvolvedor, é obrigatório indicar um usuário existente do perfil QA Tester.
- O Historiador pode avançar uma atividade própria ainda pendente. Desenvolvedor e QA precisam tê-la assumido e podem avançar enquanto Executando ou Pausado.

### 5.2. Efeitos do avanço

- Salva nome, projeto e descrição enviados na ficha.
- Encerra as execuções abertas da atividade.
- Ao sair do Desenvolvimento, registra o responsável como último desenvolvedor.
- Remove a marca de retorno exclusivo.
- Ao encaminhar ao Desenvolvedor ou QA, altera a etapa, define o destinatário indicado, retorna o status para **Pendente** e mantém a data de finalização vazia.
- Ao concluir o QA, define status **Finalizado**, etapa **Finalizada** e data de finalização. O QA permanece como último responsável da atividade.

O destinatário indicado em uma pendência normal é uma referência inicial. Outro profissional do mesmo perfil pode assumir essa tarefa pela fila compartilhada. A reserva de uma correção segue a seção 6.

## 6. Filas compartilhadas e devolução para correção

### 6.1. Como assumir pendências

Ao clicar em **Executar** numa pendência de Desenvolvimento ou QA, o usuário passa a ser seu responsável e abre uma execução com sua autoria e etapa. A atribuição e o período são confirmados juntos.

Enquanto Executando ou Pausado, a atividade fica acessível no quadro do próprio especialista. Ao voltar para Pendente, uma atividade normal fica disponível novamente para a equipe da etapa. O responsável anterior pode continuar gravado, mas outro profissional pode assumir a fila normal.

### 6.2. Devolução pelo QA

A ação **Devolver ao desenvolvedor** exige que o usuário seja o QA responsável pela atividade em execução ou pausada.

O desenvolvedor de destino é determinado nesta ordem.

1. Autor da última execução encerrada na etapa Desenvolvedor, ordenada pela data de fim mais recente e, em caso de empate, pelo maior ID.
2. Na ausência de um período com autoria, o usuário registrado em `UltimoDesenvolvedorId`.

O usuário encontrado precisa continuar cadastrado com perfil Desenvolvedor. Quando falta evidência do desenvolvedor anterior ou seu perfil está incompatível, a devolução é recusada. A mensagem orienta o Tech Lead a regularizar o histórico quando falta autoria.

Ao devolver, o sistema salva os dados da ficha, encerra períodos abertos e define etapa **Desenvolvedor**, status **Pendente**, data de finalização vazia e responsável igual ao desenvolvedor identificado. Também registra `RetornoExclusivo = true`.

### 6.3. Reserva da correção

Na fila dos desenvolvedores, a pendência devolvida fica visível e disponível para execução apenas ao desenvolvedor reservado. Historiador e Tech Lead mantêm seu acesso de consulta. Pausar, retomar ou voltar para Pendente conserva essa reserva. O próximo avanço remove o retorno exclusivo e encaminha a atividade novamente ao QA indicado.

## 7. Cancelamento, exclusão e vínculo de responsável

### 7.1. Cancelamento

O responsável pode cancelar uma atividade quando atende às condições de movimentação da etapa. O Tech Lead pode cancelar qualquer atividade aberta.

O cancelamento encerra as execuções abertas, altera o status para **Cancelado** e preenche a data de finalização. A etapa, o responsável e o histórico já registrado são preservados.

### 7.2. Exclusão

A exclusão exige simultaneamente as condições abaixo.

1. Usuário Tech Lead ou Historiador responsável pela atividade.
2. Etapa Historiador.
3. Status Pendente ou Análise.
4. Ausência de qualquer execução vinculada, inclusive períodos já encerrados.

Quando há execuções, o sistema recusa a exclusão e orienta o cancelamento.

### 7.3. Vinculação de responsável

O Tech Lead pode usar **Vincular responsável** em atividades abertas que estejam sem atribuição. O usuário escolhido precisa existir e ter o perfil correspondente à etapa atual.

A operação encerra períodos abertos, atribui o responsável selecionado e coloca a atividade em Pendente. Essa ação atende tanto atividades antigas sem vínculo quanto cadastros feitos pelo Tech Lead sem responsável inicial.

## 8. Histórico e pesquisas

### 8.1. Autoria e acesso aos períodos

- Cada novo período registra atividade, início, usuário executor e etapa. A data de fim é preenchida no encerramento.
- Historiador e Tech Lead consultam todos os períodos.
- Desenvolvedor e QA consultam períodos de sua própria autoria, inclusive depois que a atividade muda de etapa ou responsável.
- Um período legado com autor vazio fica acessível ao especialista enquanto a atividade estiver atribuída a ele. A consulta mantém a autoria original vazia e exibe **Autoria não registrada**.
- Etapas ausentes nos registros antigos são apresentadas como **Etapa não registrada** nas grids.
- A consulta de dados de uma atividade pelo histórico depende da existência de algum período acessível ao usuário nessa atividade.

### 8.2. Filtros

| Consulta | Filtros aplicados |
| --- | --- |
| Atividades | Trecho do nome, projeto, status e dia de criação da atividade. |
| Histórico | Projeto, status atual da atividade e dia de criação da atividade. |
| Usuários | Trecho do nome e do logon, com acesso administrativo do Tech Lead. |
| Modelos de relatório | Trecho da descrição e tipo de modelo. |

Os filtros de dia usam o intervalo do início da data informada até o início do dia seguinte. No histórico, a data filtrada pertence à criação da atividade. Os períodos aparecem do início mais recente para o mais antigo, com desempate pelo maior ID.

O autor e a etapa da execução ficam associados ao período. Nome, descrição, projeto, status e responsável da atividade são consultados a partir dos dados atuais do cadastro. Os nomes dos usuários também são obtidos dos cadastros atuais.

## 9. Usuários e autenticação

### 9.1. Cadastro e manutenção

- Somente o Tech Lead pode pesquisar o cadastro administrativo, incluir, editar ou excluir usuários.
- Nome e logon são obrigatórios e aceitam até **30 caracteres** cada. Espaços nas extremidades são removidos ao gravar.
- O logon deve ser único conforme a comparação aplicada pelo banco configurado.
- O tipo selecionado precisa existir e corresponder a um dos quatro perfis válidos.
- A senha é obrigatória na inclusão, aceita até **72 bytes em UTF-8** e tem seus espaços preservados.
- As senhas cadastradas ou alteradas recebem hash BCrypt com fator de trabalho **12**.
- Na edição, senha vazia ou composta apenas por espaços mantém a senha atual.
- A ficha de edição recebe os dados do usuário com o campo de senha vazio.
- A exclusão é recusada quando o usuário está vinculado como responsável atual, último desenvolvedor de alguma atividade ou autor de alguma execução.

### 9.2. Login

O acesso exige logon e senha preenchidos, um único usuário correspondente ao logon, hash BCrypt válido e perfil reconhecido. O logon é pesquisado após remover espaços nas extremidades. A senha é verificada com o conteúdo informado, respeitando o limite de 72 bytes.

O login recusa resultados ambíguos quando há mais de um usuário com o mesmo logon. Depois da verificação das credenciais e do perfil, a atualização de estrutura precisa terminar com sucesso para abrir a tela principal. A sessão registra ID, nome e perfil do usuário, usados nas permissões das operações.

O primeiro usuário Tech Lead precisa estar preparado no banco com hash BCrypt e um tipo válido para permitir a administração dos demais usuários pela aplicação.

## 10. Modelos de relatório

- Historiador e Tech Lead podem consultar, incluir, editar e excluir modelos.
- A descrição é obrigatória e aceita até **50 caracteres**, com remoção de espaços nas extremidades ao gravar.
- O tipo de modelo é obrigatório e precisa existir no banco.
- O texto é armazenado como documento Open XML e aceita até **10 MiB**. A validação de conteúdo válido e preenchido é exigida para imprimir.
- Cada modelo possui um indicador de ativo. A impressão consulta modelos ativos do tipo de histórico.
- Se o texto permanecer sem edição, o formulário preserva os bytes originais do documento.
- Edição e exclusão exigem uma revisão compatível com o modelo atual. Uma ficha desatualizada precisa ser recarregada.

O tipo de histórico é reconhecido pela descrição, após normalizar acentos, espaços nas extremidades e maiúsculas/minúsculas. São aceitas as descrições **Histórico Execução**, **Histórico de Execução**, **Histórico de Execuções** e **Histórico Execuções**.

## 11. Impressão e campos de objeto

### 11.1. Condições para imprimir

1. O usuário autenticado deve ser Historiador ou Tech Lead.
2. A pesquisa deve retornar entre **1 e 100 execuções** com IDs válidos e disponíveis.
3. Deve existir modelo ativo do tipo de histórico, com documento Open XML válido e conteúdo visível ou imagem.
4. Havendo vários modelos ativos compatíveis, o usuário deve escolher um.
5. O tamanho total das descrições das atividades envolvidas deve ser de até **40 MiB**, contabilizando cada atividade uma vez.
6. Todos os campos de mesclagem usados no modelo e nos documentos processados precisam estar disponíveis no conjunto de campos da impressão.

O botão usa as linhas disponíveis na grid do histórico. Os IDs são deduplicados e a ordem recebida é preservada na geração. Se algum período deixar de estar disponível, o sistema pede a atualização da pesquisa.

O relatório gera uma seção para cada execução. A prévia abre em modo de leitura, com acesso ao diálogo de impressão.

### 11.2. Dados disponíveis

O editor insere campos de mesclagem na posição do cursor. Durante a geração, esses campos são preenchidos com os valores correspondentes.

| Grupo | Campos disponíveis |
| --- | --- |
| `Atividade` | `Id`, `Nome`, `Descricao`, `Status`, `DataCriacao`, `DataFinalizacao`, `ProjetoId`, `Responsavel`, `Etapa` |
| `Execucao` | `Id`, `DataInicio`, `DataFim`, `AtividadeId`, `UsuarioId`, `Usuario`, `Etapa` |
| `Projeto` | `Id`, `Nome` |
| `ModeloRelatorio` | `Id`, `Descricao`, `TipoModeloId`, `Texto`, `Ativo` |
| `TipoModelo` | `Id`, `Descricao` |
| `Usuario` | `Id`, `Nome`, `Logon`, `TipoUsuarioId` |
| `TipoUsuario` | `Id`, `Tipo` |
| `Comum` | `Data`, `Hora`, `DataHora`, `DataPorExtenso`, `DiaDaSemana` |

O código completo combina grupo e campo, como `Atividade.Nome`, `Execucao.Usuario` ou `Comum.DataHora`.

`Usuario` e `TipoUsuario` representam o emissor autenticado do relatório. `Execucao.Usuario` identifica o autor do período. `Atividade.Responsavel` representa o responsável atual da atividade.

Os campos `Atividade.Descricao` e `ModeloRelatorio.Texto` recebem texto extraído dos documentos após o preenchimento dos campos internos. Datas e horas usam formatação brasileira. Valores opcionais ausentes ficam vazios, e `ModeloRelatorio.Ativo` é apresentado como **Sim** ou **Não**.

## 12. Limites e validação de documentos

| Informação | Limite aplicado |
| --- | --- |
| Nome da atividade | 50 caracteres |
| Nome do projeto na inclusão pelo controller | 50 caracteres |
| Descrição identificadora do modelo | 50 caracteres |
| Nome e logon do usuário | 30 caracteres cada |
| Senha | 72 bytes em UTF-8 |
| Documento de descrição da atividade | 10 MiB |
| Documento do modelo | 10 MiB |
| Execuções por impressão | De 1 a 100 IDs distintos e positivos |
| Soma das descrições das atividades na impressão | 40 MiB |

Para avançar uma atividade ou validar o modelo de impressão, o verificador de conteúdo exige as entradas de estrutura do Open XML e o corpo do documento. Ele aceita texto visível ou elementos de imagem e aplica ainda os limites de **1.000 entradas no pacote**, **40 MiB descompactados** e **8 MiB por entrada XML**. A leitura XML bloqueia DTD e resolução de recursos externos.

## 13. Consistência, concorrência e datas

- Inclusão e alterações do fluxo de atividades usam transação com isolamento `Serializable`. A mudança de responsável, status, etapa e períodos de execução é confirmada em conjunto.
- Antes de alterar uma atividade, o repository compara o status, a etapa e o responsável recebidos com os dados atuais. Havendo divergência, exige atualizar a consulta.
- As fichas de atividade carregam uma revisão SHA-256 de nome, projeto, status, etapa, responsável, último desenvolvedor, retorno exclusivo e descrição. Quando enviada, essa revisão também é conferida antes de gravar.
- As ações diretas do quadro enviam a versão de status, etapa e responsável. As fichas enviam também a revisão completa.
- Modelos exigem revisão SHA-256 válida para edição ou exclusão, considerando identificação, descrição, tipo, ativação e documento.
- O SQL Server utiliza bloqueio de atualização ao carregar atividades e modelos para alteração. Conflitos detectados resultam em recusa da operação e orientação para recarregar os dados.
- Novas datas de criação, início, encerramento de períodos e finalização de atividades seguem o fuso `America/Sao_Paulo`, gravadas sem offset.
- Os campos comuns de data e hora da impressão usam o relógio local do computador no momento da geração, com cultura `pt-BR`.

## 14. Bases existentes e atualização de estrutura

O desktop suporta SQL Server e PostgreSQL. Depois de validar credenciais e perfil, executa o script incorporado do provedor para preparar a estrutura do fluxo. A preparação bem-sucedida é registrada em memória para aquela configuração durante a execução do aplicativo.

Os scripts são transacionais e idempotentes. Acrescentam, quando necessário, etapa e responsável da atividade, último desenvolvedor, retorno exclusivo, autoria e etapa das execuções, além de relacionamentos e índices associados. A conta de conexão precisa de permissão para executar a atualização.

Ao criar a coluna de etapa numa base antiga, o script inicializa as atividades na etapa Historiador, atribui a etapa Finalizada às atividades com status Finalizado e converte o status Análise para Pendente.

Responsáveis, último desenvolvedor e autores dos períodos antigos permanecem sem preenchimento automático quando as respectivas colunas são acrescentadas. O Tech Lead pode vincular responsáveis às atividades abertas sem atribuição. As consultas continuam distinguindo autoria e etapa ausentes nos períodos legados.

## 15. Exemplos de aplicação das regras

| Situação | Resultado esperado |
| --- | --- |
| Historiador cria uma atividade e tenta avançar com descrição vazia | A atividade pode ser cadastrada. O avanço é recusado até preencher os requisitos. |
| Desenvolvedor A é indicado no encaminhamento e Desenvolvedor B executa a pendência normal | B assume a atividade e o novo período registra B como autor. |
| Desenvolvedor devolve uma atividade normal de Executando para Pendente | O período é encerrado e a pendência volta a ficar disponível para os desenvolvedores. |
| QA devolve uma atividade cujo último período de Desenvolvimento pertence a A | A atividade retorna pendente para A, com retorno exclusivo. |
| Desenvolvedor B tenta assumir uma correção reservada a A | A correção fica fora do escopo de B e a assunção é bloqueada. |
| Desenvolvedor A pausa ou volta para Pendente durante uma correção reservada | A reserva para A permanece até o próximo avanço. |
| Usuário tenta excluir uma atividade que já teve execução | A exclusão é recusada. O encerramento pode ser feito por cancelamento, conforme a permissão. |
| Tech Lead edita uma atividade finalizada | Nome, projeto e descrição podem ser atualizados, respeitando validações e revisão. |
| Atividade sai de Desenvolvimento e vai para QA | O desenvolvedor continua consultando os períodos de sua autoria em Minhas execuções. |
| Pesquisa do histórico retorna 101 execuções e o usuário solicita impressão | A impressão é recusada até reduzir o conjunto para até 100 execuções. |
| Modelo foi alterado depois de outra pessoa abrir sua ficha | A tentativa de salvar ou excluir com a revisão antiga é recusada. |

## 16. Referências no código

- [Entidades e estados](../JustDoTheWork.Entity/), com destaque para [FluxoAtividade](../JustDoTheWork.Entity/FluxoAtividade.cs), [StatusAtividade](../JustDoTheWork.Entity/StatusAtividade.cs) e [EtapaAtividade](../JustDoTheWork.Entity/EtapaAtividade.cs).
- [AtividadeController](../JustDoTheWork.Controller/AtividadeController.cs), [AtividadeRepository](../JustDoTheWork.Infrastructure/Repository/AtividadeRepository.cs) e [ConsultaAtividade](../JustDoTheWork.Infrastructure/ConsultaAtividade.cs), para validações, permissões e transições.
- [ConsultaExecucao](../JustDoTheWork.Infrastructure/ConsultaExecucao.cs) e [ExecucaoRepository](../JustDoTheWork.Infrastructure/Repository/ExecucaoRepository.cs), para visibilidade e dados do histórico.
- [UsuarioController](../JustDoTheWork.Controller/UsuarioController.cs), [UsuarioRepository](../JustDoTheWork.Infrastructure/Repository/UsuarioRepository.cs) e [FormLogin](../JustDoTheWork.Sistema/Forms/FormLogin.cs), para administração e autenticação.
- [ProjetoController](../JustDoTheWork.Controller/ProjetoController.cs) e [ProjetoRepository](../JustDoTheWork.Infrastructure/Repository/ProjetoRepository.cs), para projetos e vínculos.
- [ModeloRelatorioController](../JustDoTheWork.Controller/ModeloRelatorioController.cs), [ModeloRelatorioRepository](../JustDoTheWork.Infrastructure/Repository/ModeloRelatorioRepository.cs) e [DocumentoAtividade](../JustDoTheWork.Controller/DocumentoAtividade.cs), para modelos e validação de documentos.
- [ImpressaoHistoricoService](../JustDoTheWork.Sistema/Services/ImpressaoHistoricoService.cs), [HistoricoUserControl](../JustDoTheWork.Sistema/ControlPanel/HistoricoUserControl.cs) e [FormEditaTexto](../JustDoTheWork.Sistema/Forms/FormEditaTexto.cs), para geração e preenchimento dos relatórios.
- [FormPrincipal](../JustDoTheWork.Sistema/Forms/FormPrincipal.cs), [FormVisualizaAtividade](../JustDoTheWork.Sistema/Forms/FormVisualizaAtividade.cs) e [VisualizaExecucaoUserControl](../JustDoTheWork.Sistema/ControlPanel/VisualizaExecucaoUserControl.cs), para menus e ações da interface.
- [RevisaoAtividade](../JustDoTheWork.Infrastructure/RevisaoAtividade.cs), [RevisaoModelo](../JustDoTheWork.Infrastructure/RevisaoModelo.cs) e [RelogioAplicacao](../JustDoTheWork.Infrastructure/RelogioAplicacao.cs), para concorrência e datas.
- [CompositionRoot](../JustDoTheWork.Controller/CompositionRoot.cs), [scripts de atualização](../JustDoTheWork.Infrastructure/Scripts/) e [script de criação do banco](../justdothework_sql.sql), para sessão e compatibilidade com bases existentes.
