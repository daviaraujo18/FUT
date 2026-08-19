# Implementation Plan — Fut Simulator

> Versao: 1.0 | Data: 2026-07-21 | Total de sprints: 11 | Estimativa total: ~22 semanas

---

## Visao Geral

O Fut Simulator e um simulador de temporada de futebol single-player offline. O MVP cobre o loop macro completo: carregar dados externos, montar elenco por Draft, configurar equipe, simular toda a temporada (Brasileirao + Copa do Brasil + Libertadores) com uma unica Match Engine deterministica, e apresentar estatisticas finais.

O plano esta estruturado em 11 sprints de ~2 semanas cada, organizadas em 6 epicos que mapeiam os 7 marcos oficiais do roadmap (vision.md secao 7). A Sprint 11 (renderizacao 2D) estava bloqueada pelo ADR-002, resolvido em 2026-07-30 com escolha de MonoGame.

A stack e C#/.NET 8. Toda a comunicacao entre modulos e via Event Bus in-process (ADR-007). Aleatoriedade exclusivamente via `RandomEngine` central (ADR-006). Persistencia em JSON versionado (ADR-003). Testes com xUnit, incluindo suite de replay deterministico (ADR-008).

---

## Diagrama Gantt

```mermaid
gantt
    title Fut Simulator MVP — Roadmap de Sprints (sprints de 2 semanas)
    dateFormat YYYY-MM-DD
    axisFormat %d/%b

    section Epico 1 — Fundacao
    Sprint 1 - Foundation (Core + DataLoader + World)  :s1, 2026-07-22, 14d

    section Epico 2 — Draft
    Sprint 2 - Season + Draft System                   :s2, after s1, 14d

    section Epico 3 — Team Setup
    Sprint 3 - Team Setup (Formacao + Escalacao + TeamIdentity) :s3, after s2, 14d

    section Epico 4 — Match Engine
    Sprint 4 - Match Engine Core (MatchState + tick loop + Rules basicas) :s4, after s3, 14d
    Sprint 5 - Match Engine AI (Utility AI + Probability Engine + Rules completas) :s5, after s4, 14d
    Sprint 6 - Match Engine Integracao (EventBus + Stats + Debug + testes deterministicos) :s6, after s5, 14d

    section Epico 5 — Competition System
    Sprint 7 - Competition System (calendario + Classificacao + KnockoutRules) :s7, after s6, 14d

    section Epico 6 — Temporada Completa
    Sprint 8 - Full Season Loop + Persistence (save/load + orquestracao end-to-end) :s8, after s7, 14d
    Sprint 9 - Estatisticas Finais + Encerramento de Temporada :s9, after s8, 14d

    section Epico 7 — Apresentacao
    Sprint 10 - Presentation.Text (modo texto + input do usuario) :s10, after s9, 14d
    Sprint 11 - Presentation.TwoD (MonoGame) :s11, after s10, 14d
```

---

## Status das Sprints

| # | Sprint | Epico | Status | Iteracao |
|---|--------|-------|--------|----------|
| 1 | Foundation — Core + DataLoader + World | Epico 1 | Concluída | `iteration_1.md` |
| 2 | Season + Draft System | Epico 2 | Concluída | `iteration_2.md` |
| 3 | Team Setup (Formacao + Escalacao + TeamIdentity) | Epico 3 | Concluída | `iteration_3.md` |
| 4 | Match Engine Core (MatchState + tick loop + Rules basicas) | Epico 4 | Concluída | `iteration_4.md` |
| 5 | Match Engine AI (Utility AI + Probability Engine + Rules completas) | Epico 4 | Concluída | `iteration_5.md` |
| 6 | Match Engine Integracao (EventBus + Stats + Debug + determinismo) | Epico 4 | Concluída | `iteration_6.md` |
| 7 | Competition System (calendario + Classificacao + KnockoutRules) | Epico 5 | Concluída | `iteration_7.md` |
| 8 | Full Season Loop + Persistence (save/load + end-to-end headless) | Epico 6 | Concluída | `iteration_8.md` |
| 9 | Estatisticas Finais + Encerramento de Temporada | Epico 6 | Concluída | `iteration_9.md` |
| 10 | Presentation.Text (modo texto + input do usuario) | Epico 7 | Concluída (escopo reduzido — Opção B, ver secção da Sprint 10) | `iteration_10.md` |
| 11 | Presentation.TwoD (MonoGame — ADR-002) | Epico 7 | Planejada (herda débito de interatividade real-time da Sprint 10) | `iteration_11.md` |

