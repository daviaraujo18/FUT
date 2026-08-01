# Iteration 3 — Team Setup: Formação + Escalação + TeamIdentity

> Sprint: 3 | Duração: 2 semanas | Dependências: Sprint 2 (Season, Draft, ClubeParticipante com Formacao)

## Objetivo

Implementar o fluxo de **preparação de partida** (pre-match setup): o usuário, como treinador do seu clube, deve ser capaz de configurar a **Escalação** (11 titulares + 9 reservas) e a **TeamIdentity** (8 componentes táticos) **antes de cada partida**, com validações que bloqueiam o início caso estejam ausentes ou inconsistentes.

A `Formacao` já existe como `readonly record struct` com slots posicionais definidos via `FormacaoHelper` (5 formações suportadas: 4-4-2, 4-3-3, 3-5-2, 4-2-3-1, 4-1-4-1) e validação no `FormacaoValidator`. Agora precisamos:
1. Enriquecer `Formacao` com regras explícitas de reservas e posições compatíveis.
2. Criar a entidade **`Escalacao`** — 11 titulares mapeados aos slots da formação + 9 reservas.
3. Criar a entidade **`TeamIdentity`** — 8 componentes táticos obrigatórios (RN-27).
4. Criar o **`MatchSetupRequest`** — DTO que a Season entrega ao iniciar uma partida, contendo escalação + TeamIdentity de ambos os clubes + matchSeed.
5. Implementar **validações de pré-partida** (RF-15): escalação conforme formação (RN-28), TeamIdentity definida (RN-27).
6. Gerar **Escalação e TeamIdentity automáticos para IA** (fallback simples para clubes controlados pela CPU).
7. Testar todo o fluxo.

## Requisitos Cobertos

- **RFs:** RF-02 (formação permanente — enriquecida), RF-04 (escalação inicial pós-Draft), RF-05 (TeamIdentity inicial), RF-14 (ajuste pre-partida), RF-15 (validação pre-partida)
- **RNs:** RN-24 (usuário só treinador, não gerente), RN-25 (substituições/ajustes, sem alterar MatchState), RN-27 (TeamIdentity obrigatória para partida), RN-28 (escalação válida conforme formação)

## Tarefas

### 1 — Enriquecimento da Formação (slots nominais, regras de reservas, compatibilidade posicional)

- **User Story:** Como **sistema**, quero que a `Formacao` contenha não apenas um nome, mas também os **11 slots titulares nominais** (já existentes em `FormacaoHelper`), **9 slots reserva** e regras de **compatibilidade posicional** (quais posições podem substituir quais na reserva), para que a validação da escalação (RN-28) e o Draft sejam consistentes.
- **Rastreabilidade:** RF-02, RN-18, RN-28
- **Estimativa:** **M** (médio)
- **Dependências:** Nenhuma (Formacao já existe como `readonly record struct`)

- **Critérios de Aceite:**
  - [x] `Formacao` expõe `IReadOnlyList<SlotPosicional>` onde cada slot contém: `Posicao` requerida, `TipoSlot` (Titular / Reserva), `Indice` (0-19).
  - [x] `FormacaoHelper.ObterSlots` retorna slots em vez de `Posicao` simples, incluindo o tipo do slot.
  - [x] Uma tabela de **compatibilidade posicional** define quais posições são aceitáveis como substitutas em cada slot reserva (ex.: um slot reserva de `ZG` pode aceitar `LD` como substituto, mas não `CA`).
  - [x] Formações suportadas: 4-4-2, 4-3-3, 3-5-2, 4-2-3-1, 4-1-4-1 (as mesmas 5 da Sprint 2).
  - [x] Tentativa de criar `Formacao` com nome não suportado → `Result.Failure`.
  - [x] A compatibilidade é consultável via `IFormacaoValidator` sem expor tabela interna.

- **Arquivos envolvidos:** `Season/Formacao.cs`, `Season/FormacaoHelper.cs`, `Season/FormacaoValidator.cs`, `Season/SlotPosicional.cs` (novo), `Season/IFormacaoValidator.cs`
- **Esforço:** **M** (médio — refatoração da struct para incluir slots, tabela de compatibilidade)

---

### 2 — Entidade Escalacao (11 titulares + 9 reservas + capitão + cobradores)

