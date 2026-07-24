# Iteration 2 — Season + Draft System

> Sprint: 2 | Duração: 2 semanas | Dependências: Sprint 1 (Core, DataLoader, World)

## Objetivo

Implementar o ciclo de vida da **Temporada** (Season) e o **Draft global obrigatório** que inicia cada temporada. A Temporada gerencia os estados do jogo (`draft_pendente → em_andamento → encerrada`), a seed mestre que garante determinismo, e as instâncias de `ClubeParticipante`. O Draft System percorre cada slot posicional de cada clube, sorteia 5 candidatos do pool global, coleta a escolha (do usuário — stub de input — ou da IA aleatória), e produz elencos de exatamente 20 jogadores por clube, sem duplicação. Ao final, o elenco está pronto para a Sprint 3 (Team Setup).

## Requisitos Cobertos

- **RFs:** RF-01 (nova temporada — preparação), RF-02 (formação permanente — vinculação ao Draft), RF-03 (Draft global), RF-09 (pool do Draft), RF-10 (sorteio de 5 candidatos por slot), RF-11 (escolha do usuário), RF-12 (escolha da IA), RF-13 (fechamento do Draft)
- **RNs:** RN-10 (Draft obrigatório), RN-11 (elenco imutável após Draft), RN-14 (Draft global e simultâneo), RN-15 (5 candidatos por slot, sem vantagem informacional), RN-16 (IA escolhe aleatoriamente), RN-17 (elenco de 20 jogadores), RN-18 (formação permanente desde antes do Draft), RN-19 (zero duplicação entre elencos), RN-29 (RandomEngine central), RN-30 (determinismo)
- **NFRs:** NFR-04 (reprodutibilidade via seed), NFR-05 (log de escolhas para reconstrução narrativa), NFR-06 (modular — Season e Draft desacoplados), NFR-07 (documentação agnóstica)

## Tarefas

### 1 — Entidade Temporada (Season) com máquina de estados
- **User Story:** Como **sistema**, quero que a Temporada tenha um ciclo de vida bem definido (`draft_pendente → em_andamento → encerrada`) e uma seed mestre, para que o fluxo do jogo seja ordenado e determinístico.
- **Critérios de Aceite:**
  - [x] `Season` é criada com uma seed uint64 (mestre) e estado inicial `draft_pendente`
  - [x] `Season` avança para `em_andamento` somente quando o Draft é concluído
  - [x] `Season` avança para `encerrada` somente quando todas as competições terminam
  - [x] Tentativa de transição de estado inválida lança exceção ou retorna `Result.Failure`
  - [x] `Season` expõe `SeasonId`, `Seed`, `Estado`, `DataDeCriacao`
  - [x] Nenhum estado permite pular para `encerrada` sem passar por `em_andamento`
- **Arquivos envolvidos:** `Season/Season.cs`, `Season/SeasonState.cs`, `Season/ISeason.cs`
- **Esforço:** **P** (pequeno — entidade simples, 3 estados)

---

### 2 — Entidade ClubeParticipante
- **User Story:** Como **sistema**, quero que cada clube na temporada tenha uma instância (`ClubeParticipante`) que carregue o `Clube` do World, um `Elenco` vazio (a ser preenchido no Draft), a `Formacao` escolhida, e referências futuras para `TeamIdentity` e `Escalacao`, para que a temporada possa rastrear o estado de cada participante.
- **Critérios de Aceite:**
  - [x] `ClubeParticipante` referencia o `Clube` do World (imutável)
  - [x] `ClubeParticipante` expõe `Elenco` (inicialmente vazio) que só pode ser preenchido via Draft
  - [x] `ClubeParticipante` armazena `Formacao` (escolhida antes do Draft, permanente)
  - [x] `ClubeParticipante` expõe slots futuros para `TeamIdentity` e `Escalacao` (nullable até serem definidos na Sprint 3)
  - [x] `ClubeParticipante` tem `ClubeParticipanteId` único na temporada
- **Arquivos envolvidos:** `Season/ClubeParticipante.cs`, `Season/IClubeParticipante.cs`, `Season/ClubeParticipanteId.cs`, `Season/Formacao.cs`
- **Esforço:** **P** (pequeno — entidade composta)
- **Status:** ✅ Implementado

---