---

## Epicos

### Epico 1 — Fundacao Tecnica

**Descricao**: Estabelecer a solution .NET 8, os projetos (class libraries), as dependencias de build, e os tres modulos base que todos os outros consomem: `Core` (RandomEngine + EventBus + tipos-base), `DataLoader` (leitura/parsing/validacao de JSON) e `World` (entidades permanentes de dominio).

**Sprints**: Sprint 1.

**Criterio de saida**: `dotnet build` verde, dados carregados e validados de arquivos JSON externos, fail-fast funcional para dados ausentes.

---

### Epico 2 — Draft

**Descricao**: Implementar `Season` (ciclo de vida da Temporada, seed mestre) e `Draft System` (sorteio de 5 candidatos por slot posicional, escolha do usuario e da IA, producao de 20 elencos exatos). Cobrir todas as restricoes do Draft (RN-14 a RN-19).

**Sprints**: Sprint 2.

**Criterio de saida**: Draft global simulavel ponta-a-ponta em modo headless; log de escolhas reproduzivel via mesmo seed; elencos de 20 jogadores sem duplicacao.

---

### Epico 3 — Team Setup

**Descricao**: Implementar selecao de `Formacao` (permanente na temporada), montagem da `Escalacao` (11 titulares + 9 reservas), definicao da `TeamIdentity` (Visao Tatica, Funcoes Individuais, Pressao, Linha Defensiva, Amplitude, Ritmo, Construcao, Transicao), e validacoes de pre-partida (RN-27/28).

**Sprints**: Sprint 3.

**Criterio de saida**: Sistema recusa inicio de partida com Escalacao invalida ou TeamIdentity ausente; usuario pode alterar Escalacao e TeamIdentity entre partidas.

---

### Epico 4 — Match Engine

**Descricao**: O sistema mais critico. Implementar a Match Engine unica, deterministica, headless-first, que roda partidas assistidas e nao-assistidas com o mesmo codigo (RN-07/08). Dividida em tres sprints por complexidade:

- **Sprint 4**: estrutura interna (`MatchState`, `Match Controller`, loop de tick, `Movement Engine`, `Ball Engine`, `Rules Engine` com regras basicas — faltas simples, tempo).
- **Sprint 5**: `Utility AI` (avaliacao de candidatos por atributo + funcao tatica + contexto, sem identidade — RN-02), `Probability Engine` (sucesso/falha via RandomEngine), `Rules Engine` completo (cartoes, impedimento, escanteios, laterais, tiros de meta, penaltis, prorrogacao).
- **Sprint 6**: integracao do `EventBus` (publicacao de `EventoDePartida`), `Stats` (derivacao exclusiva do log — RN-09), `Debug` (exposicao de candidatos/scores da Utility AI — RF-28/29), suite de testes deterministicos (xUnit replay — ADR-008), benchmark de performance (NFR-01: rodada ≤5s).

**Sprints**: Sprints 4, 5, 6.

**Criterio de saida**: Partida simulavel ponta-a-ponta, deterministicamente, com log de eventos completo; rodada de 10 partidas ≤5s; Suite de replay verde.

---

### Epico 5 — Competition System

**Descricao**: Gerar o calendario completo da temporada (Brasileirao 38 rodadas + Copa do Brasil todas as fases + Libertadores grupos + mata-mata), gerir `Fase`, `Rodada`, `Confronto`, aplicar `KnockoutRules` via `CompetitionConfig` declarativo (RN-20/21/22), calcular e atualizar `Classificacao`.

**Sprints**: Sprint 7.

**Criterio de saida**: Calendario gerado deterministicamente para os tres torneios; classificacao recalculavel a qualquer momento; mata-mata com prorrogacao/penaltis quando aplicavel; clubes estrangeiros apenas na Libertadores (RN-21).

---

### Epico 6 — Temporada Completa + Persistencia + Estatisticas Finais

**Descricao**: Orquestrar o loop completo de temporada (Draft → Team Setup → partidas rodada-a-rodada → atualizacao de classificacao → encerramento), implementar save/load JSON versionado entre partidas (RF-23/24/25, NFR-08/09), e entregar a tela de fim de temporada com campeoes, classificacoes finais, artilharia, estatisticas individuais/coletivas e `SeasonRecords` (RF-08). Benchmark de temporada completa (NFR-02: ≤3min).

**Sprints**: Sprints 8 e 9.

**Criterio de saida**: Temporada simulavel do inicio ao fim em modo headless; save/load funcional; temporada completa ≤3min; estatisticas finais exibidas corretamente.