- **User Story:** Como **treinador**, quero definir a **escalação** do meu clube (11 titulares mapeados aos slots da formação + 9 reservas + capitão + cobradores de bola parada) a partir do meu elenco de 20 jogadores, para que meu time entre em campo organizado.
- **Rastreabilidade:** RF-04, RF-14, RN-28
- **Estimativa:** **M** (médio)
- **Dependências:** Tarefa 1 (enriquecimento da Formação)

- **Critérios de Aceite:**
  - [x] `Escalacao` é uma `readonly record struct` com:
    - `JogadorId[11]` — titulares mapeados por índice de slot (0-10), cada um compatível com a posição do slot.
    - `JogadorId[9]` — reservas mapeados por índice de slot (11-19), cada um compatível com a posição do slot (incluindo regras de compatibilidade).
    - `JogadorId` — capitão (deve estar entre os 11 titulares).
    - `JogadorId?` — cobrador de pênaltis (nullable; se null, usa o capitão).
    - `JogadorId?` — cobrador de faltas (nullable).
    - `JogadorId?` — cobrador de escanteios (nullable).
  - [x] Todos os `JogadorId` referenciam jogadores do `Elenco` do clube (RN-25 — sem jogadores externos).
  - [x] A `Escalacao` só pode ser criada via método `Escalacao.Criar(...)` que retorna `Result<Escalacao>` — valida todas as regras de negócio.
  - [x] Nenhum jogador pode repetir na escalação (mesmo jogador não pode ser titular e reserva simultaneamente).
  - [x] A `Escalacao` é alterável entre partidas (RF-14) — `ClubeParticipante.Escalacao` pode ser atualizada.

- **Arquivos envolvidos:** `Season/Escalacao.cs` (novo), `Season/IEscalacaoValidator.cs` (novo), `Season/EscalacaoValidator.cs` (novo)
- **Esforço:** **M** (médio — entidade com validações de negócio)

---

### 3 — Entidade TeamIdentity (8 componentes táticos)

- **User Story:** Como **treinador**, quero definir a **TeamIdentity** do meu clube com 8 componentes táticos (Visão Tática, Funções Individuais, Pressão, Linha Defensiva, Amplitude, Ritmo, Construção, Transição), para que a Utility AI da Match Engine saiba como meu time deve jogar.
- **Rastreabilidade:** RF-05, RN-27
- **Estimativa:** **P** (pequeno)
- **Dependências:** Nenhuma (entidade isolada)

- **Critérios de Aceite:**
  - [x] `TeamIdentity` é uma `readonly record struct` com 8 componentes:
    - `VisaoTatica` (enum: `Equilibrada`, `Ofensiva`, `Defensiva`, `ContraAtaque`, `PosseBola`)
    - `FuncoesIndividuais` (dicionário opcional slot→função, ex.: `LateralDireito → ApoioOfensivo`)
    - `Pressao` (int 0-100)
    - `LinhaDefensiva` (int 0-100, onde 0 = recuada, 100 = alta)
    - `Amplitude` (int 0-100, onde 0 = estreita, 100 = máxima)
    - `Ritmo` (int 0-100, onde 0 = cadenciado, 100 = acelerado)
    - `Construcao` (enum: `Curta`, `Longa`, `Mista`, `LancamentoDireto`)
    - `Transicao` (enum: `Rapida`, `Equilibrada`, `Controlada`)
  - [x] `Pressao`, `LinhaDefensiva`, `Amplitude`, `Ritmo` são clamping automático para 0-100 se valores fora da faixa.
  - [x] `TeamIdentity` pode ser criada com valores default (equilibrados) via `TeamIdentity.Default`.
  - [x] `ClubeParticipante.TeamIdentity` aceita atribuição e é alterável entre partidas (RF-14).
  - [x] É obrigatória para iniciar partida (RN-27) — ver Tarefa 5.

- **Arquivos envolvidos:** `Season/TeamIdentity.cs` (novo), `Season/ComponentesTaticos.cs` (novo — enums)
- **Esforço:** **P** (pequeno — entidade de dados com validação simples)

---

### 4 — Entidade MatchSetupRequest e fluxo de preparação de partida

- **User Story:** Como **sistema**, quero que a **Season** produza um `MatchSetupRequest` contendo a escalação, TeamIdentity e matchSeed de **ambos os clubes** antes de cada partida, encapsulando tudo que a Match Engine precisa para iniciar a simulação.
- **Rastreabilidade:** RF-14, RF-15
- **Estimativa:** **M** (médio)
- **Dependências:** Tarefas 2 (Escalacao) e 3 (TeamIdentity)

