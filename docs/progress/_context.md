# Progress — Contexto

## Estado atual do AI Workflow

- **Fase concluída**: Brainstorm (2026-07-21) + Summarizer (2026-07-21).
- **Fase pendente**: CTO para decisões de stack técnica e ADRs; em seguida, project-planner e sprint-planner.

## O que foi produzido no Brainstorm

### Inception (especificação do produto)
- `docs/inception/vision.md` — visão consolidada, papel do usuário (treinador), scopo do MVP, public-alvo, roadmap oficial (7 marcos), fora de escopo.
- `docs/inception/specification.md` — 29 RF (ciclo de temporada, Draft, simulação, persistência, dados, debug), 30 RN invioláveis (Match Engine única, determinismo, elenco imutável, Draft global, competições, dados externos, papel do usuário), 11 NFR de performance/determinismo/modularidade/persistência/extensibilidade.

### Analysis (modelo de domínio)
- `docs/analysis/full_domain_model.md` — 5 blocos (Mundo estático, Temporada, Competição, Simulação, Resultado), cadeia de composição (Clube → ClubeParticipante → Elenco → Escalação → TeamIdentity → Match Engine), ciclo de vida completo, invariantes de domínio, notas sobre transientes (MatchState não é persistido).

### Architecture (esqueletos)
- `docs/architecture/architecture.md`, `decisions.md`, `systems.md`, `integration.md` — estrutura aguardando CTO para preencher decisions (ADRs) e detalhes técnicos.

### Governance (regras de coordenação)
- `docs/governance/rules/` — 6 arquivos **já preenchidos**: `agent-boundaries.md` (matriz de responsabilidades), `agent-governance.md` (princípios permanentes), `agent-system.md` (3 agentes: CTO/Builder/Supervisor), `chat-discipline.md` (3 chats separados), `mode-control.md` (Pro/Fast control), `operating-system.md` (5 operating modes, cognitive loop, memory hierarchy).

### Technical (regras de código)
- `docs/technical/rules/language-rules.md` — **já preenchido** com regras de idioma e nomenclatura.

### Glossary
- `docs/glossary.md` — definições oficiais de termos de domínio (Temporada, Draft, ClubeParticipante, Elenco, Formação, Escalação, TeamIdentity, Match Engine, etc.).

### Raw (histórico preservado)
- `docs/raw/CAP_*.md` — 42 arquivos com material bruto original (GDS), preservado como referência histórica, fora do fluxo oficial do AI Workflow.

## Decisões-chave travadas no Brainstorm

- Fut Simulator é um **simulador de temporada** (single-player offline). Partida é unidade, não objetivo.
- Papel do usuário: **treinador apenas**. Sem mercado, finanças, contratações, evolução de jogadores.
- Toda temporada começa com **Draft global obrigatório**. Elenco fixo (20 jogadores) até fim da temporada.
- **Formação escolhida antes do Draft é permanente** durante a temporada.
- **Match Engine única** — partida assistida e não assistida rodam a mesma engine, só muda renderização.
- Dados carregados de **arquivos externos** (JSON/CSV). Agnóstico de licenciamento.
- **Determinismo total**: mesma seed + mesmas entradas → mesma sequência de eventos.
- Fadiga existe **intra-partida apenas**. Atributos estáticos na temporada.
- NFRs: rodada ≤5s, temporada ≤3min (sem renderização).
- Save/load **entre partidas apenas**. MatchState não é persistido.

## Próximos passos do workflow (ordem recomendada)

1. ✅ **`summarizer`** (concluído 2026-07-21) — gerou `_context.md` para `docs/governance/`, `docs/inception/`, `docs/analysis/` (compressão de contexto por pasta, ≤800 palavras cada).

2. **`cto`** — sessão dedicada de arquitetura para decidir stack técnica (backend: Node/Python/Go, BD relacional/não-relacional, frontend: React/Vue/CLI), registrar ADRs em `docs/architecture/decisions.md`, detalhar `systems.md` (arquitetura modular) e `integration.md` (camadas).

3. **`project-planner`** — a partir da especificação + arquitetura decidida, montar `implementation_plan.md` com todas as sprints do MVP (7 marcos do roadmap oficial: DB, Draft, Team Setup, Match Engine, Competition System, Full Season Simulation, Statistics).

4. **`sprint-planner`** — detalhar a primeira sprint (e.g., "Database & Data Loading") em tarefas atômicas com user stories e critérios de aceite.

5. **`code-specialist`** — implementação.

## Notas sobre governança

- Estrutura multi-agente: **CTO** (pensa/arquitetura), **Builder** (constrói/código), **Supervisor** (supervisiona/review).
- Cada agente opera em **chat dedicado**, **nunca mistura roles**.
- **Pro mode** para arquitetura/design, **Fast mode** para implementação repetitiva.
- **Specification.md é fonte de verdade**: documentação governa código.
- **Cognitive loop obrigatório**: entender intent → checar spec → validar arquitetura → avaliar governance → decidir modo → responder.

## Referências para aprofundamento

- Para **especificação completa** → `docs/inception/specification.md`
- Para **modelo de domínio** → `docs/analysis/full_domain_model.md`
- Para **regras de governança** → `docs/governance/rules/`
- Para **roadmap do MVP** → `docs/inception/vision.md` (seção 7)