---

### Epico 7 — Apresentacao (Texto e 2D)

**Descricao**: Camadas de apresentacao plugaveis, assinantes read-only do EventBus, sem logica de simulacao.

- **Sprint 10**: `Presentation.Text` — log narrativo em console, telas de fluxo (Draft, Team Setup, Classificacao), captura de input do usuario (substituicoes, ajustes taticos via `IMatchCommand`), velocidades 1x/2x/4x/8x no modo texto.
- **Sprint 11**: `Presentation.TwoD` — visualizacao grafica 2D via MonoGame (ADR-002).

**Sprints**: Sprints 10, 11.

**Criterio de saida (Sprint 10)**: Partida assistida em modo texto jogavel ponta-a-ponta; substituicoes e ajustes taticos funcionais; velocidades de reproducao implementadas.

**Criterio de saida (Sprint 11)**: Campo 2D top-down com jogadores, bola e eventos visuais em tempo real via MonoGame.

---

## Sprints

### Sprint 1 — Foundation: Core + DataLoader + World

- **Goal**: Ter a solution .NET 8 estruturada com todos os projetos (class libraries) e os tres modulos base funcionais: `Core`, `DataLoader` e `World`.
- **Escopo macro**:
  - Criacao da solution com projetos: `Core`, `DataLoader`, `World`, `Season`, `Draft`, `MatchEngine`, `CompetitionSystem`, `Stats`, `Persistence`, `Presentation.Text`, `Presentation.TwoD` (stub), `Debug`, `App`, `Tests`.
  - Implementacao de `RandomEngine` central + mecanismo de derivacao de sub-streams por contexto (ADR-006).
  - Implementacao de `IEventBus` in-process sincrono (ADR-007).
  - Tipos-base compartilhados (identificadores fortemente tipados, Result/Error).
  - `DataLoader`: leitura/parsing/validacao de JSON de `Clube`, `Jogador`, `Estadio`, `CompetitionConfig` via `System.Text.Json`; fail-fast com mensagem clara (RF-26/27).
  - Entidades de `World`: `Clube`, `Jogador`, `Estadio`, `CompetitionConfig` com `KnockoutRules` (RN-23).
  - Estrutura de dados de exemplo (fixtures JSON para testes).
  - Configuracao do projeto `Tests` com xUnit (ADR-008).
- **Dependencias**: Nenhuma (sprint inicial).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-26, RF-27.
- **RNs cobertos**: RN-23, RN-29, RN-30 (estrutural).
- **NFRs cobertos**: NFR-06 (estrutura modular), NFR-07, NFR-11.

---

### Sprint 2 — Season + Draft System

- **Goal**: Ciclo de vida da `Temporada` e Draft global funcionando em modo headless, com saida reproduzivel dado mesmo seed.
- **Escopo macro**:
  - `Temporada`: criacao com seed mestre, estados `draft_pendente` / `em_andamento` / `encerrada`.
  - `ClubeParticipante`: instancia de `Clube` na `Temporada`, referencia a `Elenco`, `Formacao`, `TeamIdentity`, `Escalacao`.
  - `Draft System`: sorteio de 5 candidatos por slot posicional via `RandomEngine`; escolha do usuario (stub de input) ou IA aleatoria (RN-16); producao de `Elenco` de 20 jogadores exatos (RN-17); garantia de zero duplicacao entre elencos (RN-19); historico de escolhas para replay/debug.
  - Restricao de formacao permanente (RN-18) aplicada desde o Draft.
  - Testes: Draft reproduzivel com mesmo seed; elenco de exatamente 20 jogadores; pool sem duplicacao.
- **Dependencias**: Sprint 1 (Core, DataLoader, World).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-01, RF-02, RF-03, RF-09, RF-10, RF-11, RF-12, RF-13.
- **RNs cobertos**: RN-10, RN-11, RN-14, RN-15, RN-16, RN-17, RN-18, RN-19, RN-29, RN-30.

---

### Sprint 3 — Team Setup: Formacao + Escalacao + TeamIdentity

