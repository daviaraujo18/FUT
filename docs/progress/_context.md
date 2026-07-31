# _context.md — Progress

> Gerado em: 2026-07-23 | Atualizado em: 2026-07-31 | Fontes: implementation_plan.md, iteration_1.md, iteration_2.md, iteration_3.md, iteration_4.md, iteration_5.md | Palavras: ~800
> Atualizar quando: sprint concluída, novo iteration_N.md, mudança no implementation_plan.md

## O que esta pasta contém

Plano de implementação macro (11 sprints, 6 épicos, Gantt) e detalhamento de cada sprint concluída. `implementation_plan.md` é a visão mestra do projeto inteiro; `iteration_N.md` contém user stories, critérios de aceite, tarefas e status de cada sprint individual.

## Pontos-chave para agentes

### implementation_plan.md
- **11 sprints** em 6 épicos, stack C#/.NET 8, Event Bus in-process (ADR-007), RandomEngine central (ADR-006), persistência JSON versionado (ADR-003), testes xUnit com replay deterministico (ADR-008).
- **Sprint 11** desbloqueada (ADR-002 resolvido: MonoGame).
- Matriz de rastreabilidade RF/RN/NFR x Sprints completa (433 linhas).

### iteration_3.md (Sprint 3 — Team Setup: Formação + Escalação + TeamIdentity)
- **Sprint 3 concluída**: Formacao enriquecida, Escalacao, TeamIdentity, MatchSetupRequest, validações de pré-partida, IA de auto-setup.
- **Fechamento de rastreabilidade (2026-07-31):** `bug_report_iteration_3_bug_finder_v5.md` (0 bugs novos, regressão final) foi commitado e referenciado em `iteration_3.md` — nunca havia sido registrado formalmente até agora. Confirma que as 9 falhas pré-existentes (3 `TeamIdentity` equality + 6 `Draft` pool/overlap) são a mesma origem que ainda aparece no `dotnet test` completo da Sprint 5 — débito nunca corrigido desde a Sprint 3, atravessando as Sprints 4 e 5 sem dono formal (ver débito consolidado na Sprint 5 abaixo).

### iteration_4.md (Sprint 4 — Match Engine Core: MatchState + Tick Loop + Rules Básicas)
- **Sprint 4 concluída e mergeada em main**: todas as 8 tarefas implementadas e testadas, incluindo a **Tarefa 8** (subdividida em 8a-8i — MatchState/BallState/PlayerState/Clock, EventoDePartida/MatchResult, Perception, Movement/Ball Engine, Rules básico, MatchController/Tick Loop, encapsulamento público, determinismo, placeholder decision).
- Produz `IMatchEngine`/`MatchEngineService` como fachada pública; `MatchState` e demais tipos internos comprovadamente `internal` via teste de reflexão (8g).
- `dotnet test` verde para a suíte da Sprint 4 (195/195 em `tests/MatchEngine/`); 9 falhas pré-existentes em `tests/Season/`/`tests/Draft/` (Sprints 2/3) fora do escopo, sinalizadas para tratamento posterior.
- 4 rodadas de bug-finder na Sprint 4 corrigiram 18+6+3+4 = 31 bugs (críticos/altos/médios).

