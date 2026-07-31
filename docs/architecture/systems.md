# Systems — Fut Simulator

> **Status: DETALHADO pelo agente `cto` em 2026-07-21.** Stack técnica definida em `decisions.md` (ADR-001 a ADR-008). Cada sistema abaixo é um projeto (class library) na solution C#/.NET 8, exceto onde indicado.

Convenção: cada sistema documenta **Responsabilidade**, **Entradas**, **Saídas**, **Dependências** (só "para baixo" — nunca para Presentation/Stats/Debug a partir da Match Engine).

---

## Core

**Responsabilidade**: Prover a base transversal usada por todos os outros módulos — `RandomEngine` central (ADR-006), Event Bus in-process (ADR-007), tipos-base (ex.: identificadores fortemente tipados, resultado/erro), invariantes reutilizáveis (ex.: validação "exatamente N itens").

**Entradas**: Seed mestre da Temporada (para instanciar `RandomEngine`); identificadores de contexto para derivar sub-streams (Draft, Partida).

**Saídas**: Instâncias de `RandomEngine` por contexto; barramento de eventos (`IEventBus`) para publish/subscribe; tipos-base compartilhados.

**Dependências**: Nenhuma (base da pirâmide).

---

## DataLoader

**Responsabilidade**: Ler, parsear e validar os arquivos JSON externos de `Clube`, `Jogador`, `Estádio`, `CompetitionConfig` (RN-23, RF-26/27). Fail-fast com mensagem clara se dado obrigatório ausente ou inconsistente. Zero geração fictícia silenciosa (RF-27).

**Entradas**: Caminhos/arquivos JSON de dados de mundo.

**Saídas**: Instâncias validadas de entidades de `World`, prontas para consumo pelo `Season`/Draft.

**Dependências**: `Core` (tipos-base, erros).

---

## World

**Responsabilidade**: Representar as entidades permanentes e imutáveis do "mundo" do jogo: `Clube` (nome, país, sigla, cores, estádio, competições), `Jogador` (atributos técnicos/físicos/mentais, posição, idade, nacionalidade), `Estádio`, `CompetitionConfig` (declarativo: formato, rodadas, participantes, desempatadores, `KnockoutRules`).

**Entradas**: Dados materializados pelo `DataLoader`.

**Saídas**: Catálogo consultável de entidades de mundo, consumido por `Season` (Draft) e `Competition System`.

**Dependências**: `Core`, `DataLoader`.

---

## Season

**Responsabilidade**: Gerir o ciclo de vida da `Temporada`: criação (seed, estado `draft_pendente`), transição para `em_andamento`/`encerrada`, e as entidades por-clube-por-temporada: `ClubeParticipante`, `Elenco` (20 jogadores, imutável — RN-11/17), `Formação` (permanente após escolhida — RN-18), `Escalação` (11+9, alterável entre partidas), `TeamIdentity` (entrada obrigatória da Utility AI — RN-27).

**Entradas**: Clubes/jogadores de `World`; escolhas do usuário (clube, formação); resultado do `Draft System`.

**Saídas**: `Temporada` com `ClubeParticipante`s completos, prontos para o `Competition System` gerar calendário.

**Dependências**: `Core`, `World`, `Draft System` (subcomponente).

---

## Draft System

**Responsabilidade**: Executar o Draft global e simultâneo (RF-09–13, RN-14–19): para cada `ClubeParticipante` e cada slot posicional da `Formação` escolhida, sortear 5 candidatos do pool (via `RandomEngine`), e resolver a escolha (usuário ou IA aleatória — RN-16 proíbe IA enviesar por atributo). Produz exatamente 20 jogadores por `Elenco`. Garante que cada `Jogador` do pool pertence a um único `Elenco` por Temporada (RN-19).

**Entradas**: Pool de jogadores elegíveis (Série A + estrangeiros de Libertadores) de `World`; `Formação` já travada por clube; `RandomEngine` derivado do seed da Temporada; escolhas do usuário quando for a vez dele.