- **Goal**: Usuario pode configurar Escalacao e TeamIdentity antes de cada partida, com validacoes de pre-partida funcionais.
- **Escopo macro**:
  - `Formacao`: 11 slots posicionais, quais posicoes podem ser reservas, permanente na temporada (RN-18).
  - `Escalacao`: 11 titulares + 9 reservas, validada contra `Formacao` (RN-28); alteravel entre partidas usando apenas jogadores do proprio elenco.
  - `TeamIdentity`: Visao Tatica, Funcoes Individuais, Pressao, Linha Defensiva, Amplitude, Ritmo, Construcao, Transicao; obrigatoria para iniciar partida (RN-27).
  - Fluxo de preparacao de partida: Season fornece `MatchSetupRequest` (Escalacao + TeamIdentity de ambos os clubes, matchSeed); validacoes bloqueiam inicio se Escalacao ou TeamIdentity invalidas.
  - IA dos outros clubes: TeamIdentity gerada automaticamente (logica simples de fallback para o MVP).
  - Testes: partida recusada sem TeamIdentity; Escalacao invalida rejeitada; alteracao de Escalacao entre partidas valida.
- **Dependencias**: Sprint 2 (Season, Draft).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-02, RF-04, RF-05, RF-14, RF-15.
- **RNs cobertos**: RN-24, RN-25, RN-27, RN-28.

---

### Sprint 4 — Match Engine Core: MatchState + Tick Loop + Rules Basicas

- **Goal**: Partida simulavel de ponta a ponta com regras basicas, MatchState privado mutado apenas pela Match Engine.
- **Escopo macro**:
  - Estrutura interna da Match Engine: `Match Controller` (setup, loop de tick, apito inicial/final), `MatchState` privado (`BallState`, `PlayerStates`, `Score`, `Clock`, `Possession`, buffer de eventos).
  - `Perception System`: o que cada jogador percebe no tick corrente.
  - `Movement Engine` e `Ball Engine`: atualizacao fisica simplificada de posicao/velocidade.
  - `Rules Engine` basico: tempo de jogo (45min + acrescimos), posse, substituicoes simples.
  - Tick loop: Perception → decisao placeholder → mutacao do MatchState → publicacao de EventoDePartida.
  - Contrato `MatchResult` (placar, log de eventos, motivo de encerramento).
  - Integracao basica com `IEventBus` (publicacao de eventos).
  - Testes: partida roda sem crash do inicio ao fim; MatchState nunca acessivel fora do modulo.
- **Dependencias**: Sprint 3 (MatchSetupRequest pronto, Season/TeamIdentity).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-16, RF-18 (parcial), RF-20 (parcial), RF-21.
- **RNs cobertos**: RN-01 (estrutural), RN-06, RN-07, RN-08 (estrutural).

---

### Sprint 5 — Match Engine AI: Utility AI + Probability Engine + Rules Completas

- **Goal**: Toda decisao de jogador emerge da Utility AI + Probability Engine; Rules Engine completo com todas as regras de jogo.
- **Escopo macro**:
  - `Utility AI`: avaliacao de acoes candidatas por atributo + funcao tatica + `TeamIdentity` + contexto/percepcao + fadiga intra-partida; nunca conhece identidade do jogador ou Overall (RN-02, RN-03); publicacao de metadados de decisao para Debug.
  - `Probability Engine`: resolve sucesso/falha de cada acao escolhida via `RandomEngine` exclusivamente (RN-29).
  - `Rules Engine` completo: faltas, cartoes amarelo/vermelho, impedimento, escanteios, laterais, tiros de meta, penaltis durante o jogo (RF-18).
  - `KnockoutRules`: prorrogacao e penaltis em mata-mata empatado no agregado (RF-19).
  - Fadiga intra-partida: zero recuperacao durante a partida; full recovery entre partidas (RN-13).
  - Testes: nenhum gol/evento por script (verificavel via log); IA nao conhece nome de jogador; sub-stream deterministico por partida.
- **Dependencias**: Sprint 4 (Match Engine Core com estrutura de tick e MatchState).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-17, RF-18, RF-19.
- **RNs cobertos**: RN-01, RN-02, RN-03, RN-04, RN-05, RN-07, RN-08, RN-12, RN-13, RN-29, RN-30.
- **NFRs cobertos**: NFR-04, NFR-05.

---

### Sprint 6 — Match Engine Integracao: Stats + Debug + Testes Deterministicos