### 3 — Pool do Draft (a partir de World)
- **User Story:** Como **sistema**, quero que o pool do Draft seja composto por todos os jogadores de todos os clubes da Série A mais os clubes estrangeiros da Libertadores, para que o Draft tenha oferta global de talentos (RF-09).
- **Critérios de Aceite:**
  - [x] `DraftPool` é montado a partir de `World.Clubes` (todos os clubes participantes da temporada)
  - [x] O pool inclui jogadores dos clubes da Série A e dos clubes estrangeiros (Libertadores)
  - [x] O pool é uma lista plana de `Jogador` (sem repetição de jogador)
  - [x] Cada `Jogador` no pool preserva seu `ClubeId` original para rastreabilidade
  - [x] O pool é congelado (imutável) após montado — não pode ser alterado durante o Draft
  - [x] Jogadores são agrupáveis por posição primária para o sorteio (RF-10)
- **Arquivos envolvidos:** `Draft/DraftPool.cs`
- **Esforço:** **P** (pequeno — composição a partir de dados já carregados na Sprint 1)
- **Status:** ✅ Implementado

---

### 4 — Sorteio de 5 Candidatos por Slot Posicional
- **User Story:** Como **sistema**, quero que para cada slot posicional pendente de cada clube, o sistema sorteie exatamente 5 candidatos daquela posição a partir do pool disponível (RF-10, RN-15), usando a RandomEngine central (RN-29), para que a escolha seja justa e determinística.
- **Critérios de Aceite:**
  - [x] Dado um `ClubeParticipante` com formação definida, o sistema determina os slots posicionais pendentes (titulares + reservas)
  - [x] Para cada slot posicional, sorteia 5 `Jogador` cuja posição corresponde ao slot, do pool global
  - [x] O sorteio usa `RandomEngine` com sub-stream derivado da seed mestre + contexto `"draft_sort_{clubeId}_{slotIndex}"` (ADR-006)
  - [x] Um mesmo jogador não pode ser sorteado para dois slots diferentes (controle de disponibilidade)
  - [x] Se o pool não tiver 5 jogadores disponíveis para uma posição, o sistema lança erro (fail-fast com mensagem clara)
  - [x] O resultado do sorteio é uma tupla `(slotPosicional, Jogador[5])`
- **Arquivos envolvidos:** `Draft/DraftSorter.cs`, `Draft/IDraftSorter.cs`, `Draft/SlotSorteio.cs`, `Draft/FormacaoHelper.cs`
- **Esforço:** **M** (médio — lógica de agrupamento por posição + consumo de RandomEngine + controle de disponibilidade)
- **Status:** ✅ Implementado

---

### 5 — Escolha do Usuário (Stub de Input) e Escolha da IA
- **User Story 1:** Como **usuário (treinador)**, quero escolher 1 entre os 5 candidatos apresentados para cada slot do meu clube (RF-11), para montar meu elenco com minhas preferências.
- **User Story 2:** Como **sistema**, quero que a IA dos demais clubes escolha aleatoriamente 1 entre os 5 candidatos (RF-12, RN-16), para que o Draft seja rápido e sem viés.
- **Critérios de Aceite:**
- [x] Para o clube do usuário, o sistema expõe um seletor que recebe um índice (0-4) indicando qual dos 5 candidatos foi escolhido
- [x] Para clubes da IA, o sistema escolhe aleatoriamente via `RandomEngine` com sub-stream `"draft_ia_choice_{clubeId}_{slotIndex}"`
- [x] A escolha da IA é puramente aleatória — não consulta atributos, posição, overall ou qualquer outro dado do jogador (RN-16)
- [x] Após a escolha, o jogador selecionado é removido do pool disponível (não pode ser sorteado por outro clube — RN-19)
- [x] O sistema registra a escolha (jogador escolhido, rejeitados, timestamp) para debug/replay
- **Arquivos envolvidos:** `Draft/DraftChoiceHandler.cs`, `Draft/IDraftChoiceHandler.cs`, `Draft/IUserInputStub.cs`
- **Esforço:** **M** (médio — stub de input + IA aleatória + remoção do pool + registro)

---