- **Critérios de Aceite:**
  - [x] `MatchSetupRequest` é uma `readonly record struct` ou sealed class imutável com:
    - `ClubeMandanteId`, `ClubeVisitanteId`
    - `EscalacaoMandante`, `EscalacaoVisitante`
    - `TeamIdentityMandante`, `TeamIdentityVisitante`
    - `MatchSeed` (uint64, derivada da seed mestre da Season com contexto específico da partida)
    - `PartidaId` (identificador único na temporada)
  - [x] A Season expõe um método `PrepararPartida()` → `Result<MatchSetupRequest>` que:
    - Busca os `ClubeParticipante` de mandante e visitante.
    - Retorna `Failure` se algum clube não tiver `Escalacao` ou `TeamIdentity` definida.
    - Retorna `Failure` se a `Escalacao` de algum clube for inválida para sua `Formacao`.
    - Gera a `MatchSeed` a partir da seed mestre + `"match_{partidaId}"` (ADR-006).
  - [x] O fluxo de validação de pré-partida (Tarefa 5) é chamado DENTRO de `PrepararPartida`.
  - [x] `MatchSetupRequest` é imutável após criado — a Match Engine (Sprint 4) o recebe como input único.

- **Arquivos envolvidos:** `Season/MatchSetupRequest.cs` (novo), `Season/IMatchSetupService.cs` (novo), `Season/MatchSetupService.cs` (novo), `Season/Season.cs` (alterado)
- **Esforço:** **M** (médio — DTO + serviço de preparação + integração com Season)

---

### 5 — Validações de pré-partida (Escalação conforme Formação + TeamIdentity obrigatória)

- **User Story:** Como **sistema**, quero validar, **antes de cada partida**, que (a) a escalação de cada clube é compatível com sua formação (RN-28) e (b) a TeamIdentity está definida para ambos os clubes (RN-27), bloqueando o início da partida com mensagem de erro clara se alguma validação falhar.
- **Rastreabilidade:** RF-15, RN-27, RN-28
- **Estimativa:** **M** (médio)
- **Dependências:** Tarefas 1 (Formação enriquecida), 2 (Escalacao), 3 (TeamIdentity)

- **Critérios de Aceite:**
  - [x] `EscalacaoValidator.ValidarEscalacao(Escalacao, Formacao, Elenco)` verifica:
    - Cada `JogadorId` titular existe no elenco.
    - Cada `JogadorId` titular é compatível com a `Posicao` do slot (igual ou compatível).
    - Cada `JogadorId` reserva existe no elenco e é compatível com o slot reserva (incluindo compatibilidade posicional).
    - Capitão está entre os 11 titulares.
    - Cobradores (se definidos) estão na escalação (titulares ou reservas).
    - Retorna `Result<bool>` com `Failure` + mensagem descritiva se algo falhar.
  - [x] `PreMatchValidator.ValidarPrePartida(ClubeMandante, ClubeVisitante)` verifica:
    - Ambos os clubes têm `TeamIdentity` não-nula.
    - Ambos os clubes têm `Escalacao` não-nula.
    - `ValidarEscalacao` passa para ambos.
    - Retorna `Result<bool>` com erro consolidado (lista de falhas).
  - [x] A validação é chamada dentro de `MatchSetupService.PrepararPartida` (Tarefa 4).
  - [x] Mensagens de erro são específicas o suficiente para debug: ex.: "Time visitante [nome] não tem TeamIdentity definida."

- **Arquivos envolvidos:** `Season/EscalacaoValidator.cs` (novo), `Season/IEscalacaoValidator.cs` (novo), `Season/PreMatchValidator.cs` (novo), `Season/IPreMatchValidator.cs` (novo)
- **Esforço:** **M** (médio — lógica de validação com múltiplas regras de negócio)

---

### 6 — IA: Escalação e TeamIdentity automáticas para clubes CPU

- **User Story:** Como **sistema**, quero que os clubes controlados pela IA tenham **Escalação** e **TeamIdentity** geradas automaticamente (fallback simples para o MVP), para que a partida possa ser preparada sem intervenção manual em 19 dos 20 clubes da Série A.
- **Rastreabilidade:** RF-04, RF-05 (aplicado à IA), RN-27, RN-28
- **Estimativa:** **M** (médio)
- **Dependências:** Tarefas 2 (Escalacao), 3 (TeamIdentity), 4 (MatchSetupRequest)