- **Goal**: Pipeline EventBus → Stats → Debug completo e validado; suite de testes de replay deterministico verde; benchmark de performance atingido.
- **Escopo macro**:
  - `Stats`: derivacao de `Classificacao`, `EstatisticaJogador`, `EstatisticaClube`, `SeasonRecords` exclusivamente do log de `EventoDePartida` (RN-09); assinante read-only do EventBus.
  - `Debug`: exposicao de candidatos/scores da Utility AI (RF-28) e log de eventos acessivel/legivel (RF-29); assinante read-only do EventBus.
  - Suite de testes deterministicos: dado mesmo seed + config + entradas, log de `EventoDePartida` identico entre execucoes (NFR-04, ADR-008).
  - Testes de replay: validam que execucao sequencial e paralela da rodada produzem mesmo resultado (ADR-005).
  - Benchmark: rodada de 10 partidas ≤5s sem renderizacao (NFR-01). Ativacao opcional de `Task.WhenAll` se benchmark mostrar necessidade (ADR-005).
  - Validacao de que `MatchState` nao e alcancavel fora do modulo `MatchEngine`.
- **Dependencias**: Sprint 5 (Match Engine completo); Sprint 2 (Season para seed).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-20, RF-22, RF-28, RF-29.
- **RNs cobertos**: RN-05, RN-06, RN-09, RN-29, RN-30.
- **NFRs cobertos**: NFR-01, NFR-04, NFR-05.

---

### Sprint 7 — Competition System: Calendario + Classificacao + KnockoutRules

- **Goal**: Calendario completo dos tres torneios gerado deterministicamente; classificacao atualizada apos cada partida; mata-mata resolvido corretamente.
- **Escopo macro**:
  - Geracao de calendario: Brasileirao (38 rodadas, pontos corridos), Copa do Brasil (fases regulamentares), Libertadores (fase de grupos + mata-mata).
  - Entidades: `Fase`, `Rodada`, `Confronto`.
  - `CompetitionConfig` declarativo: toda regra de competicao (numero de rodadas, criterios de desempate, prorrogacao, penaltis, classificados por fase) definida em configuracao — zero hardcode na Match Engine (RN-20).
  - `KnockoutRules`: prorrogacao e penaltis quando empate no agregado; gol fora nao e criterio (RN-22).
  - Clubes estrangeiros apenas na Libertadores (RN-21).
  - `Classificacao` recalculavel a qualquer momento a partir das partidas encerradas.
  - Testes: calendario deterministico dado mesmo seed; clube estrangeiro nao aparece no Brasileirao/Copa; mata-mata resolvido corretamente.
- **Dependencias**: Sprint 6 (Match Engine + Stats + EventBus integrados); Sprint 3 (ClubeParticipante com Elenco e TeamIdentity).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-06, RF-07, RF-19, RF-20, RF-21, RF-22.
- **RNs cobertos**: RN-20, RN-21, RN-22.
- **NFRs cobertos**: NFR-10 (novas competicoes via config).

---

### Sprint 8 — Full Season Loop + Persistence (Save/Load)

- **Goal**: Temporada simulavel do inicio ao fim em modo headless; save/load funcional entre partidas; benchmark de temporada completa atingido.
- **Escopo macro**:
  - Orquestracao do loop completo: Draft → Team Setup → rodadas em sequencia seguindo o calendario → atualizacao de classificacao → encerramento da temporada.
  - `App` (composition root): bootstrapa DI, orquestra ciclo de vida da temporada.
  - `Persistence`: save JSON versionado (`schemaVersion`) via `System.Text.Json`; snapshot auto-suficiente de `Season + Competitions + Standings + Stats + Elencos + TeamIdentity + Escalacoes`; nunca serializa `MatchState` (ADR-003); save/load apenas entre partidas (NFR-08).
  - Load: reconstroi estado exatamente no ponto entre partidas em que foi salvo (NFR-09, RF-25).
  - Benchmark: temporada completa (Brasileirao 38 rodadas + Copa + Libertadores) ≤3min sem renderizacao (NFR-02).
  - Testes: save + load + continuacao produz mesmo resultado que rodar sem interrupcao; MatchState nunca presente no arquivo de save.
- **Dependencias**: Sprint 7 (Competition System completo); Sprint 6 (Stats e Debug integrados).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-01, RF-07, RF-23, RF-24, RF-25.
- **RNs cobertos**: RN-10, RN-11.
- **NFRs cobertos**: NFR-02, NFR-08, NFR-09.

---

### Sprint 9 — Estatisticas Finais + Encerramento de Temporada