### 6 — Fechamento do Draft e Produção do Elenco
- **User Story:** Como **sistema**, quero que o Draft termine quando todos os clubes tiverem exatamente 20 jogadores em seus elencos (11 posições titulares + 9 reservas, compatíveis com a formação — RF-13, RN-17), para que a temporada possa prosseguir.
- **Critérios de Aceite:**
  - [x] O Draft itera sobre todos os `ClubeParticipante` em rodadas de slots posicionais (ordem: primeiro titulares, depois reservas)
  - [x] Ao final, cada `ClubeParticipante.Elenco` tem exatamente 20 `Jogador`
  - [x] A distribuição de jogadores por posição no elenco é compatível com a formação do clube (RN-18)
  - [x] Nenhum `Jogador` aparece em mais de um elenco (RN-19) — verificação ao final
  - [x] O `Elenco` é congelado (imutável) após o Draft — não pode mais ser alterado (RN-11)
  - [x] `Season` transiciona de `draft_pendente` para `em_andamento` após o fechamento
- **Arquivos envolvidos:** `Draft/DraftOrchestrator.cs`, `Draft/IDraftOrchestrator.cs`, `Season/Elenco.cs`
- **Esforço:** **G** (grande — orquestração com múltiplos clubes, iteração por slot, validação final, transição de estado)

> ⚠️ **Tarefa com esforço Grande → subdividida em:**
> - 6a — Lógica de iteração por slot (titulares primeiro, depois reservas) para todos os clubes
> - 6b — Montagem do `Elenco` (20 jogadores congelados)
> - 6c — Validação final (tamanho, compatibilidade com formação, zero duplicação) + transição de estado da Season

---

### 7 — Restrição de Formação Permanente (Vinculada ao Draft)
- **User Story:** Como **sistema**, quero garantir que a formação escolhida antes do Draft seja permanente durante toda a temporada (RF-02, RN-18), para que o Draft e a escalação respeitem o formato tático escolhido.
- **Critérios de Aceite:**
- [x] A `Formacao` é definida no `ClubeParticipante` antes do início do Draft
- [x] O Draft só é executado se `ClubeParticipante.Formacao` estiver definida
- [x] O Draft gera os slots posicionais a partir da formação (número de zagueiros, laterais, meias, atacantes, etc.)
- [x] Após o início da temporada, qualquer tentativa de alterar `Formacao` é rejeitada (Formacao é `readonly record struct` + sem setter em ClubeParticipante)
- [x] O sistema valida que os 20 jogadores do elenco preenchem corretamente os slots da formação
- **Arquivos envolvidos:** `Season/FormacaoValidator.cs`, `Season/IFormacaoValidator.cs`
- **Esforço:** **M** (médio — validação de compatibilidade entre formação e elenco)

---

### 8 — Histórico de Escolhas do Draft (Replay / Debug)
- **User Story:** Como **sistema**, quero que cada escolha do Draft seja registrada em um histórico imutável (RF-28 estrutural, RN-29, RN-30), para que seja possível reproduzir, auditar e debugar o Draft dado o mesmo seed.
- **Critérios de Aceite:**
  - [x] `DraftLog` registra, para cada escolha: `(clube, slot, candidatos[5], escolhido, timestamp)`
  - [x] O log é reproduzível deterministicamente: mesmo seed + mesmas entradas → mesmas escolhas
  - [x] O log é acessível para debug e inspeção (RF-28)
  - [x] A partir do log + seed, é possível reconstruir a sequência completa do Draft
  - [x] O log é imutável após o término do Draft
- **Arquivos envolvidos:** `Draft/DraftLog.cs`, `Draft/DraftLogEntry.cs`
- **Esforço:** **P** (pequeno — estrutura de log imutável, consumo de RandomEngine já modelado)

---

### 9 — Testes: Determinismo do Draft
- **User Story:** Como **desenvolvedor**, quero que o Draft seja testado com xUnit para garantir que o mesmo seed + mesmas entradas produza elencos idênticos (RN-30, NFR-04, ADR-008).
- **Critérios de Aceite:**
  - [x] Teste: dado seed X, executar Draft completo duas vezes → elencos de todos os clubes são idênticos em ambas execuções
  - [x] Teste: alterar seed → elencos diferentes (garantia de que seed afeta resultado)
  - [x] Teste: para a IA, escolhas são aleatórias e consistentes com o seed (não enviesadas)
  - [x] Teste: elenco final de cada clube tem exatamente 20 jogadores
  - [x] Teste: nenhum jogador aparece em dois elencos (zero duplicação)
  - [x] Teste: pool esgotado para uma posição lança erro (fail-fast)