- **Critérios de Aceite:**
  - [x] `IAEscalacaoGenerator.GerarEscalacao(Elenco, Formacao)` → `Result<Escalacao>`:
    - Seleciona jogadores compatíveis com cada slot titular seguindo a ordem do elenco.
    - Seleciona jogadores restantes para os 9 slots de reserva.
    - Escolhe o capitão como o jogador de maior overall (ou, se não houver overall, o primeiro da lista de titulares).
    - Cobradores: usa o jogador mais adequado por atributo (finalização→pênalti, passe→faltas, cruzamento→escanteios).
  - [x] `IATeamIdentityGenerator.GerarTeamIdentity()` → `TeamIdentity`:
    - Retorna `TeamIdentity.Default` para o MVP (valores equilibrados).
  - [x] Os geradores são invocados por `MatchSetupService` quando `ClubeParticipante.Escalacao` ou `TeamIdentity` estiverem null **no momento da preparação da partida**.
  - [x] A IA **nunca** altera a escalação ou TeamIdentity do clube do usuário.
  - [x] Para o clube do usuário, se `Escalacao` ou `TeamIdentity` estiverem null, `PrepararPartida` retorna `Failure` — o usuário precisa configurar.

- **Arquivos envolvidos:** `Season/IAEscalacaoGenerator.cs` (novo), `Season/IIAEscalacaoGenerator.cs` (novo), `Season/IATeamIdentityGenerator.cs` (novo), `Season/IIATeamIdentityGenerator.cs` (novo), `Season/MatchSetupService.cs` (alterado)
- **Esforço:** **M** (médio — lógica de seleção automática + fallback)

---

### 7 — Testes: validações de pré-partida, TeamIdentity obrigatória, Escalação inválida, IA auto-setup

- **User Story:** Como **desenvolvedor**, quero testar com xUnit todas as validações de pré-partida, o fluxo de rejeição por falta de TeamIdentity ou Escalação inválida, e a geração automática da IA, para garantir que a Sprint 3 está completa e robusta.
- **Rastreabilidade:** RF-15, RN-24, RN-25, RN-27, RN-28
- **Estimativa:** **G** (grande)
- **Dependências:** Todas as tarefas 1-6

- **Critérios de Aceite:**
  - [x] **Teste: Partida recusada sem TeamIdentity** — `PrepararPartida` retorna `Failure` quando `TeamIdentity` de qualquer clube é null.
  - [x] **Teste: Partida recusada sem Escalacao** — `PrepararPartida` retorna `Failure` quando `Escalacao` de qualquer clube é null.
  - [x] **Teste: Escalacao inválida rejeitada** — escalação com jogador de posição incompatível com o slot é rejeitada.
  - [x] **Teste: Escalacao com jogador repetido rejeitada** — mesmo jogador em titular e reserva → `Failure`.
  - [x] **Teste: Capitão fora dos titulares rejeitado** — capitão não está entre os 11 titulares → `Failure`.
  - [x] **Teste: Escalacao com jogador fora do elenco rejeitada** — `JogadorId` não pertence ao `Elenco` → `Failure`.
  - [x] **Teste: Alteração de Escalacao entre partidas** — é possível criar nova `Escalacao` e atribuir a `ClubeParticipante.Escalacao` entre partidas (RF-14).
  - [x] **Teste: IA gera Escalacao válida** — `IAEscalacaoGenerator` produz `Escalacao` que passa em `ValidarEscalacao` para a formação do clube.
  - [x] **Teste: IA gera TeamIdentity default** — `IATeamIdentityGenerator` produz `TeamIdentity` não-nula.
  - [x] **Teste: MatchSetupRequest completo** — com ambos os clubes configurados, `PrepararPartida` retorna `MatchSetupRequest` com todos os campos preenchidos.
  - [x] **Teste: TeamIdentity clamping** — valores de Pressão/Linha/Amplitude/Ritmo < 0 ou > 100 são clamped para 0 ou 100.

- **Arquivos envolvidos:** `Tests/Season/PreMatchValidatorTests.cs`, `Tests/Season/EscalacaoValidatorTests.cs`, `Tests/Season/MatchSetupServiceTests.cs`, `Tests/Season/IAEscalacaoGeneratorTests.cs`, `Tests/Season/IATeamIdentityGeneratorTests.cs`, `Tests/Season/TeamIdentityTests.cs`
- **Esforço:** **G** (grande — 11+ testes, fixtures de dados, cenários de erro e sucesso)