- **Goal**: Tela/output de fim de temporada completo com campeoes, classificacoes finais, artilharia, estatisticas e SeasonRecords.
- **Escopo macro**:
  - Finalizacao do modulo `Stats`: `SeasonRecords` (records de gols, assistencias, sequencias, zebras); estatisticas individuais (artilharia, assistencias, cartoes, minutos jogados); estatisticas coletivas (aproveitamento, gols pro/contra, classificacao final).
  - Output de fim de temporada: campeoes dos tres torneios, classificacao final do Brasileirao, artilheiro, assistente, destaque do torneio.
  - RF-08: apresentacao de campeoes, classificacoes, estatisticas, SeasonRecords.
  - Validacao de que todas as estatisticas derivam exclusivamente do log de `EventoDePartida` (RN-09).
  - Possibilidade de iniciar nova temporada (RF-01 — loop de rejogabilidade).
  - Testes: reconstrucao de estatisticas a partir do log produz resultados identicos; SeasonRecords corretos para temporadas seed-identicas.
- **Dependencias**: Sprint 8 (Full Season Loop + Persistence).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-08, RF-22.
- **RNs cobertos**: RN-09.
- **NFRs cobertos**: NFR-05.

---

### Sprint 10 — Presentation.Text: Modo Texto + Input do Usuario

> **Concluída em 2026-08-19** (15/15 tarefas, `dotnet test` 1319/1319 verdes). **Escopo real entregue divergiu do texto original abaixo** — decisão de escopo "Opção B", confirmada pelo coordenador e registrada em `docs/progress/iteration_10.md` (topo do documento) e propagada aqui pelo CTO (2026-08-19): ver nota de escopo logo após o Goal.

- **Goal**: Partida assistida em modo texto jogavel ponta-a-ponta; usuario pode interagir com substituicoes e ajustes taticos; loop de temporada completo jogavel via console.
- **Nota de escopo (CTO, 2026-08-19):** "usuario pode interagir com substituicoes e ajustes taticos" **nao foi cumprido literalmente nesta sprint**. `IMatchCommand`/`SubstituicaoCommand`/`AjusteTaticoCommand` foram entregues como contrato estrutural validavel (Tarefas 10.13/10.14), mas sem nenhum mecanismo de pausa/injecao tick-a-tick dentro da execucao da Match Engine — toda partida roda do inicio ao fim antes de qualquer exibicao (modo espectador puro). Construir esse mecanismo e uma extensao arquitetural real da Match Engine (fechada e estavel desde a Sprint 6), nao um "consumidor a mais". O restante do Goal ("loop de temporada completo jogavel via console") **foi cumprido integralmente**, incluindo o maior debito arquitetural do projeto (Tarefa 8.12 — pausa/retomada real do loop + save/load fiado em producao, fechado nas Tarefas 10.1-10.4). Debito de interatividade em tempo real formalmente herdado pela Sprint 11 (ver nota de escopo abaixo).
- **Escopo macro**:
  - `Presentation.Text` (console/terminal): assinante read-only do EventBus; renderizacao narrativa de eventos de partida em texto. **Entregue.**
  - Telas de fluxo: selecao de clube, escolha de formacao, tela de Draft (usuario escolhe 1 de 5), Team Setup (Escalacao + TeamIdentity), Classificacao, Artilharia, resumo de rodada. **Entregue** (Tarefas 10.6-10.11).
  - Captura de input do usuario durante partida: substituicoes e ajustes taticos via `IMatchCommand` (nunca escrita direta no MatchState — RN-06, RN-26). **Entregue apenas como contrato estrutural + captura de intencao via console (Tarefas 10.13/10.14); nenhum efeito real na partida em execucao nesta sprint — ver nota de escopo acima.**
  - Velocidades de reproducao: 1x / 2x / 4x / 8x em modo texto (RF-16, NFR-03). **Entregue** — puramente sobre o log ja produzido pela Match Engine (Tarefa 10.12).
  - Opcao de simular partida sem renderizacao (RF-16). **Entregue** (Tarefa 10.7).
  - Testes: substituicao feita pelo usuario reflete corretamente no proximo tick valido; Presentation nunca referencia MatchState internamente. **Parcialmente entregue**: encapsulamento (Presentation nunca referencia MatchState) confirmado por teste de reflexao; "substituicao reflete no proximo tick valido" nao aplicavel nesta sprint (nenhum tick real acessivel a partir de Presentation ainda) — fica para a Sprint 11.
  - **Alem do escopo original, nao previsto neste plano:** fiacao real de save/load em producao (`CompositionRoot`/`Program.cs`) e primeiro ponto real de pausa/retomada do loop de temporada entre rodadas — fechamento do maior debito arquitetural do projeto, herdado da Tarefa 8.12 (Sprint 8). Ver `docs/progress/_context.md` para o registro completo.
