# Iteration 11 — Presentation.TwoD: Visualização Gráfica 2D (MonoGame)

> Status: 📋 Planejada | Período: 2 semanas | Dependências: Sprint 10 (`AppCore`/`Presentation.Text` — ADR-010; `IMatchCommand`/`SubstituicaoCommand`/`AjusteTaticoCommand` como contrato estrutural pronto, Tarefas 10.13/10.14), Sprint 6 (`IEventBus`, `EventoDePartida`, ADR-007), ADR-002 (MonoGame), ADR-009 (`MatchId`)
> Stack: C#/.NET 8, xUnit, MonoGame (novo), IEventBus (ADR-007), IRandomEngine (ADR-006)

## Desenvolvedores

| Dev | Perfil | Foco |
|-----|--------|------|
| Dev 1 | Full-stack .NET | Toda a Sprint 11 |

> Mantida a composição de time único das Sprints 4-10 (Dev 1, full-stack .NET). Confirmado pelo coordenador (2026-08-20).

## Objetivo

Fechar o Épico 7 (Apresentação) entregando `Presentation.TwoD` — campo 2D top-down com jogadores, bola, placar e eventos visuais em tempo real via MonoGame (ADR-002) — sobre a mesma Match Engine headless já fechada e estável desde a Sprint 6, **sem** introduzir nenhuma dependência de motor gráfico dentro do módulo `MatchEngine`.

Esta sprint herda como prioridade obrigatória de entrada, formalmente registrada no fechamento da Sprint 10 (`iteration_10.md`, seção "Débitos Técnicos"; `_context.md`; lição L20 em `governance/lessons.md`):

1. **Prioridade #1 — Mecanismo tick-a-tick real na Match Engine.** Hoje `IMatchEngine.ExecutarPartida`/`MatchController.Executar` é inteiramente síncrono e atômico: roda do apito inicial ao apito final antes de qualquer exibição, sem nenhum ponto de pausa, callback por tick ou fila de comando externo. É necessário introduzir um modo de execução pausável/observável tick a tick, **sem quebrar o modo headless/batch** já usado pelas Sprints 8/9/10 para simular rodadas e temporadas inteiras rapidamente (NFR-01/02).
2. **Prioridade #2 — Wiring real de `IMatchCommand`.** `SubstituicaoCommand`/`AjusteTaticoCommand` (Tarefas 10.13/10.14, Sprint 10) existem como contrato estrutural validado e testado, mas hoje são apenas capturados e descartados ("será aplicado quando o modo assistido em tempo real estiver disponível"). Esta sprint conecta esses comandos de fato ao mecanismo tick-a-tick, produzindo efeito real na partida em execução.
3. **Prioridade #3 — `Presentation.TwoD` mínimo, mas funcional, via MonoGame.** Campo top-down, jogadores, bola, placar e eventos visuais básicos, consumindo os ticks em tempo real através do mecanismo acima — nunca do `MatchState` interno (RN-06). Posições derivadas exclusivamente de `EventoDePartida`/do estado observável exposto pelo mecanismo pausável.
4. **Prioridade #4 — Smoke test formal do processo real (L20), critério de aceite obrigatório.** MonoGame é tipicamente outro executável/janela gráfica — esta sprint introduz/estende explicitamente um ponto de entrada `OutputType=Exe`, então precisa de smoke test do processo real desde o planejamento, não descoberto tarde como na Sprint 10 (bug crítico do ciclo `App`↔`Presentation.Text`, corrigido via ADR-010).

## Decisão de Escopo do Sprint Planner — Opção A (yield por tick), confirmada pelo coordenador em 2026-08-20

Antes deste documento, o Sprint Planner avaliou dois caminhos técnicos para o mecanismo tick-a-tick e pausou o planejamento para alinhamento explícito com o coordenador (risco técnico real: extensão de um módulo fechado desde a Sprint 6 + integração com biblioteca gráfica nova):

- **Opção A — "yield por tick"**: reescrever `MatchController.Executar` como um enumerador (`IEnumerable<TickResultado>` via `yield return`), preservando 100% da lógica interna já existente (Perception → Decisão → Movimento/Bola → Regras → publicação de evento) — apenas o `while` externo passa a suspender/retomar entre ticks. Um wrapper síncrono simples (consumir o enumerador até o fim em um `foreach`) reproduz exatamente o comportamento atômico atual para o modo headless/batch, sem risco de regressão de performance/determinismo.
- **Opção B — "thread real com sinalização"**: rodar a partida em uma `Task`/thread própria com semáforo/gate controlado externamente, permitindo pausa em tempo de parede (não apenas "sob demanda, tick a tick"). Mais próxima do que um game loop de MonoGame tradicionalmente espera (thread separada observando estado mutável a 60fps), mas com esforço estimado maior (8-13 pontos só no mecanismo) e risco real de não caber, com folga, ao lado da integração MonoGame completa + wiring de `IMatchCommand` + smoke test formal numa sprint de 2 semanas com 1 dev.

**Decisão confirmada pelo coordenador (2026-08-20): Opção A**, mantendo toda a sprint em uma única iteração (sem dividir em 11a/11b). Consequência direta para o desenho de `Presentation.TwoD`: o game loop do MonoGame (`Update`/`Draw`) **puxa** o próximo tick (ou grupo de ticks, conforme velocidade 1x/2x/4x/8x) do enumerador pausável a cada frame relevante — não há thread de simulação separada da thread de render observando estado mutável concorrente. Isso também simplifica RN-06/RN-29/30 (determinismo): não há concorrência real entre "gerar tick" e "desenhar tick", apenas avanço controlado do enumerador pela UI.

**Priorização confirmada pelo coordenador dentro da sprint (2026-08-20):**
1. Mecanismo tick-a-tick (yield por tick) — Grupo 1.
2. Wiring real de `IMatchCommand` — Grupo 2.
3. `Presentation.TwoD` mínimo mas funcional (campo, jogadores, bola, placar) via MonoGame — Grupo 3.
4. Smoke test formal do processo real (L20) — Grupo 4.

Polish visual (câmera, animações suaves entre ticks, HUD rico, efeitos de eventos como cartão/gol animado) é **deliberadamente fora do escopo desta sprint** caso o orçamento de 2 semanas se esgote nos itens 1-4 acima — registrado como débito explícito de uma sprint futura de polish/UX (mesmo padrão de transparência já usado para as decisões de escopo das Sprints 8/9/10), nunca descoberto tardiamente.