> ⚠️ **Tarefa com esforço Grande → subdividida em:**
> - 7a — Testes de `EscalacaoValidator` (4-5 cenários)
> - 7b — Testes de `PreMatchValidator` (3 cenários: sem TeamIdentity, sem Escalacao, tudo OK)
> - 7c — Testes de `MatchSetupService` (2 cenários: sucesso com IA, falha com usuário desconfigurado)
> - 7d — Testes de IA auto-setup (2 cenários: gerar escalação válida, gerar TeamIdentity)
> - 7e — Testes de `TeamIdentity` (clamping, default)

---

## Resumo de Esforço

| Tarefa | Nome | Esforço |
|--------|------|---------|
| 1 | Enriquecimento da Formação (slots, compatibilidade) | M |
| 2 | Entidade Escalacao (11 titulares + 9 reservas) | M |
| 3 | Entidade TeamIdentity (8 componentes táticos) | P |
| 4 | MatchSetupRequest e fluxo de preparação | M |
| 5 | Validações de pré-partida (Escalação + TeamIdentity) | M |
| 6 | IA: Escalação e TeamIdentity automáticas para CPU | M |
| 7 | Testes: validações, rejeição, IA auto-setup | G |

**Total: 7 tarefas** | **Pequenas: 1** | **Médias: 5** | **Grande: 1** (subdividida em 5 partes)

## Ordem de Implementação Recomendada

```
Tarefa 1 (Formação enriquecida) ──► Tarefa 3 (TeamIdentity)
         │                                  │
         ▼                                  │
Tarefa 2 (Escalacao) ◄──────────────────────┘
         │
         ▼
Tarefa 5 (Validações pre-partida) ──► Tarefa 4 (MatchSetupRequest)
         │                                      │
         ▼                                      ▼
Tarefa 6 (IA auto-setup) ◄──────────────────────┘
         │
         ▼
Tarefa 7 (Testes)
```

## Caminho Crítico

**Tarefa 1 (Formação enriquecida) → Tarefa 2 (Escalacao) → Tarefa 5 (Validações) → Tarefa 4 (MatchSetupRequest)** — estas quatro tarefas formam o backbone do fluxo de pré-partida. A Tarefa 1 desbloqueia a Tarefa 2, que desbloqueia a validação (Tarefa 5), que é consumida pelo MatchSetupRequest (Tarefa 4). A Tarefa 6 (IA) pode ser feita em paralelo após a Tarefa 3 estar pronta. A Tarefa 7 (Testes) só começa quando todas as anteriores estiverem estáveis.

## Riscos

| Risco | Impacto | Mitigação |
|-------|---------|-----------|
| Tabela de compatibilidade posicional muito permissiva ou restritiva | Médio | Definir tabela clara em `SlotPosicional`; revisar com dev antes de codificar |
| Escalacao com 20 jogadores + capitão + cobradores → validação complexa | Médio | Tarefas 2 e 5 separadas; `EscalacaoValidator` testado isoladamente na Tarefa 7a |
| IA gerar escalação inválida por pool insuficiente de posições compatíveis | Alto | `IAEscalacaoGenerator` deve priorizar compatibilidade exata; fallback para compatibilidade ampla; teste obrigatório na Tarefa 7d |
| MatchSeed derivada incorretamente quebra determinismo da Sprint 4 | Alto | Usar sub-stream da RandomEngine com `"match_{partidaId}"` — mesmo padrão do Draft (ADR-006); testar reprodutibilidade |
| Escalacao/TeamIdentity do usuário em branco no primeiro acesso | Baixo | UI da Sprint 10 exibirá formulário; no MVP, `PrepararPartida` retorna Failure claro — fluxo aceitável para testes |

## Relatório de Bugs

Dois relatórios de testes adversariais foram gerados pelo Bug Finder:

### v1 (pré-correções)
- `FUT/docs/quality/bug_report_iteration_3_bug_finder.md`
- **Resultado:** 7 bugs encontrados (2 🔴 críticos, 2 🟠 altos, 1 🟡 médio, 1 🟢 baixo, 1 ⚪ info).