- **Dependencias**: Sprint 9 (temporada completa + estatisticas prontas); Sprint 6 (EventBus integrado).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-11, RF-14, RF-16, RF-17 (RF-17 apenas estrutural — ver nota de escopo).
- **RNs cobertos**: RN-06, RN-26.
- **NFRs cobertos**: NFR-03, NFR-06, NFR-07.
- **Criterio de saida (Sprint 10) — reavaliado pelo CTO em 2026-08-19**: Partida assistida em modo texto jogavel ponta-a-ponta (**cumprido**, modo espectador); loop de temporada completo jogavel via console incluindo pausa/save/retomada real (**cumprido**); substituicoes e ajustes taticos funcionais (**nao cumprido — apenas contrato estrutural + captura de intencao; efeito real e escopo obrigatorio da Sprint 11**); velocidades de reproducao implementadas (**cumprido**).

---

### Sprint 11 — Presentation.TwoD: Visualizacao Grafica 2D

> **ADR-002 resolvido em 2026-07-30.** Motor escolhido: MonoGame.
> **Nota de escopo herdada da Sprint 10 (CTO, 2026-08-19):** a Sprint 11 herda, como escopo de entrada obrigatorio, o debito formalmente registrado no fechamento da Sprint 10 (`iteration_10.md`, secao "Debitos Tecnicos") — o mecanismo de pausa/injecao tick-a-tick da Match Engine (ponto real de pausa/retomada durante a simulacao de uma partida, nao apenas entre partidas) e o wiring real de `IMatchCommand` (`SubstituicaoCommand`/`AjusteTaticoCommand`, ja definidos e testados como contrato estrutural nas Tarefas 10.13/10.14) ao estado da partida em execucao. Este e o mesmo mecanismo que a visualizacao 2D assistida (abaixo) ja precisaria construir — a decisao de escopo da Sprint 10 (Opcao B) foi deliberada exatamente para evitar construir essa extensao duas vezes.

- **Goal**: Partida assistida com visualizacao grafica 2D (campo top-down, jogadores, bola, placar, eventos) rodando com a mesma Match Engine headless.
- **Escopo macro**:
  - `Presentation.TwoD`: assinante read-only do EventBus; renderizacao grafica 2D de campo, jogadores e bola via MonoGame.
  - Posicoes dos jogadores derivadas de `EventoDePartida` (nunca do MatchState interno).
  - Velocidades 1x / 2x / 4x / 8x (RF-16, NFR-03).
  - Match Engine permanece 100% headless — nenhuma dependencia de motor grafico dentro do projeto `MatchEngine`.
  - **Herdado da Sprint 10 (débito formal, não opcional):** mecanismo de pausa/injeção tick-a-tick da Match Engine + wiring real de `IMatchCommand` (substituição/ajuste tático com efeito real na partida em execução) — reaproveitando integralmente o contrato já validado nas Tarefas 10.13/10.14, sem reimplementação.
- **Dependencias**: Sprint 10 (Presentation.Text como referencia de contrato de apresentacao; `IMatchCommand` estrutural pronto para wiring real).
- **Estimativa**: 2 semanas.
- **RFs cobertos**: RF-16 (modo 2D), RF-17 (agora com wiring real — ver nota de escopo herdada).
- **NFRs cobertos**: NFR-03, NFR-06, NFR-07.

---

## Decisoes Arquiteturais Registradas

| Tema | Decisao |
|------|---------|
| Linguagem/runtime | C# / .NET 8 (LTS) — ADR-001 |
| Renderizacao 2D | MonoGame (ADR-002) |
| Modo texto | Console/terminal, projeto proprio, sem motor grafico |
| Persistencia | JSON versionado (`System.Text.Json`), um save = snapshot da Temporada — ADR-003 |
| Dados de mundo | JSON primario; CSV como possivel adicional (em aberto — ADR-004) |
| Comunicacao entre modulos | Event Bus in-process sincrono — ADR-007 |
| Aleatoriedade | `RandomEngine` central com seeds derivados por contexto — ADR-006 |
| Paralelismo de rodada | Seeds independentes por partida; `Task.WhenAll` como opcional se benchmark exigir — ADR-005 |
| Testes | xUnit + suite de replay deterministico — ADR-008 |
| Cadencia de sprints | 2 semanas |

---

## Riscos do Projeto

