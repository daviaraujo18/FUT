# _context.md — Progress

> Gerado em: 2026-07-23 | Fontes: implementation_plan.md, iteration_1.md, iteration_2.md | Palavras: ~387
> Atualizar quando: sprint concluída, novo iteration_N.md, mudança no implementation_plan.md

## O que esta pasta contém

Plano de implementação macro (11 sprints, 6 épicos, Gantt) e detalhamento de cada sprint concluída. `implementation_plan.md` é a visão mestra do projeto inteiro; `iteration_N.md` contém user stories, critérios de aceite, tarefas e status de cada sprint individual.

## Pontos-chave para agentes

### implementation_plan.md
- **11 sprints** em 6 épicos, stack C#/.NET 8, Event Bus in-process (ADR-007), RandomEngine central (ADR-006), persistência JSON versionado (ADR-003), testes xUnit com replay deterministico (ADR-008).
- **Sprint 2 status**: atualizado de `Planejada` para **Concluída** (2026-07-23).
- **Sprint 11** bloqueada pelo ADR-002 (motor 2D) — não pode iniciar até decisão.
- Matriz de rastreabilidade RF/RN/NFR x Sprints completa (433 linhas).

### iteration_1.md (Sprint 1 — Foundation)
- Sprint 1 concluída: Core (RandomEngine, IEventBus, tipos-base), DataLoader (JSON parsing/validação com fail-fast), World (Clube, Jogador, Estádio, CompetitionConfig), estrutura de solution .NET 8 com 13 projetos.
- Cobertura: RF-26, RF-27, RN-23, RN-29, RN-30 (estrutural), NFR-06, NFR-07, NFR-11.

### iteration_2.md (Sprint 2 — Season + Draft System)
- **Sprint 2 COMPLETA**: todas as 10 tarefas implementadas e testadas.
- **Entidades implementadas**: Season (máquina de estados `draft_pendente → em_andamento → encerrada`), ClubeParticipante, DraftPool, DraftSorter, DraftChoiceHandler (stub user + IA aleatória), DraftOrchestrator, Elenco, FormacaoValidator, DraftLog.
- **Testes**: determinismo do Draft (seed reproduzível), ciclo de vida da Season, elenco de 20 jogadores sem duplicação.
- **Cobertura de requisitos**: RF-01 a RF-03, RF-09 a RF-13; RN-10 a RN-19, RN-29, RN-30.
- **Bugs resolvidos**: todos B1-B4 bloqueadores e 12+1 bugs do Bug Finder corrigidos.

## Estado atual

- ✅ **Sprint 1 (Foundation)** — Concluída (Core + DataLoader + World)
- ✅ **Sprint 2 (Season + Draft)** — **Concluída** (todas as 10 tarefas implementadas, bugs corrigidos)
- ⬜ **Sprint 3 (Team Setup)** — Próxima (Formação + Escalação + TeamIdentity)
- ⬜ **Stack técnica**: C#/.NET 8 decidido (ADR-001). Próximo: ADR-002 (renderização 2D) ainda pendente.
- ⬜ **Status do implementation_plan**: Sprint 2 atualizada para Concluída.

## Referências para aprofundamento

- Para **plano macro completo (todas sprints, épicos, Gantt)** → `docs/progress/implementation_plan.md`
- Para **detalhe da Sprint 1 (Foundation)** → `docs/progress/iteration_1.md`
- Para **detalhe da Sprint 2 (Season + Draft)** → `docs/progress/iteration_2.md`
- Para **especificação de requisitos (RF/RN/NFR)** → `docs/inception/specification.md`
- Para **modelo de domínio** → `docs/analysis/full_domain_model.md`