### iteration_5.md (Sprint 5 — Match Engine AI: Utility AI + Probability Engine + Rules Completas)
- **Sprint 5: Concluída com débitos técnicos declarados para Sprint 6** — não tratar como "Concluída" simples. `UtilityAIDecisionSystem` substitui `PlaceholderDecisionSystem`; `ProbabilityEngine` resolve sucesso/falha via `IRandomEngine`; Rules Engine completa (faltas, cartões, impedimento, escanteios/laterais/tiros de meta, pênaltis); `KnockoutRulesHandler` (prorrogação + pênaltis + morte súbita); `FatigueSystem` (fadiga intra-partida sem recuperação); metadados de debug (RF-28/29, RN-05) propagados end-to-end.
- **DoD fechado formalmente em 2026-07-31 pelo CTO**: checklist estava 100% desmarcado apesar do corpo do documento afirmar "Concluída"; cada item foi reavaliado contra código e Bug Finder Rounds 2-5. **11/12 itens `[x]`; 1 item `[ ]`** — "`dotnet test` verde para todos os testes da Sprint 5" — não cumprido literalmente (20 falhas no `dotnet test` completo), mas justificado como não-bloqueante: nenhuma das 20 é regressão nova; 11 são débito genuíno da Sprint 5 (calibração), 9 são débito arrastado desde Sprint 2/3.
- **Débito técnico registrado para Sprint 6** (consolidado pelo CTO):
  1. Calibração de probabilidade — `FoulDetector`/`OffsideDetector`/`PenaltyResolver` (11 testes falhando). Débito genuíno da Sprint 5: Rules Engine estruturalmente completa e correta (sem regressões em 4 rodadas de Bug Finder), mas valores/faixas de probabilidade não convergem com os testes estatísticos.
  2. Falhas pré-existentes — Draft (6 testes) + TeamIdentity/Season (3 testes). **Não é débito da Sprint 5** — arrastado desde Sprint 2/3 (aging debt), confirmado em `bug_report_iteration_3_bug_finder_v2.md` a `v5.md`, nunca corrigido, atravessou Sprints 4 e 5 sem dono formal. Causa raiz do grupo TeamIdentity conhecida (record struct com `IReadOnlyDictionary` sem igualdade por valor); grupo Draft ainda não diagnosticado em detalhe.
  3. Limpeza de código morto — `PenaltyResolver.DetectarArea` (não chamado por nenhum caminho) e parâmetro `atacaDireita` inerte em `ExecutarCobranca` (achados informativos do Bug Finder Round 5, sem impacto funcional).
- **Nota de governança:** a Sprint 5 foi commitada diretamente em `main` sem branch/PR próprio, diferente do padrão das Sprints 1-4. Tratada como **exceção documentada** — não é algo a corrigir retroativamente, apenas registrar.
- **4 rodadas de Bug Finder concluídas**: Round 2 (1 crítico — RF-18 escanteio/tiro de meta invertidos — + 1 médio — RN-05 `fatores_dominantes` fixo); Round 3 (1 crítico — `FoulDetector.EstaNaArea` ignorava troca de lado no 2º tempo — + 1 médio — `CardSystem.AplicarCartao` mesma causa raiz); Round 4 (1 alto — `FoulDetector.DetectarFalta`, instância remanescente da mesma classe de bug); Round 5 (verificação final, nenhum bug novo, 2 achados informativos → item 3 do débito acima).

## Estado atual

- ✅ **Sprint 1 (Foundation)** — Concluída (Core + DataLoader + World)
- ✅ **Sprint 2 (Season + Draft)** — Concluída (todas as 10 tarefas implementadas, bugs corrigidos)
- ✅ **Sprint 3 (Team Setup)** — Concluída; rastreabilidade fechada com `bug_report_iteration_3_bug_finder_v5.md` (0 bugs novos)
- ✅ **Sprint 4 (Match Engine Core)** — Concluída e mergeada em main (8 tarefas, incluindo Tarefa 8a-8i)
- ✅ **Sprint 5 (Match Engine AI)** — **Concluída com débitos técnicos declarados para Sprint 6** (DoD fechado 11/12 `[x]`, 1 item `[ ]` justificado); commitada diretamente em main (exceção de governança documentada)
- ⬜ **Sprint 6** — Próxima: calibração de probabilidade (`FoulDetector`/`OffsideDetector`/`PenaltyResolver`) + correção do débito arrastado Draft/TeamIdentity (Sprint 2/3) + limpeza de código morto (`PenaltyResolver.DetectarArea`, parâmetro `atacaDireita`) + módulo Debug (RF-28/29)
- ✅ **ADR-002 resolvido**: MonoGame escolhido como motor 2D. Sprint 11 desbloqueada.

## Referências para aprofundamento

- Para **plano macro completo (todas sprints, épicos, Gantt)** → `docs/progress/implementation_plan.md`
- Para **detalhe da Sprint 1 (Foundation)** → `docs/progress/iteration_1.md`
- Para **detalhe da Sprint 2 (Season + Draft)** → `docs/progress/iteration_2.md`
- Para **detalhe da Sprint 3 (Team Setup)** → `docs/progress/iteration_3.md`
- Para **detalhe da Sprint 4 (Match Engine Core)** → `docs/progress/iteration_4.md`
- Para **detalhe da Sprint 5 (Match Engine AI) e débito técnico completo** → `docs/progress/iteration_5.md`
- Para **especificação de requisitos (RF/RN/NFR)** → `docs/inception/specification.md`
- Para **modelo de domínio** → `docs/analysis/full_domain_model.md`