**Saídas**: `Elenco` (20 jogadores) por `ClubeParticipante`; histórico de escolhas do Draft (para replay/debug).

**Dependências**: `Core`, `World`.

---

## Competition System

**Responsabilidade**: Gerar calendário (Brasileirão 38 rodadas + Copa do Brasil + Libertadores), gerir `Fase`, `Rodada`, `Confronto`, aplicar `KnockoutRules` (prorrogação/pênaltis em mata-mata empatado) e calcular `Classificação`. Toda regra de competição é **declarativa via `CompetitionConfig`** — proibido hardcode de lógica de competição na Match Engine (RN-20–22). Gol fora de casa nunca é critério de desempate (RN-22).

**Entradas**: `CompetitionConfig` (de `World`), `ClubeParticipante`s da `Temporada` (de `Season`), resultados de partidas encerradas (via log de `EventoDePartida`, indiretamente através de `Stats`).

**Saídas**: Calendário de `Rodada`s/`Confronto`s; `Classificação` por fase, recalculável a qualquer momento a partir das partidas encerradas.

**Dependências**: `Core`, `World`, `Season`.

---

## Match Engine

**Responsabilidade**: **Sistema mais crítico.** Única responsável por mutar `MatchState` (RN-06). Simula uma partida completa (2 tempos de 45min + acréscimos, faltas, cartões, impedimento, laterais, escanteios, tiros de meta, pênaltis, prorrogação/pênaltis quando aplicável via `KnockoutRules`) tick a tick. Nenhum evento é scriptado — tudo emerge de Utility AI + Probability Engine (RN-01). Não existe versão "rápida"/simplificada — a mesma engine roda partidas assistidas e não-assistidas (RN-07/08), só a presença de um assinante de Rendering no Event Bus muda.

**Subcomponentes internos** (não são projetos separados, mas responsabilidades internas bem isoladas dentro do projeto `MatchEngine`):
- **Match Controller** — setup (recebe Escalação + TeamIdentity dos dois clubes, valida RN-27/28), loop de tick, apito inicial/final.
- **World State / MatchState** — representação mutável do campo: `BallState`, `PlayerStates` (22 jogadores), `Score`, `Clock`, `Possession`, buffer de `Events` do tick corrente. **Privado ao módulo** — nenhum outro sistema recebe referência mutável.
- **Perception System** — o que cada jogador "percebe" no tick corrente (contexto para a Utility AI).
- **Utility AI** — para cada jogador, a cada tick, avalia ações candidatas e escolhe a de maior utilidade, com base em atributos + função tática + `TeamIdentity` + contexto/percepção + fadiga. **Nunca** conhece identidade do jogador ou `Overall` (RN-02, RN-03).
- **Probability Engine** — resolve sucesso/falha da ação escolhida (ex.: precisão de um passe), consumindo exclusivamente `RandomEngine` (RN-29).
- **Movement Engine / Ball Engine** — atualização física simplificada de posição/velocidade de jogadores e bola.
- **Rules Engine** — faltas, cartões, impedimento, escanteios, laterais, tiros de meta, pênaltis, substituições, prorrogação.
- **MatchState mutator** — único ponto de escrita sobre o estado da partida.

**Entradas**: `Escalação` + `TeamIdentity` de ambos os `ClubeParticipante`s (de `Season`); `RandomEngine` derivado por partida (matchSeed, ADR-005/006); `KnockoutRules` quando a partida pertence a um `Confronto` de mata-mata empatado.

**Saídas**: Log de `EventoDePartida` (fonte única de estatísticas — RN-09); placar final; publicação de eventos no Event Bus a cada tick relevante, consumidos por `Rendering`, `Stats`, `Debug`.

**Dependências**: `Core` (RandomEngine, EventBus), `Season` (para receber Escalação/TeamIdentity), `Competition System` (para receber `KnockoutRules` quando aplicável). **Nunca** depende de `Presentation.*`, `Stats` ou `Persistence`.