## Requisitos Cobertos

- **RFs:** RF-16 (assistir em modo 2D, velocidades), RF-17 (substituições/ajustes táticos agora com efeito real — fecha o débito herdado da Sprint 10)
- **RNs:** RN-06 (só a Match Engine muta o `MatchState`; `Presentation.TwoD` nunca acessa `MatchState`/tipo `internal`), RN-07/08 (engine única, mesmo código para modo assistido/não-assistido — o mecanismo tick-a-tick é uma extensão do MESMO `MatchController`, não um segundo motor), RN-09 (dados exibidos derivam de `EventoDePartida`, nunca de acesso direto a estado interno), RN-26 (input do usuário só via `IMatchCommand` validado), RN-29/30 (determinismo preservado apesar da suspensão/retomada)
- **NFRs:** NFR-01/02 (modo headless/batch preservado sem regressão de performance), NFR-03 (velocidades 1x/2x/4x/8x também no modo 2D), NFR-06/07 (modularidade — `Presentation.TwoD` plugável, seguindo ADR-010: referencia `AppCore`, nunca `App`)

## Decisão de Priorização do Sprint Planner — Ordem Mecanismo → IMatchCommand → MonoGame Mínimo → Smoke Test → Fechamento

1. **Mecanismo Tick-a-Tick na Match Engine** (Tarefas 11.1-11.3): converter `MatchController.Executar` num enumerador pausável, expor API pública correspondente em `IMatchEngine`, preservando o modo headless/batch via wrapper. Vem primeiro porque todo o resto da sprint depende dele existir.
2. **Wiring Real de `IMatchCommand`** (Tarefas 11.4-11.6): aplicar `SubstituicaoCommand`/`AjusteTaticoCommand` de fato ao estado da partida em execução, através do ponto de injeção entre ticks aberto pelo Grupo 1; religar `ComandoDePartidaConsole` (Sprint 10) ao efeito real, fechando o débito também no modo texto.
3. **`Presentation.TwoD` — MonoGame Mínimo** (Tarefas 11.7-11.11): setup do projeto (ADR-002/ADR-010), game loop consumindo o enumerador do Grupo 1, renderização de campo/jogadores/bola/placar, velocidades de reprodução, ponto de entrada real a partir de `App`.
4. **Smoke Test Formal (L20) + Fechamento** (Tarefas 11.12-11.14): smoke test do processo real do executável MonoGame como critério de aceite formal (não opcional), suíte de equivalência headless-vs-pausável, regressão completa, Bug Finder independente, registro de débitos remanescentes.

Este sequenciamento é o caminho crítico da sprint (ver seção "Caminho Crítico").

## Backlog

### [MECANISMO TICK-A-TICK NA MATCH ENGINE]

#### Tarefa 11.1 — `MatchController`: Converter o Tick Loop em Enumerador Pausável (Yield por Tick)

