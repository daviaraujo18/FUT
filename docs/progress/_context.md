# _context.md — Progress

> Gerado em: 2026-07-23 | Atualizado em: 2026-07-31 | Fontes: implementation_plan.md, iteration_1.md, iteration_2.md, iteration_5.md | Palavras: ~460
> Atualizar quando: sprint concluída, novo iteration_N.md, mudança no implementation_plan.md

## O que esta pasta contém

Plano de implementação macro (11 sprints, 6 épicos, Gantt) e detalhamento de cada sprint concluída. `implementation_plan.md` é a visão mestra do projeto inteiro; `iteration_N.md` contém user stories, critérios de aceite, tarefas e status de cada sprint individual.

## Pontos-chave para agentes

### implementation_plan.md
- **11 sprints** em 6 épicos, stack C#/.NET 8, Event Bus in-process (ADR-007), RandomEngine central (ADR-006), persistência JSON versionado (ADR-003), testes xUnit com replay deterministico (ADR-008).
- **Sprint 2 status**: atualizado de `Planejada` para **Concluída** (2026-07-23).
- **Sprint 11** desbloqueada (ADR-002 resolvido: MonoGame).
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

### iteration_5.md (Sprint 5 — Match Engine AI: Utility AI + Probability Engine + Rules Completas)

- **Sprint 5 COMPLETA**: 13 tarefas (5.1–5.13) implementadas — `UtilityAIDecisionSystem` substitui `PlaceholderDecisionSystem`; `ProbabilityEngine` resolve sucesso/falha de toda ação via `IRandomEngine`; Rules Engine completa (faltas, cartões, impedimento, escanteios/laterais/tiros de meta, pênaltis); `KnockoutRulesHandler` (prorrogação + disputa de pênaltis + morte súbita); `FatigueSystem` (fadiga intra-partida sem recuperação); metadados de debug (RF-28/29, RN-05) propagados end-to-end.
- **Cobertura de requisitos**: RF-17 a RF-19; RN-01 a RN-08, RN-12, RN-13, RN-29, RN-30; NFR-04, NFR-05.
- **4 rodadas de Bug Finder concluídas** nesta sprint:
  - Round 2: 1 crítico corrigido (RF-18 — escanteio/tiro de meta invertidos) + 1 médio (RN-05 — `fatores_dominantes` fixo).
  - Round 3: 1 crítico corrigido (`FoulDetector.EstaNaArea` ignorava troca de lado no 2º tempo) + 1 médio (`CardSystem.AplicarCartao`, mesma causa raiz).
  - Round 4: 1 alto corrigido (`FoulDetector.DetectarFalta`, instância remanescente da mesma classe de bug de lado fixo).
  - Round 5 (verificação final): nenhum bug novo; 2 achados informativos em `PenaltyResolver` (`DetectarArea` código morto; parâmetro `atacaDireita` inerte em `ExecutarCobranca`) — **registrados como dívida técnica para limpeza na Sprint 6**, decisão do CTO (ver iteration_5.md, seção "Bug Finder Round 5").
- **Testes**: `dotnet test` = **777/797 passando** (20 falhas = baseline pré-existente disclosed: Draft ×6, Season/TeamIdentity ×3, OffsideDetector ×3, FoulAndCard ×5, PenaltyResolver ×3 — calibração de probabilidade adiada para Sprint 6). Sem regressões novas em nenhuma rodada.

## Estado atual

- ✅ **Sprint 1 (Foundation)** — Concluída (Core + DataLoader + World)
- ✅ **Sprint 2 (Season + Draft)** — Concluída (todas as 10 tarefas implementadas, bugs corrigidos)
- ✅ **Sprint 5 (Match Engine AI)** — **Concluída** (Utility AI + Probability Engine + Rules completas + KnockoutRules + Fadiga; 4 rodadas de Bug Finder, 3 bugs corrigidos, 2 achados informativos registrados como debt para Sprint 6)
- ⬜ **Sprint 6** — Próxima: calibração de probabilidade (`FoulDetector`/`OffsideDetector`/`PenaltyResolver`) + limpeza de debt (`PenaltyResolver.DetectarArea`, parâmetro `atacaDireita`) + módulo Debug (RF-28/29)
- ✅ **ADR-002 resolvido**: MonoGame escolhido como motor 2D. Sprint 11 desbloqueada.
- ✅ **implementation_plan.md**: tabela "Status das Sprints" corrigida nesta sessão — Sprints 3, 4 e 5 estavam com status defasado (`Planejada`) apesar de implementadas e documentadas em `iteration_3.md`/`iteration_4.md`/`iteration_5.md`; atualizadas para `Concluída`. ADR-002 resolvido (MonoGame).

## Referências para aprofundamento

- Para **plano macro completo (todas sprints, épicos, Gantt)** → `docs/progress/implementation_plan.md`
- Para **detalhe da Sprint 1 (Foundation)** → `docs/progress/iteration_1.md`
- Para **detalhe da Sprint 2 (Season + Draft)** → `docs/progress/iteration_2.md`
- Para **detalhe da Sprint 5 (Match Engine AI)** → `docs/progress/iteration_5.md`
- Para **especificação de requisitos (RF/RN/NFR)** → `docs/inception/specification.md`
- Para **modelo de domínio** → `docs/analysis/full_domain_model.md`