| # | Risco | Impacto | Mitigacao |
|---|-------|---------|-----------|
| R-01 | ADR-002 resolvido (MonoGame). Risco residual: curva de aprendizado do MonoGame | Baixo | Sprint 11 dedicada apenas a integracao visual; prototipo isolado antes de integrar |
| R-02 | Performance da Match Engine nao atinge NFR-01 (rodada ≤5s) | Alto | Benchmark na Sprint 6; paralelismo de rodada (ADR-005) como alavanca de otimizacao |
| R-03 | Complexidade da Utility AI (22 jogadores × ticks × 10 partidas) | Medio | Sprint 5 dedicada; Utility AI com interface clara para profiling isolado |
| R-04 | Geracao de calendario complexo (tres torneios, fases diferentes) | Medio | CompetitionConfig declarativo (ADR — RN-20) isola regras; testes de calendario na Sprint 7 |
| R-05 | Escopo da Match Engine subestimado (Rules Engine completo) | Medio | Sprint 4 e Sprint 5 separadas; Sprint 4 apenas estrutura, Sprint 5 logica completa |
| R-06 | Confirmacao de suporte a CSV como formato adicional (ADR-004 em aberto) | Baixo | DataLoader JSON e suficiente para o MVP; CSV e adicao posterior sem redesenho |

---

## Matriz de Rastreabilidade — Requisitos x Sprints

Legenda: **I** = implementacao principal | **P** = preparacao/estrutural | **V** = validacao/teste

| Requisito | S1 | S2 | S3 | S4 | S5 | S6 | S7 | S8 | S9 | S10 | S11 |
|-----------|:--:|:--:|:--:|:--:|:--:|:--:|:--:|:--:|:--:|:---:|:---:|
| RF-01 Nova temporada | P | P | | | | | | I | | | |
| RF-02 Formacao permanente | | I | V | | | | | | | | |
| RF-03 Draft global | | I | | | | | | | | | |
| RF-04 Escalacao inicial | | | I | | | | | | | | |
| RF-05 TeamIdentity inicial | | | I | | | | | | | | |
| RF-06 Calendario | | | | | | | I | | | | |
| RF-07 Avanca rodada a rodada | | | | | | | | I | | | |
| RF-08 Estatisticas finais | | | | | | | | | I | | |
| RF-09/10/11/12/13 Draft | | I | | | | | | | | | |
| RF-14 Ajuste pre-partida | | | I | | | | | | | I | |
| RF-15 Validacao pre-partida | | | I | | | | | | | | |
| RF-16 Assistir/simular | | | | P | | | | | | I | I |
| RF-17 Substituicoes/taticas | | | | | | | | | | I | I |
| RF-18 Match Engine completa | | | | P | I | V | | | | | |
| RF-19 Mata-mata/penaltis | | | | | I | | I | | | | |
| RF-20 Persiste resultado | | | | | | I | I | | | | |
| RF-21 Rodada | | | | P | | I | I | | | | |
| RF-22 Pos-rodada | | | | | | I | I | | | | |
| RF-23/24/25 Save/Load | | | | | | | | I | | | |
| RF-26/27 DataLoader/validacao | I | | | | | | | | | | |
| RF-28 Modo debug | | | | | P | I | | | | | |
| RF-29 Log de eventos | | | | P | | I | | | | | |
| RN-01 Zero scripts | | | | P | I | V | | | | | |
| RN-02 IA sem identidade | | | | | I | V | | | | | |
| RN-03 Overall proibido | | | | | I | V | | | | | |
| RN-06 So Match Engine muta | | | | I | V | V | | | | | |
| RN-07/08 Engine unica | | | | I | V | V | | | | I | I |
| RN-09 Stats do log | | | | | | I | V | | V | | |
| RN-10 Draft obrigatorio | | I | | | | | | V | | | |
| RN-11 Elenco imutavel | | I | V | | | | | V | | | |
| RN-14-19 Regras do Draft | | I | | | | | | | | | |
| RN-20-22 Regras Competicao | | | | | | | I | | | | |
| RN-23 Dados externos | I | | | | | | | | | | |
| RN-27/28 Setup obrigatorio | | | I | | | | | | | | |
| RN-29/30 Determinismo | P | I | | | I | V | | V | | | |
| NFR-01 Rodada ≤5s | | | | | | I | | | | | |
| NFR-02 Temporada ≤3min | | | | | | | | I | | | |
| NFR-03 Velocidades partida | | | | | | | | | | I | I |
| NFR-04/05 Replay/log | | | | | | I | | | V | | |
| NFR-06/07 Modularidade | I | | | | | | | | | V | V |
| NFR-08/09 Persistencia | | | | | | | | I | | | |
| NFR-10/11 Extensibilidade | I | | | | | | I | | | | |