- **User Story:** Como **desenvolvedor**, quero que o loop de simulação de uma partida seja capaz de suspender e retomar entre ticks, para que consumidores externos (visualização 2D, futura interatividade) possam observar/intervir tick a tick sem que a Match Engine deixe de suportar rodar a partida inteira de uma vez (modo headless/batch).
- **Rastreabilidade:** RN-06, RN-07, RN-08, RN-29, RN-30, NFR-01, NFR-02
- **Estimativa:** **GG** (8 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma (extensão do módulo `MatchEngine`, fechado desde a Sprint 6)
- **Critérios de Aceite:**
  - [ ] `MatchController.Executar` é decomposto num método privado `ExecutarPassoAPasso(...)` que retorna `IEnumerable<TickResultado>` (novo tipo interno — ao menos placar corrente, relógio corrente, eventos publicados neste tick, flag de partida encerrada), usando `yield return` **exatamente uma vez por iteração do `while` já existente** — nenhuma lógica de Perception/Decisão/Movimento/Bola/Regras/publicação de evento é reescrita ou duplicada, apenas o ponto de suspensão é inserido no loop já existente.
  - [ ] O comportamento público atual (`MatchController.Executar` retornando `MatchResult` de uma vez) é preservado **exatamente** através de um wrapper que consome o enumerador até o fim (`foreach` interno) e monta o `MatchResult` da mesma forma que hoje — nenhuma mudança observável no modo headless/batch (Sprints 8/9/10 continuam funcionando sem alteração).
  - [ ] Determinismo (RN-29/30) preservado: suspender/retomar o enumerador não introduz nenhuma fonte de aleatoriedade nova nem reordena o consumo de `IRandomEngine`/`matchEngine.Derive(...)` em relação à versão atual (o mesmo `IRandomEngine` já é passado por referência ao longo de todo o método, sem mudança de identidade entre ticks).
  - [ ] Prorrogação/pênaltis (fluxo já existente de `MatchController.Executar`) continuam funcionando através do enumerador, sem tratamento especial — os mesmos blocos de código (`IniciarProrrogacao`, `KnockoutRulesHandler.ExecutarDisputaPenaltis`) permanecem inalterados, apenas alcançados através do novo fluxo de iteração.
  - [ ] Testes: equivalência estrutural — dado o mesmo `MatchSetupRequest`/seed, `MatchResult` produzido pelo wrapper (consumindo o enumerador até o fim) é byte-a-byte/estruturalmente idêntico ao `MatchResult` produzido pela versão anterior do método monolítico (mesmo padrão de comparação campo a campo já usado em `DeterminismoTests`/`DeterminismoReplayTests`, Sprints 4/6, L9); suíte de regressão completa da Match Engine (Sprints 4-9) continua 100% verde sem alteração de asserções; benchmark de rodada (NFR-01, ≤5s para 10 partidas) e de temporada completa (NFR-02, ≤3min) reexecutados e confirmados sem regressão de performance mensurável.
- **Arquivos envolvidos:** `MatchEngine/MatchController.cs` (refatorado), `MatchEngine/TickResultado.cs` (novo, `internal`), `Tests/MatchEngine/MatchControllerPassoAPassoTests.cs` (novo)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.2 — `IMatchEngine`: Expor Modo Pausável na API Pública (Preservando `ExecutarPartida` Atômico)

- **User Story:** Como **desenvolvedor de `Presentation.TwoD`/`AppCore`**, quero uma API pública que me permita avançar uma partida um tick por vez (ou por lote, para velocidades 2x/4x/8x) sem conhecer nenhum tipo `internal` de `MatchEngine`, para poder construir um consumidor visual em tempo real sem violar RN-06.
- **Rastreabilidade:** RN-06, RN-07, RN-08, RF-16
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.1 (`ExecutarPassoAPasso` interno pronto)
- **Critérios de Aceite:**
  - [ ] `IMatchEngine` ganha um novo método público `IniciarPartidaPausavel(MatchSetupRequest, Formacao, Formacao, IRandomEngine, IEventBus, KnockoutRules?, bool modoDebug)` retornando um novo tipo público `IPartidaEmExecucao` (interface — nunca o `MatchController`/`MatchState` internos) com, no mínimo: `bool AvancarTick()` (avança exatamente um tick, retorna `false` quando a partida já encerrou), `bool PartidaEncerrada { get; }`, `MatchResult? ResultadoFinal { get; }` (não-nulo apenas após o encerramento), `PlacarAtual { get; }`/`RelogioAtual { get; }` (tipos públicos já existentes, reaproveitados — nenhum tipo novo de exposição de estado duplicando o que já existe).
  - [ ] `IMatchEngine.ExecutarPartida` (assinatura já existente, usada por todo o código de produção das Sprints 4-10) permanece **inalterada** — internamente passa a delegar para `IniciarPartidaPausavel` + laço `while (AvancarTick())`, mas nenhum chamador existente precisa mudar uma linha (`CompetitionSystem`, `RodadaOrquestrador`, etc.).
  - [ ] `IPartidaEmExecucao` é o único ponto de acesso tick-a-tick exposto fora de `MatchEngine` — nenhum tipo `internal` (`MatchController`, `MatchState`, `TickResultado`) vaza pela API pública.
  - [ ] Testes: `IniciarPartidaPausavel` + `AvancarTick()` em loop até `PartidaEncerrada` produz o mesmo `ResultadoFinal` que `ExecutarPartida` para o mesmo seed/config (equivalência estrutural, reaproveitando o padrão da Tarefa 11.1); chamar `AvancarTick()` após `PartidaEncerrada == true` retorna `false` de forma idempotente, sem exceção; teste de encapsulamento confirma que `IPartidaEmExecucao`/`IMatchEngine` não expõem nenhum tipo `internal` de `MatchEngine` (mesmo padrão de `EncapsulamentoTests`, Sprint 4).
- **Arquivos envolvidos:** `MatchEngine/IMatchEngine.cs` (estendido), `MatchEngine/IPartidaEmExecucao.cs` (novo, público), `MatchEngine/MatchEngineService.cs` (implementação estendida), `Tests/MatchEngine/PartidaEmExecucaoTests.cs` (novo)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.3 — Ponto de Injeção de `IMatchCommand` Entre Ticks

- **User Story:** Como **desenvolvedor**, quero um ponto formal na `IPartidaEmExecucao` onde um `IMatchCommand` validado possa ser enfileirado e aplicado entre um tick e o próximo, para que substituições e ajustes táticos tenham efeito real na partida em execução sem que nenhum consumidor externo mute o `MatchState` diretamente (RN-06).
- **Rastreabilidade:** RN-06, RN-26, RF-17
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.2 (`IPartidaEmExecucao`)
- **Critérios de Aceite:**
  - [ ] `IPartidaEmExecucao` ganha `void EnfileirarComando(IMatchCommand comando)` — o comando é armazenado numa fila interna e aplicado no início do próximo `AvancarTick()` (nunca no meio de um tick já em progresso), preservando RN-06 (só o código interno de `MatchEngine`, ao processar a fila, muta `MatchState`).
  - [ ] `MatchController`/`ExecutarPassoAPasso` (Tarefa 11.1) ganha um ponto de aplicação de comandos pendentes logo no início de cada iteração do loop, antes da Percepção — a aplicação em si (o que `SubstituicaoCommand`/`AjusteTaticoCommand` fazem ao `MatchState`) é escopo da Tarefa 11.4/11.5; esta tarefa cobre apenas o mecanismo genérico de fila + ponto de aplicação, reaproveitável por qualquer tipo futuro de `IMatchCommand`.
  - [ ] Comando enfileirado mas cujo tipo concreto ainda não tem handler registrado (extensibilidade futura) é ignorado silenciosamente com log/evento de aviso — nunca lança exceção não tratada que interromperia a partida.
  - [ ] Testes: comando enfileirado antes de `AvancarTick()` é de fato processado no tick seguinte (verificado via um `IMatchCommand` de teste/fake); comandos enfileirados durante um tick em progresso (não aplicável no fluxo síncrono desta sprint, mas o contrato deve deixar isso explícito) não quebram a ordem determinística de aplicação — mesma ordem de enfileiramento é a mesma ordem de aplicação (FIFO); fila vazia não introduz nenhum efeito colateral no tick.
- **Arquivos envolvidos:** `MatchEngine/IPartidaEmExecucao.cs` (estendido), `MatchEngine/MatchController.cs` (ponto de aplicação), `Tests/MatchEngine/InjecaoDeComandoTests.cs` (novo)
- **Status:** ⬜ Pendente

---

### [WIRING REAL DE IMATCHCOMMAND]

#### Tarefa 11.4 — Aplicação Real de `SubstituicaoCommand` ao `MatchState` em Execução

- **User Story:** Como **treinador**, quero que uma substituição que eu solicite durante uma partida assistida realmente tire um jogador de campo e coloque o reserva escolhido, para controlar a partida de verdade, não apenas registrar uma intenção.
- **Rastreabilidade:** RF-17, RN-06
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.3 (ponto de injeção genérico), Sprint 10 (`SubstituicaoCommand` já validado estruturalmente)
- **Critérios de Aceite:**
  - [ ] Handler interno de `MatchEngine` (novo, ex. `SubstituicaoCommandHandler`, `internal`) consome um `SubstituicaoCommand` da fila e aplica o efeito real ao `MatchState`: jogador que sai marcado `EmCampo = false`, jogador que entra assume a posição/atributos correspondentes e passa a `EmCampo = true` — reaproveitando os mesmos tipos de `PlayerState`/atributos já existentes desde a Sprint 4/5, nenhuma estrutura de estado nova.
  - [ ] Publica um `EventoDePartida` de substituição (novo `TipoEvento.Substituicao` se ainda não existir, ou reaproveitando um tipo já existente equivalente — verificar `TipoEvento` antes de adicionar) com `MatchId`/`ClubeId`/autor(es) preenchidos, seguindo o mesmo padrão de publicação já usado por todos os outros eventos do tick (ADR-009, `MatchId` sempre presente).
  - [ ] Comando com jogador que sai já fora de campo (ex.: expulso, ou já substituído antes) é rejeitado no momento da aplicação com um evento/log de erro — nunca lança exceção não tratada que interrompe a partida (mesmo padrão defensivo já usado no Rules Engine para entradas inválidas).
  - [ ] Testes: substituição enfileirada antes de um `AvancarTick()` reflete corretamente no próximo tick (jogador que sai não decide mais ações, jogador que entra passa a decidir); evento de substituição publicado com `MatchId` correto; substituição de jogador já fora de campo é rejeitada sem interromper a partida; suíte de determinismo confirma que aplicar a mesma sequência de comandos com o mesmo seed produz sempre o mesmo resultado.
- **Arquivos envolvidos:** `MatchEngine/SubstituicaoCommandHandler.cs` (novo, `internal`), `MatchEngine/MatchController.cs` (registra o handler), `Core/TipoEvento.cs` (estendido, se necessário), `Tests/MatchEngine/SubstituicaoCommandHandlerTests.cs` (novo)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.5 — Aplicação Real de `AjusteTaticoCommand` ao `TeamIdentity` em Execução

- **User Story:** Como **treinador**, quero que um ajuste tático que eu solicite durante uma partida assistida realmente altere o comportamento do meu time (pressão, linha defensiva, etc.) a partir daquele momento, para reagir taticamente ao que estou vendo em tempo real.
- **Rastreabilidade:** RF-17, RN-06
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.3 (ponto de injeção genérico), Sprint 10 (`AjusteTaticoCommand` já validado estruturalmente), Sprint 5 (`UtilityAIDecisionSystem` consome `TeamIdentity` por construção — ver nota técnica na Linha do Tempo esperada)
- **Critérios de Aceite:**
  - [ ] Handler interno (novo, ex. `AjusteTaticoCommandHandler`, `internal`) consome um `AjusteTaticoCommand` da fila e atualiza o `TeamIdentity` efetivamente usado pela Utility AI do clube correspondente a partir do próximo tick — como `UtilityAIDecisionSystem` (Sprint 5) recebe `TeamIdentity` por construção (imutável por instância), a aplicação exige reconstruir/atualizar a instância de `TeamIdentity` referenciada por essas 11 instâncias de forma que o próximo tick já use o novo valor (avaliar na implementação: `TeamIdentity` mutável dentro de `MatchState`, referenciado por `UtilityAIDecisionSystem` em vez de copiado por valor na construção — mudança estrutural pontual, documentar a decisão tomada).
  - [ ] Ajuste válido para um componente numérico (Pressão, Linha Defensiva, Amplitude, Ritmo) ou enumerado (Visão Tática, Construção, Transição) é aplicado exatamente ao componente indicado, sem afetar os demais.
  - [ ] Publica um `EventoDePartida` de ajuste tático (novo `TipoEvento` ou reaproveitando um existente) com `MatchId`/`ClubeId` preenchidos.
  - [ ] Testes: ajuste enfileirado antes de um `AvancarTick()` altera de fato as decisões da Utility AI do clube a partir do tick seguinte (verificável indiretamente via mudança estatística observável em cenário de teste controlado — ex. Pressão elevada aumenta frequência de ação de pressão/desarme — ou via inspeção direta do `TeamIdentity` efetivo exposto por um hook de teste); ajuste no clube mandante nunca afeta o `TeamIdentity` do visitante e vice-versa; suíte de determinismo confirma reprodutibilidade.
- **Arquivos envolvidos:** `MatchEngine/AjusteTaticoCommandHandler.cs` (novo, `internal`), `MatchEngine/MatchState.cs` (campo de `TeamIdentity` passa a mutável/referenciável, se necessário — avaliar impacto), `MatchEngine/MatchController.cs` (registra o handler), `Tests/MatchEngine/AjusteTaticoCommandHandlerTests.cs` (novo)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.6 — Religar `ComandoDePartidaConsole` (Sprint 10) ao Efeito Real

- **User Story:** Como **treinador jogando em modo texto**, quero que a substituição/ajuste tático que eu digito no console realmente aconteça na partida, não apenas seja validado e descartado, para que a Sprint 10 finalmente cumpra RF-17 de ponta a ponta em ambos os modos de apresentação (texto e 2D).
- **Rastreabilidade:** RF-17, RN-06
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 11.4/11.5 (handlers reais), Sprint 10 (`ComandoDePartidaConsole`, `NarrativaDePartidaConsole`)
- **Critérios de Aceite:**
  - [ ] `NarrativaDePartidaConsole` (Sprint 10, hoje reproduz um `MatchResult` já concluído) ganha um modo assistido real que consome `IPartidaEmExecucao`/`AvancarTick()` (Tarefa 11.2) em vez de um `MatchResult` pronto — preservando as velocidades 1x/2x/4x/8x já implementadas na Sprint 10 (Tarefa 10.12) aplicadas agora ao ritmo de avanço de tick, não apenas à exibição de um log estático.
  - [ ] `ComandoDePartidaConsole.OferecerCapturaDeComando` (Sprint 10) passa a enfileirar o comando capturado via `IPartidaEmExecucao.EnfileirarComando` (Tarefa 11.3) em vez de apenas exibir a mensagem "será aplicado quando o modo assistido em tempo real estiver disponível (Sprint 11)" — essa mensagem é removida/substituída por confirmação real de enfileiramento.
  - [ ] O modo espectador puro (partida já concluída, sem interação) continua funcionando exatamente como antes (Sprint 10) — este modo assistido real é uma opção adicional, não uma substituição obrigatória, preservando o comportamento já testado.
  - [ ] Testes: fluxo simulado (input fake) que enfileira uma substituição no meio de uma partida assistida via console produz um log de eventos contendo o evento de substituição correspondente (Tarefa 11.4); teste de regressão confirma que o modo espectador puro (Sprint 10) continua 100% funcional; teste de encapsulamento confirma que `Presentation.Text` continua sem referenciar nenhum tipo `internal` de `MatchEngine` mesmo após esta mudança.
- **Arquivos envolvidos:** `Presentation.Text/NarrativaDePartidaConsole.cs` (estendido), `Presentation.Text/ComandoDePartidaConsole.cs` (religado), `Tests/Presentation.Text/NarrativaDePartidaConsoleAssistidaTests.cs` (novo)
- **Status:** ⬜ Pendente

---

### [PRESENTATION.TWOD — MONOGAME MÍNIMO FUNCIONAL]

#### Tarefa 11.7 — Setup do Projeto `Presentation.TwoD`: MonoGame + Padrão ADR-010

- **User Story:** Como **desenvolvedor**, quero que `Presentation.TwoD` esteja corretamente configurado com a dependência MonoGame e a topologia de referência correta (`AppCore`, nunca `App`), para poder começar a implementar a renderização sem repetir o incidente arquitetural da Sprint 10 (ADR-010, L20).
- **Rastreabilidade:** ADR-002, ADR-010, NFR-06/07
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma (`Presentation.TwoD.csproj` já existe como stub desde a Sprint 1, só referencia `Core`)
- **Critérios de Aceite:**
  - [ ] `Presentation.TwoD.csproj` ganha o pacote NuGet MonoGame (`MonoGame.Framework.DesktopGL`, ou equivalente cross-platform confirmado durante a implementação) e `ProjectReference` para `AppCore.csproj` (nunca `App.csproj` — mesmo padrão já estabelecido por `Presentation.Text` na ADR-010) e para `MatchEngine.csproj` (apenas a API pública — `IMatchEngine`/`IPartidaEmExecucao`, nunca tipo `internal`).
  - [ ] `App.csproj` ganha `ProjectReference` para `Presentation.TwoD.csproj` (mesmo padrão já usado para `Presentation.Text` — o executável real precisa poder montar ambas as apresentações) — confirmado que isso não reintroduz nenhum ciclo (`Presentation.TwoD` não referencia `App`, seguindo a mesma regra da ADR-010).
  - [ ] Um `Game1`/classe de jogo MonoGame mínima (janela abre, campo desenhado como retângulo verde, sem lógica de simulação ainda) compila e roda localmente — apenas para confirmar que o setup de dependências está correto antes de implementar a lógica real (escopo desta tarefa termina aqui; o consumo real do tick-a-tick é a Tarefa 11.8).
  - [ ] Testes: teste de encapsulamento/reflexão confirma que `Presentation.TwoD` não referencia nenhum tipo `internal` de `MatchEngine` (mesmo padrão de `PresentationTextEncapsulamentoTests`, Sprint 10); build da solution completa (`dotnet build FutSimulator.sln`) permanece limpo (0 erros) após as novas referências.
- **Arquivos envolvidos:** `Presentation.TwoD/Presentation.TwoD.csproj` (estendido), `Presentation.TwoD/Game1.cs` (novo), `App/App.csproj` (estendido), `Tests/Presentation.TwoD/PresentationTwoDEncapsulamentoTests.cs` (novo)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.8 — Game Loop Consumindo `IPartidaEmExecucao` Tick a Tick

- **User Story:** Como **jogador**, quero ver os jogadores e a bola se movendo em tempo real na tela enquanto a partida acontece, para acompanhar visualmente uma partida assistida em vez de apenas ler texto.
- **Rastreabilidade:** RF-16, RN-06, RN-09
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.2 (`IPartidaEmExecucao`), Tarefa 11.7 (setup do projeto)
- **Critérios de Aceite:**
  - [ ] `Game1.Update` chama `IPartidaEmExecucao.AvancarTick()` em um ritmo controlado (não necessariamente 1 tick por frame de 60fps — usar um acumulador de tempo/contador de frames, para não rodar a partida rápido demais visualmente) e mantém um snapshot do estado observável mais recente (posições de jogadores/bola, placar, relógio) — obtido **exclusivamente** de tipos públicos já existentes ou expostos pela Tarefa 11.2 (`IPartidaEmExecucao`), nunca de `MatchState`/tipo `internal`.
  - [ ] `Game1.Draw` desenha o campo (retângulo/textura simples top-down), os 22 jogadores (círculos/sprites simples, cor por clube mandante/visitante) e a bola nas posições do snapshot mais recente — sem interpolação/animação suave entre ticks nesta sprint (aceitável "saltar" de posição a cada avanço de tick; suavização é polish, fora do escopo confirmado).
  - [ ] Posições renderizadas são as mesmas coordenadas de campo (0-100 X/Y, mesmo sistema já usado por `EventoDePartida.PosX`/`PosY` desde a Sprint 4) mapeadas para a resolução da janela — nenhum novo sistema de coordenadas inventado.
  - [ ] Testes: teste de integração headless (sem abrir janela real — usando `IPartidaEmExecucao` diretamente, sem `Game1`) confirma que o snapshot de posições avança corretamente tick a tick para uma partida de teste determinística; teste confirma que `Game1`/qualquer tipo de `Presentation.TwoD` não referencia `MatchState`/tipo `internal` (extensão do teste de encapsulamento da Tarefa 11.7).
- **Arquivos envolvidos:** `Presentation.TwoD/Game1.cs` (estendido), `Presentation.TwoD/SnapshotDePartida.cs` (novo — tipo de exposição de estado para renderização), `Tests/Presentation.TwoD/GameLoopSnapshotTests.cs` (novo)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.9 — Placar e Eventos Visuais Básicos

- **User Story:** Como **jogador**, quero ver o placar atualizado e algum indicativo visual quando um gol/cartão acontece, para acompanhar o que está mudando na partida sem precisar ler um log de texto separado.
- **Rastreabilidade:** RF-16, RN-09
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.8 (game loop consumindo snapshot)
- **Critérios de Aceite:**
  - [ ] HUD mínimo (texto MonoGame `SpriteFont`) exibe placar atual (mandante x visitante) e relógio (minuto corrente + 1T/2T, reaproveitando a mesma lógica de derivação já usada por `EventLogFormatter`, Sprint 6/10, nunca reimplementada do zero).
  - [ ] Ao menos um indicativo visual básico para os eventos mais relevantes ocorridos no tick corrente (gol, cartão amarelo/vermelho) — pode ser tão simples quanto um texto temporário sobreposto ("GOL!", "CARTÃO AMARELO") por alguns frames; nenhuma exigência de animação/efeito sofisticado nesta sprint (polish, fora do escopo confirmado).
  - [ ] Eventos exibidos derivam exclusivamente da lista de `EventoDePartida` publicados no snapshot do tick corrente (já exposta pela Tarefa 11.8/11.2), nunca de inferência sobre `MatchState`.
  - [ ] Testes: teste headless confirma que um tick contendo um evento de `TipoEvento.Gol` no snapshot é corretamente identificado pela lógica de exibição (sem precisar renderizar de fato — apenas testar a função que decide "o que mostrar dado este snapshot"); teste de regressão confirma que placar/relógio exibidos correspondem exatamente ao estado do `IPartidaEmExecucao` no mesmo tick.
- **Arquivos envolvidos:** `Presentation.TwoD/HudDePartida.cs` (novo), `Tests/Presentation.TwoD/HudDePartidaTests.cs` (novo)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.10 — Velocidades de Reprodução (1x/2x/4x/8x) no Modo 2D

- **User Story:** Como **jogador**, quero poder acelerar a exibição da partida em modo 2D (2x/4x/8x) ou assisti-la em velocidade normal, para controlar o ritmo da minha sessão de jogo, do mesmo jeito que já posso no modo texto.
- **Rastreabilidade:** RF-16, NFR-03
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.8 (game loop), Sprint 10 (`VelocidadeReproducao` enum já existente)
- **Critérios de Aceite:**
  - [ ] `Presentation.TwoD` reaproveita o mesmo enum `VelocidadeReproducao` (X1/X2/X4/X8) já definido na Sprint 10 (`Presentation.Text/VelocidadeReproducao.cs` — mover para um local compartilhado se ainda não estiver acessível a `Presentation.TwoD`, sem duplicar a definição) para controlar quantos ticks são avançados por unidade de tempo real no `Game1.Update` (Tarefa 11.8).
  - [ ] Alternar velocidade durante a exibição (tecla de atalho simples, ex. `1`/`2`/`4`/`8`) muda o ritmo de avanço de tick imediatamente, sem reiniciar a partida nem perder o snapshot corrente.
  - [ ] Testes: teste headless confirma que, para uma mesma janela de tempo real simulado, o número de ticks avançados em X2/X4/X8 é proporcionalmente maior que em X1 (mesma lógica de multiplicador já testada no modo texto, Tarefa 10.12, aplicada aqui ao avanço de tick em vez de ao atraso de exibição de texto).
- **Arquivos envolvidos:** `Presentation.Text/VelocidadeReproducao.cs` (movido para local compartilhado, ex. `Core`, se necessário — decisão de implementação sem duplicar), `Presentation.TwoD/Game1.cs` (estendido), `Tests/Presentation.TwoD/VelocidadeDeReproducaoTwoDTests.cs` (novo)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.11 — Ponto de Entrada Real: `App` Oferece o Modo 2D

- **User Story:** Como **jogador**, quero poder escolher, ao iniciar o jogo, se quero jogar em modo texto ou em modo gráfico 2D, para usar a apresentação que eu preferir a partir do mesmo executável real.
- **Rastreabilidade:** RF-16, NFR-06/07, ADR-010
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.7 (setup do projeto), Sprint 10 (`Program.cs`/`--novo-jogo`/`--continuar`)
- **Critérios de Aceite:**
  - [ ] `App/Program.cs` ganha uma opção de modo de apresentação (ex. `--modo texto|2d`, padrão `texto` para preservar o comportamento já existente da Sprint 10 sem quebra) que, quando `2d`, monta a sessão via `CompositionRoot` (já existente) e delega para `Presentation.TwoD.Game1`/ponto de entrada equivalente em vez de `Presentation.Text.SelecaoDeClubeConsole`/`SeasonLoopConsole`.
  - [ ] Nenhuma lógica de negócio nova em `Program.cs` — apenas roteamento de modo, mesmo princípio já estabelecido desde a Tarefa 10.2.
  - [ ] Fluxo de seleção de clube/Draft/Team Setup no modo 2D pode reaproveitar as mesmas telas de console da Sprint 10 (`Presentation.Text`) até o início da partida — nesta sprint, o requisito mínimo é que a **partida em si** seja exibida em 2D via MonoGame; refazer todo o fluxo de pré-partida (Draft, Team Setup) em UI gráfica é polish/fora de escopo, desde que documentado explicitamente aqui.
  - [ ] Testes: smoke test cobre especificamente este roteamento (ver Tarefa 11.12, que formaliza o critério L20) — este CA garante apenas que o roteamento de argumento funciona e não quebra o modo texto já existente (regressão).
- **Arquivos envolvidos:** `App/Program.cs` (estendido), `Presentation.TwoD/Game1.cs` (ponto de entrada exposto)
- **Status:** ⬜ Pendente

---

### [SMOKE TEST FORMAL (L20) + FECHAMENTO]

#### Tarefa 11.12 — Smoke Test Formal do Processo Real MonoGame (Critério de Aceite Obrigatório, L20)

- **User Story:** Como **equipe de qualidade**, quero um smoke test que invoque de fato o processo real em modo 2D (não apenas os tipos de `Presentation.TwoD` isolados via `Tests.csproj`), para garantir que o mesmo incidente da Sprint 10 (UI estruturalmente inalcançável a partir do executável real, apesar de testes 100% verdes) não se repita agora que a solution tem dois pontos de apresentação gráfica/interativa.
- **Rastreabilidade:** L20 (`governance/lessons.md`), ADR-010
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 11.11 (roteamento real em `Program.cs`)
- **Critérios de Aceite (formal, não opcional — herdado de L20):**
  - [ ] Existe um smoke test que invoca `Program.Main` de fato com o argumento de modo `2d` (mesmo padrão de `ProgramSmokeTests.cs`, criado na Sprint 10 para o incidente do ciclo `App`↔`Presentation.Text`) e confirma que o processo real alcança e instancia `Presentation.TwoD.Game1` (ou equivalente) sem lançar exceção — MonoGame em ambiente de CI/teste headless normalmente não pode abrir uma janela real; o smoke test deve usar um modo/gráfico "headless" ou "null device" do MonoGame (a confirmar durante a implementação — ex. rodar `Game1` por N frames com um driver de gráficos nulo/software, ou isolar e testar exaustivamente a fronteira `Program.cs → CompositionRoot → Game1` até o ponto exato onde o driver gráfico assumiria — o que for tecnicamente viável sem exigir display real do ambiente de CI).
  - [ ] Teste confirma explicitamente a topologia de referência real (`App` → `AppCore` + `Presentation.Text` + `Presentation.TwoD`; `Presentation.TwoD` → `AppCore`, nunca `App`) via reflexão sobre os assemblies compilados, reaproveitando o mesmo padrão de verificação já estabelecido pela ADR-010 — nunca apenas "o build passou", que já provou ser insuficiente na Sprint 10.
  - [ ] O smoke test do modo texto (`ProgramSmokeTests.cs`, Sprint 10) é reexecutado e confirmado ainda verde após as mudanças de `Program.cs` desta sprint (regressão do roteamento de modo).
  - [ ] Este CA é tratado como bloqueante para o fechamento da sprint (Tarefa 11.14) — nenhuma afirmação de "Sprint 11 concluída" é aceitável sem este smoke test passando, mesmo que toda a suíte de `Tests.csproj` esteja verde (é exatamente essa falsa sensação de segurança que L20 identificou como causa raiz do incidente da Sprint 10).
- **Arquivos envolvidos:** `Tests/App/ProgramSmokeTests.cs` (estendido — novo caso para modo `2d`), `Tests/Presentation.TwoD/` (novo, se necessário para isolar a verificação do driver gráfico)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.13 — Regressão Completa e Suíte de Equivalência Headless-vs-Pausável

- **User Story:** Como **equipe de qualidade**, quero confirmar que a introdução do mecanismo tick-a-tick (Grupo 1) e do wiring de `IMatchCommand` (Grupo 2) não introduziu nenhuma regressão em nenhum dos módulos já fechados (`MatchEngine`, `CompetitionSystem`, `AppCore`, `Presentation.Text`), e que o modo headless/batch permanece byte-a-byte equivalente ao comportamento pré-Sprint 11.
- **Rastreabilidade:** RN-29/30, NFR-01/02
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Todas as tarefas dos Grupos 1 e 2
- **Critérios de Aceite:**
  - [ ] Suíte de determinismo/replay completa (Sprints 4-6, ADR-008) reexecutada e confirmada 100% verde sem alteração de asserções.
  - [ ] Benchmark de rodada (NFR-01, ≤5s/10 partidas) e de temporada completa (NFR-02, ≤3min) reexecutados e confirmados sem regressão de performance mensurável em relação à baseline da Sprint 9/10 (a introdução do enumerador/yield não deve adicionar overhead perceptível ao modo headless).
  - [ ] `dotnet test` completo roda 100% verde (baseline 1319/1319 da Sprint 10 + todos os testes novos desta sprint), sem regressão em nenhuma suíte pré-existente.
  - [ ] Teste de encapsulamento estendido confirma que `Presentation.TwoD` e o novo `IPartidaEmExecucao` não expõem nenhum tipo `internal` de `MatchEngine` (extensão do padrão já usado desde a Sprint 4).
- **Arquivos envolvidos:** Suíte de testes completa (`Tests/`)
- **Status:** ⬜ Pendente

---

#### Tarefa 11.14 — Fechamento: Bug Finder Independente, Regressão Final e Registro de Débitos

- **User Story:** Como **equipe de qualidade**, quero fechar a Sprint 11 (última sprint do roadmap atual) com a mesma disciplina de rastreabilidade das sprints anteriores — rodada independente de Bug Finder (aplicando a lição de processo da Sprint 10), confirmação do smoke test formal (L20), e registro explícito de qualquer polish/débito remanescente — antes de qualquer afirmação de conclusão.
- **Rastreabilidade:** L16, L20, RN-06/07/08/09/29/30
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Todas as tarefas anteriores desta sprint
- **Critérios de Aceite:**
  - [ ] Rodada independente do agente Bug Finder (não o próprio Code Specialist — aplicando a lição de processo registrada no débito da Sprint 10) executada e triada sobre as 13 tarefas anteriores, com foco explícito em: (a) equivalência headless-vs-pausável (Grupo 1), (b) efeito real de `IMatchCommand` sem quebra de RN-06 (Grupo 2), (c) alcançabilidade real do modo 2D a partir do processo (`App`, Grupo 3/4 — mesma classe de bug do incidente da Sprint 10).
  - [ ] Smoke test formal (Tarefa 11.12) confirmado verde antes de qualquer afirmação de "zero débito"/"concluído" nesta seção (L16 — nunca declarar conclusão antes do sign-off).
  - [ ] `dotnet test` completo 100% verde, confirmado **após** a rodada de Bug Finder.
  - [ ] Débitos conscientemente adiados (polish visual — câmera, interpolação suave entre ticks, HUD rico, efeitos de eventos; fluxo de pré-partida gráfico completo em vez de reaproveitar telas de console) são formalmente registrados na seção "Débitos Técnicos" deste documento, nomeando-os como escopo de uma futura sprint de polish/UX — nunca omitidos silenciosamente.
  - [ ] `_context.md` atualizado ao final da sprint (processo padrão de sumarização) com o fechamento do Épico 7 (Apresentação) e do roadmap de 11 sprints.
- **Arquivos envolvidos:** Suíte de testes completa (`Tests/`), este documento (seção "Débitos Técnicos", ao final da execução da sprint), `docs/quality/bug_report_iteration_11_bug_finder_v1.md` (novo)
- **Status:** ⬜ Pendente

---

## Caminho Crítico

```
11.1 (yield por tick) → 11.2 (API pública pausável) → 11.3 (injeção de comando)
                                                              │
                              ┌───────────────────────────────┤
                              ▼                                ▼
                     11.4 (SubstituicaoCommand)        11.7 (setup MonoGame)
                     11.5 (AjusteTaticoCommand)                │
                              │                                ▼
                              ▼                        11.8 (game loop + snapshot)
                     11.6 (religar console)                    │
                              │                    ┌────────────┼────────────┐
                              │                    ▼            ▼            ▼
                              │              11.9 (HUD)   11.10 (velocidade) │
                              │                    │            │            │
                              └────────────────────┴────────────┴────────────▼
                                                                       11.11 (entry point real)
                                                                              │
                                                                              ▼
                                                                    11.12 (smoke test L20)
                                                                              │
                                                                              ▼
                                                                    11.13 → 11.14 (fechamento)
```

O caminho crítico real é **11.1 → 11.2 → 11.3 → 11.7 → 11.8 → 11.11 → 11.12 → 11.13 → 11.14** (37 pontos no caminho crítico), pois toda a visualização depende do mecanismo tick-a-tick existir, e o smoke test formal depende do ponto de entrada real estar completo. 11.4-11.6 (wiring de `IMatchCommand`) e 11.9-11.10 (HUD/velocidade) são paralelizáveis entre si e com partes do caminho principal, mas ambos dependem de 11.3/11.8 respectivamente já estarem prontos.

**Nota sobre orçamento total:** a soma de todos os pontos da sprint é **50 pontos** (11.1=8, 11.2=3, 11.3=3, 11.4=5, 11.5=5, 11.6=3, 11.7=3, 11.8=5, 11.9=3, 11.10=2, 11.11=3, 11.12=5, 11.13=3, 11.14=3) — sensivelmente acima do volume histórico de sprints anteriores (Sprint 10 fechou em ~40-45 pontos equivalentes). Isso é consistente com o alerta de risco já levantado antes da confirmação de escopo: **se o Grupo 1 (mecanismo tick-a-tick) ou o Grupo 3 (MonoGame) consumirem mais tempo do que o estimado, a primeira coisa a cortar é o polish já explicitamente fora de escopo (não há polish "escondido" para cortar) — a segunda linha de corte, se necessário, é reduzir a Tarefa 11.9 (HUD) ao mínimo absoluto (só placar, sem indicativo de evento) antes de qualquer corte nos Grupos 1/2/4**, que são os itens declarados como prioridade obrigatória pelo coordenador. Ver risco R-11.1 abaixo.

## Riscos

| # | Risco | Impacto | Mitigação |
|---|-------|---------|-----------|
| R-11.1 | Volume da sprint (50 pontos) é sensivelmente maior que o histórico recente; risco real de não caber em 2 semanas com 1 dev | Alto | Ordem de corte já pré-acordada com o coordenador (ver nota acima): polish (já fora de escopo) → Tarefa 11.9 reduzida → nunca cortar Grupos 1/2/4. Se o Grupo 1 (Tarefa 11.1, GG=8) mostrar-se mais complexo que o estimado nos primeiros dias, sinalizar imediatamente ao coordenador antes de continuar, em vez de tentar absorver o atraso silenciosamente |
| R-11.2 | Conversão de `MatchController.Executar` para enumerador (`yield return`) introduz um bug sutil de captura de variável/estado mutável entre iterações do `foreach` gerado pelo compilador (armadilha clássica de closures em iteradores C#) | Alto | Teste de equivalência estrutural explícito (CA da Tarefa 11.1) comparando byte-a-byte o `MatchResult` do enumerador vs. da versão monolítica anterior, antes de qualquer tarefa subsequente depender do novo método; múltiplas seeds testadas, não apenas uma |
| R-11.3 | MonoGame em ambiente de CI/teste automatizado (sem display real) pode não ter um "modo headless" trivial, arriscando o CA de smoke test da Tarefa 11.12 | Médio | Investigar cedo (início do Grupo 3) as opções de driver nulo/headless do MonoGame; se nenhuma opção viável for encontrada, escalar ao coordenador antes de a Tarefa 11.12 ficar bloqueada — não é aceitável simplesmente pular o smoke test (L20 é critério formal) |
| R-11.4 | Mutabilidade de `TeamIdentity` referenciado por `UtilityAIDecisionSystem` (Tarefa 11.5) pode exigir mudança estrutural maior do que o estimado, dado que a Sprint 5 desenhou essas instâncias como imutáveis por construção | Médio | Avaliar na implementação uma alternativa mais barata (ex.: `UtilityAIDecisionSystem` consultar `MatchState.TeamIdentityMandante/Visitante` a cada tick em vez de guardar cópia própria) antes de assumir reconstrução completa das 22 instâncias a cada ajuste — decisão de implementação a documentar na Linha do Tempo da tarefa |
| R-11.5 | Repetição do incidente da Sprint 10 (UI estruturalmente inalcançável do processo real) agora para o modo 2D | Alto | Tarefa 11.12 (smoke test formal) é bloqueante por desenho, não descoberta tardiamente — diferente da Sprint 10, onde isso só foi pego por uma rodada de Bug Finder pós-fechamento |

## Definição de Pronto

- [ ] Todas as 14 tarefas com Status ✅ Concluída
- [ ] `dotnet test` completo 100% verde (baseline 1319/1319 + novos), confirmado **após** a rodada final de Bug Finder independente (L16)
- [ ] Mecanismo tick-a-tick real (yield por tick) funcionando na Match Engine, sem regressão no modo headless/batch (benchmark NFR-01/02 confirmado)
- [ ] `IMatchCommand` (`SubstituicaoCommand`/`AjusteTaticoCommand`) com efeito real sobre a partida em execução, em ambos os modos de apresentação (texto e 2D)
- [ ] `Presentation.TwoD` renderizando campo, jogadores, bola e placar em tempo real via MonoGame, consumindo exclusivamente API pública (`IPartidaEmExecucao`/`EventoDePartida`), nunca `MatchState`/tipo `internal` (RN-06)
- [ ] Velocidades 1x/2x/4x/8x funcionando no modo 2D
- [ ] `App` oferece roteamento real entre modo texto e modo 2D a partir do mesmo executável
- [ ] Smoke test formal do processo real em modo 2D (L20) passando — critério de aceite bloqueante, não opcional
- [ ] `Presentation.TwoD`/`App` seguindo a topologia de referência da ADR-010 (`Presentation.TwoD` → `AppCore`, nunca `App`)
- [ ] Débitos de polish visual conscientemente adiados formalmente registrados (não omitidos)
- [ ] `_context.md` atualizado ao final da sprint, incluindo o fechamento do roadmap de 11 sprints (Épico 7 completo)

## Débitos Técnicos (a preencher ao fechamento da sprint)

Esta seção deve ser preenchida **somente após** a rodada final de Bug Finder (Tarefa 11.14) e o sign-off do smoke test formal (Tarefa 11.12) — nunca antes (L16). Débitos já antecipados como aceitáveis pelo próprio planejamento desta sprint (não são achados de execução, mas decisões de escopo já registradas):

1. **Polish visual** (câmera, interpolação suave de posição entre ticks, HUD rico além do placar/relógio básico, efeitos visuais elaborados para eventos como gol/cartão) — deliberadamente fora do escopo desta sprint (ver "Decisão de Escopo do Sprint Planner" acima), a atribuir a uma futura sprint de polish/UX.
2. **Fluxo de pré-partida gráfico** (Draft/Team Setup/seleção de clube em UI MonoGame) — nesta sprint, o modo 2D cobre apenas a exibição da partida em si; o fluxo anterior à partida reaproveita as telas de console já existentes da Sprint 10, mesmo quando o usuário optar pelo modo 2D para a partida em si.