- **Arquivos envolvidos:** `Tests/Draft/DraftDeterminismTests.cs`, `Tests/Draft/DraftPoolTests.cs`, `Tests/Draft/DraftElencoTests.cs`
- **Esforço:** **M** (médio — múltiplos testes, fixtures de dados, seed parametrizável)

---

### 10 — Testes: Ciclo de Vida da Temporada
- **User Story:** Como **desenvolvedor**, quero que o ciclo de vida da Season seja testado para garantir que as transições de estado ocorrem apenas quando apropriado.
- **Critérios de Aceite:**
  - [x] Teste: Season inicia em `draft_pendente`
  - [x] Teste: Season vai para `em_andamento` após Draft concluído
  - [x] Teste: tentativa de iniciar Draft sem formação definida no ClubeParticipante é rejeitada
  - [x] Teste: tentativa de criar segunda temporada com mesmo seed é permitida (rejogabilidade — RF-01)
  - [x] Teste: estado `encerrada` só é atingido após sinalização externa (será implementado na Sprint 8)
- **Arquivos envolvidos:** `Tests/Season/SeasonStateTests.cs`
- **Esforço:** **P** (pequeno — testes de máquina de estados)

---

## Resumo de Esforço

| Tarefa | Nome | Esforço |
|--------|------|---------|
| 1 | Entidade Temporada (Season) | P |
| 2 | Entidade ClubeParticipante | P |
| 3 | Pool do Draft | P |
| 4 | Sorteio de 5 Candidatos | M |
| 5 | Escolha Usuário + IA | M |
| 6 | Fechamento do Draft e Elenco | G |
| 7 | Restrição Formação Permanente | M |
| 8 | Histórico de Escolhas (Replay/Debug) | P |
| 9 | Testes: Determinismo do Draft | M | ✅ |
| 10 | Testes: Ciclo de Vida Season | P | ✅ |

**Total: 10 tarefas** | **Pequenas: 5** | **Médias: 4** | **Grande: 1** (subdividida em 3 partes)

## Ordem de Implementação Recomendada

```
Tarefa 1 (Season) ──► Tarefa 2 (ClubeParticipante) ──► Tarefa 3 (Pool)
         │                                                     │
         └────────────── Tarefa 7 (Formação) ◄─────────────────┘
                              │
                              ▼
                    Tarefa 4 (Sorteio) ──► Tarefa 5 (Escolha) ──► Tarefa 6 (Fechamento)
                                                                       │
                                                                       ▼
                                                              Tarefa 8 (Histórico)
                                                                       │
                                                                       ▼
                                                         Tarefa 9 + 10 (Testes)
```

## Caminho Crítico

**Tarefa 4 (Sorteio de 5 Candidatos) → Tarefa 5 (Escolha) → Tarefa 6 (Fechamento do Draft)** — estas três tarefas formam o núcleo do Draft e devem ser implementadas e testadas em sequência. Um problema no sorteio propaga para a escolha e para o fechamento. A Tarefa 6 (Grande) é o ponto de maior risco de prazo.

## Riscos

| Risco | Impacto | Mitigação |
|-------|---------|-----------|
| Pool insuficiente para posições específicas (ex.: goleiros) bloqueia o Draft | Alto | Fail-fast claro na Tarefa 4; dados de exemplo devem ter pool balanceado |
| Complexidade de orquestração (múltiplos clubes, slots em paralelo conceitual) | Médio | Tarefa 6 subdividida em 3 partes; testes incrementais |
| Determinismo quebrado por ordem de iteração não determinística | Alto | Iteração sempre ordenada por `ClubeParticipanteId` + índice de slot; `RandomEngine` com sub-streams fixos |
| Stub de input do usuário muito simples não escala para o fluxo real da Sprint 10 | Baixo | Stub mínimo (índice 0-4); interface `IUserInput` permite substituição futura |

## Definição de Pronto (DoD) para Sprint 2

- [x] Todas as 10 tarefas implementadas e testadas
- [ ] Draft global simulável ponta-a-ponta em modo headless
- [x] Mesmo seed + mesmas entradas → elencos idênticos (testado)
- [x] Elencos de 20 jogadores sem duplicação entre clubes
- [x] Formação permanente validada do início ao fim
- [x] Histórico de escolhas registrado e acessível
- [x] `Season` transiciona corretamente entre estados
- [ ] `dotnet test` verde para todos os testes da sprint
- [x] Log de escolhas do Draft reproduzível deterministicamente