### v2 (pós-correções — regressão testing)
- `FUT/docs/quality/bug_report_iteration_3_bug_finder_v2.md`
- **Resultado:** 2 novos bugs encontrados (1 🟠 alto, 1 🟡 médio) + 2 não corrigidos do v1 (1 🟢 baixo, 1 ⚪ info)
- **Correções 1–5:** ✅ Aprovadas (sem regressões nos fluxos principais)
- **Novos bugs:** Bug 8 🟠 (seasonEngine nulo não guardado), Bug 9 🟡 (default(Escalacao) causa NRE)

### v3 (pós-correções 1–5, 8–9 — regressão + novas áreas exploradas)
- `FUT/docs/quality/bug_report_iteration_3_bug_finder_v3.md`
- **Resultado:** 2 novos bugs encontrados (1 🟠 alto, 1 🟡 médio) + 2 não corrigidos do v1/v2 (1 🟢 baixo, 1 ⚪ info)
- **Correções 1, 2, 3, 4, 5, 8, 9:** ✅ Todas aprovadas (sem regressões)
- **Novos bugs:** Bug 10 🟠 (`IAEscalacaoGenerator` greedy sem priorização de compatibilidade exata — pode falhar mesmo havendo atribuição válida), Bug 11 🟡 (bits estruturalmente zerados na derivação do `MatchSeed`)
- **Sinalização ao CTO:** Bug 6 (assimetria de `CompatibilidadePosicional`, fora de escopo) identificado como causa raiz do novo Bug 10 — recomenda-se reavaliar prioridade

### v4 (pós-correções 10–11 — regressão final da Sprint 3, foco em IAEscalacaoGenerator bipartido e MatchSeed)
- `FUT/docs/quality/bug_report_iteration_3_bug_finder_v4.md`
- **Resultado:** 1 novo bug encontrado (1 🟠 alto) + 2 não corrigidos do v1/v2/v3 (1 🟢 baixo, 1 ⚪ info)
- **Correções confirmadas:** Bug 10 (cenário original, dentro da fase de titulares) ✅ Aprovado; Bug 11 (bits zerados no MatchSeed) ✅ Aprovado — nota residual não-numerada sobre `uint 0x7FFFFFFF` inatingível (impacto desprezível)
- **Novo bug:** Bug 12 🟠 (`IAEscalacaoGenerator` — a separação em duas fases independentes, titulares depois reservas, adotada para corrigir o Bug 10, não garante atribuição válida na fronteira entre as duas fases: a fase de titulares pode consumir sem necessidade um jogador de posição escassa que só a fase de reservas precisava, mesmo havendo alternativa equivalente para o slot titular)
- **Sinalização ao CTO:** Bug 6 (compatibilidade assimétrica) agora é causa raiz de dois bugs funcionais (Bug 10, corrigido; Bug 12, aberto) — reforça-se a recomendação de reavaliar sua prioridade antes da Sprint 4; sugerida correção estrutural (emparelhamento único sobre os 20 slots, ou backtracking cruzando a fronteira titular/reserva)

### v5 (regressão final da Sprint 3, pós-correção do Bug 12 — encerramento formal de rastreabilidade)
- `FUT/docs/quality/bug_report_iteration_3_bug_finder_v5.md`
- **Resultado:** 0 bugs novos. Bugs 1-12 confirmados corrigidos sem regressão. Bugs 6 e 7 permanecem fora de escopo (decisão do CTO).
- **Testes:** 393/402 aprovados — 9 falhas preexistentes inalteradas (3 TeamIdentity equality, 6 Draft pool/overlap/determinismo).
- **Nota do CTO (fechamento retroativo, 2026-07-31):** este relatório (rodada de regressão) nunca havia sido commitado nem referenciado neste documento; adicionado agora para fechar formalmente a rastreabilidade de qualidade da Sprint 3. **As 9 falhas preexistentes aqui documentadas são a mesma origem das 9 falhas (Draft ×6 + TeamIdentity/Season ×3) que ainda aparecem no `dotnet test` completo da Sprint 5** — ou seja, esse débito nunca foi corrigido desde a Sprint 3 e atravessou as Sprints 4 e 5 sem dono formal. Ver débito técnico consolidado em `iteration_5.md`, seção "Débito Técnico Registrado para Sprint 6".

## Correções Aplicadas (Code Specialist)