---

## Stats

**Responsabilidade**: Derivar `Classificação`, `EstatísticaJogador`, `EstatísticaClube`, `SeasonRecords` **exclusivamente** a partir do log de `EventoDePartida` (RN-09) — nunca lê `MatchState` diretamente nem mantém contadores paralelos que possam divergir do log.

**Entradas**: Eventos publicados pela Match Engine no Event Bus (assinatura read-only).

**Saídas**: Estatísticas e classificações consultáveis pela `Persistence` (para save) e pela `Presentation` (para exibição).

**Dependências**: `Core` (Event Bus). Não depende de `MatchEngine` diretamente — só consome o contrato de evento.

---

## Persistence

**Responsabilidade**: Save/load entre partidas (nunca durante — NFR-08). Serializa/desserializa um snapshot auto-suficiente (NFR-09) contendo `Temporada`, `Competições`, `Classificação`, `EstatísticaJogador/Clube`, `Elencos`, `TeamIdentity`, `Escalações`. **Nunca** serializa `MatchState`/`BallState`/`PlayerStates` (entidades transientes). Formato: JSON versionado (`schemaVersion`) via `System.Text.Json` (ADR-003).

**Entradas**: Estado agregado de `Season`, `Competition System` e `Stats` no momento do save; arquivo de save no load.

**Saídas**: Arquivo de save no disco local; ao carregar, reconstrói exatamente o estado anterior de `Season`/`Competition System`/`Stats`.

**Dependências**: `Core`, `Season`, `Competition System`, `Stats` (para ler o que precisa persistir). **Nunca** depende de `MatchEngine`.

---

## Presentation (Text e TwoD)

**Responsabilidade**: Renderizar a partida (assistida) e telas de fluxo (Draft, Team Setup, Classificação etc.) em dois modos plugáveis e mutuamente independentes: **Texto** (log narrativo em console) e **2D** (visualização gráfica via MonoGame — ver ADR-002). Suporta velocidades 1x/2x/4x/8x (RF-16). Nenhum dos dois modos contém lógica de simulação — apenas leem eventos e estado read-only.

**Entradas**: Eventos publicados pela Match Engine no Event Bus; estado read-only de `Season`/`Competition System`/`Stats` para telas fora de partida.

**Saídas**: Saída visual/textual para o usuário; captura de input do usuário (substituições, ajustes táticos) que é repassado de volta como comando ao `Match Controller` — nunca como escrita direta em `MatchState`.

**Dependências**: `Core` (Event Bus, contratos de evento), `Season`, `Competition System`, `Stats` (leitura). **Nunca** referencia `MatchEngine` internamente (`MatchState`, Utility AI etc.) — só o contrato público de eventos/comandos.

---

## Debug

**Responsabilidade**: Inspecionar qualquer decisão da Utility AI (candidatos avaliados, scores, ação escolhida — RF-28) e expor o log de `EventoDePartida` de forma navegável (RF-29). Ferramenta de desenvolvimento/transparência, não afeta a simulação.

**Entradas**: Eventos e metadados de decisão publicados pela Match Engine (a Utility AI publica não só a ação escolhida, mas o conjunto de candidatos/scores avaliados, quando o modo debug está ativo).

**Saídas**: Visualização/consulta de decisões e eventos para o usuário/desenvolvedor.

**Dependências**: `Core` (Event Bus). Mesmo padrão de assinante read-only que `Rendering` e `Stats`.

---

## Relação com a documentação bruta

Os capítulos originais do GDS em `docs/raw/CAP_*.md` continuam como material de origem detalhando muitos desses sistemas (Campo — CAP_02, Passe — CAP_10, Utility AI — CAP_20, Roadmap — CAP_41, etc.), a serem consultados pelo `project-planner`/`sprint-planner` ao detalhar tarefas atômicas de cada sistema.