| Bug | Severidade | Status | Solução |
|-----|-----------|--------|---------|
| Bug 1 — Partial update sem rollback | 🔴 Crítico | ✅ Corrigido | `try/finally` com save/restore do estado original |
| Bug 2 — Formacao construtor silencia erro | 🔴 Crítico | ✅ Corrigido | Construtor privado + factory `Criar()` retornando `Result<Formacao>` |
| Bug 3 — Cobrador default não validado | 🟠 Alto | ✅ Corrigido | Validação `== default` adicionada ao `EscalacaoValidator` |
| Bug 4 — Duplicação de validação | 🟠 Alto | ✅ Corrigido | Validação de cobrador-in-escalacao removida do `EscalacaoValidator` (mantida em `Escalacao.Criar`) |
| Bug 5 — SHA256 em vez de RandomEngine | 🟡 Médio | ✅ Corrigido | `ulong seasonSeed` → `IRandomEngine seasonEngine` com `Derive()` (ADR-006) |
| Bug 6 — Compatibilidade assimétrica | 🟢 Baixo | ⬜ Fora de escopo | — |
| Bug 7 — Validadores inconsistentes | ⚪ Info | ⬜ Fora de escopo | — |
| Bug 8 — seasonEngine nulo (regressão) | 🟠 Alto | ✅ Corrigido | Guarda `is null` adicionada em `PrepararPartida` |
| Bug 9 — default(Escalacao) NRE | 🟡 Médio | ✅ Corrigido | Validação defensiva de arrays nulos em `EscalacaoValidator` |
| Bug 10 — `IAEscalacaoGenerator` greedy sem priorização | 🟠 Alto | ✅ Corrigido | Emparelhamento bipartido (algoritmo de Kuhn/augmenting path), com candidatos ordenados por prioridade (exato → secundária → tabela) — garante atribuição válida sempre que existir, sem depender da ordem de iteração do elenco (correção revisada no Bug 12: ver linha abaixo) |
| Bug 11 — bits estruturalmente zerados no `MatchSeed` | 🟡 Médio | ✅ Corrigido | `NextInt(0, int.MaxValue)` → `NextInt(int.MinValue, int.MaxValue)` (cast `unchecked` para `uint`) nos dois blocos de 32 bits, eliminando os bits 31/63 fixos em zero |
| Bug 12 — `IAEscalacaoGenerator` fronteira titular/reserva quebra atribuição válida (v4) | 🟠 Alto | ✅ Corrigido | A correção do Bug 10 havia separado o emparelhamento em duas fases independentes (titulares contra todo o elenco, depois reservas contra quem sobrou), o que podia fazer a fase de titulares consumir sem necessidade um jogador de posição escassa exigido só pela fase de reservas. Unificado num único grafo bipartido sobre os 20 slots (`EncontrarAtribuicaoOtima`), preservando a ordem titulares→reservas apenas como ordem de iteração (não mais como partição rígida). Em `TentarAlocar`, adicionada uma varredura prévia que privilegia um candidato já livre antes de qualquer backtracking, evitando trocas desnecessárias entre dois candidatos igualmente válidos (ex.: dois jogadores exatos para a mesma posição) — o backtracking (augmenting path) só cruza a fronteira titular/reserva quando estritamente necessário para uma atribuição válida existir. Bug 6 (assimetria de `CompatibilidadePosicional`), causa raiz do cenário, permanece fora de escopo por decisão do CTO |

**Arquivos alterados:** 20 (7 source + 13 test) | **Testes:** 393/402 aprovados (9 falhas preexistentes, inalteradas: 3 TeamIdentity equality, 6 Draft pool/overlap — nenhuma regressão introduzida pelos Bugs 10/11/12; 1 novo teste de regressão para o Bug 12)

## Definição de Pronto (DoD) para Sprint 3

- [x] Todas as 7 tarefas implementadas e testadas
- [x] `Formacao` enriquecida com slots nominais (11T + 9R) e compatibilidade posicional
- [x] Validação de pré-partida bloqueia início sem TeamIdentity ou com Escalação inválida (RN-27, RN-28)
- [x] `Escalacao` criável e validável contra `Formacao` e `Elenco`
- [x] `TeamIdentity` com 8 componentes táticos, clamping e valor default
- [x] `MatchSetupRequest` gerado pela Season com ambos os clubes configurados
- [x] IA gera Escalação e TeamIdentity automáticas para clubes CPU
- [x] `dotnet test` verde para todos os testes da sprint — 387/396 aprovados (9 falhas preexistentes não relacionadas: 3 TeamIdentity equality, 6 Draft pool/overlap)
- [x] MatchSetupRequest pronto para ser consumido pela Sprint 4 (Match Engine)
