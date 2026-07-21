# Integration — Fut Simulator

> **Status: DETALHADO pelo agente `cto` em 2026-07-21.** Complementa `systems.md` (o que cada módulo faz) com como eles se comunicam. Base: ADR-006 (RandomEngine), ADR-007 (Event Bus), ADR-003 (Persistence).

## Princípios de integração (herdados de RN/NFRs)

- **RN-06** — Somente a Match Engine muta o `MatchState`. Outros sistemas leem, nunca escrevem. Estruturalmente: `MatchState` é um tipo privado do projeto `MatchEngine`; nenhum outro projeto tem acesso a uma referência mutável dele.
- **RN-29** — Todo consumo de aleatoriedade passa pelo `RandomEngine` central; nenhum módulo instancia gerador próprio.
- **NFR-06/07** — Camadas (Presentation, Persistence, DataLoader) devem ser trocáveis sem tocar a Match Engine. Garantido pela direção única de dependência (ver `architecture.md` seção 6): Presentation/Stats/Debug dependem de contratos publicados pela Match Engine; a Match Engine nunca depende deles.

## Mecanismo de comunicação: Event Bus in-process (ADR-007)

- Barramento síncrono, in-memory, sem infraestrutura externa (não é fila/broker de rede — desnecessário para processo único local).
- A Match Engine é a **única publicadora** de `EventoDePartida` durante uma partida.
- `Rendering` (Texto/2D), `Stats` e `Debug` são **assinantes read-only**. Nenhum assinante pode escrever de volta no `MatchState`.
- Em partida **não-assistida** (headless), simplesmente não há assinante de `Rendering` registrado — a Match Engine roda idêntica, só sem consumidor visual (reforça RN-07/08: mesma engine, renderização opcional).
- Ordem de publicação dos eventos dentro de um tick é determinística (parte do contrato de determinismo de RN-30): dado mesmo `matchSeed` + mesmas entradas, a sequência de eventos publicados é idêntica em qualquer execução.
- Comandos do usuário durante partida assistida (substituição, ajuste tático) fluem no sentido inverso: `Presentation` → um **contrato de comando** consumido pelo `Match Controller` no próximo tick válido — nunca uma escrita direta em `MatchState` (preserva RN-06/RN-26: user nunca altera `MatchState` diretamente, só via mecanismos permitidos).

## Fluxos-chave

### 1. Boot
`DataLoader` → `World` (materializa Clube/Jogador/Estádio/CompetitionConfig) → `Season` (cria `Temporada` com seed mestre, estado `draft_pendente`).

### 2. Draft
`Season` aciona `Draft System` → consulta pool em `World` → para cada slot posicional, `Draft System` pede um sub-stream ao `RandomEngine` (derivado do seed mestre + identificador do slot/clube) para sortear 5 candidatos → resolve escolha (usuário via `Presentation`, ou IA aleatória também via `RandomEngine`) → `Draft System` devolve `Elenco` de 20 jogadores para `Season` materializar no `ClubeParticipante`.

### 3. Preparação de partida
`Season` fornece `Escalação` + `TeamIdentity` de ambos os `ClubeParticipante`s (validadas contra `Formação` — RN-27/28) → `Competition System` fornece `KnockoutRules` se a partida pertence a um `Confronto` de mata-mata → `Match Controller` (dentro de `MatchEngine`) recebe esse pacote e um `matchSeed` derivado do `RandomEngine` para instanciar o `MatchState` inicial.

### 4. Tick da partida
Loop interno da `MatchEngine`: Perception → Utility AI (avalia candidatos, escolhe ação) → Probability Engine (resolve sucesso/falha via `RandomEngine`) → Movement/Ball/Rules atualizam `MatchState` → eventos relevantes do tick são publicados no Event Bus → `Rendering` (se houver assinante), `Stats` e `Debug` consomem de forma independente e paralela entre si (mas sempre depois da mutação, nunca antes).

### 5. Fim de partida
`MatchEngine` finaliza `MatchState`, publica evento de apito final com placar consolidado → `Stats` recalcula `Classificação`/`EstatísticaJogador`/`EstatísticaClube`/`SeasonRecords` a partir do log completo → `Competition System` atualiza `Fase`/`Confronto` (ex.: avança para próxima fase se mata-kata resolvido) → `Season` fica pronta para permitir novo save.

### 6. Save/Load
`Persistence` lê o estado agregado de `Season` + `Competition System` + `Stats` (nunca de `MatchEngine`) e serializa em JSON versionado (ADR-003). Só pode ocorrer **entre partidas** — nunca com uma partida em andamento (`MatchState` não existe fora do escopo de execução de uma partida, então é estruturalmente impossível serializá-lo por engano: ele não é alcançável a partir do grafo de objetos que `Persistence` conhece).

## Contratos entre sistemas

Todos os contratos abaixo são interfaces/tipos imutáveis definidos no projeto `Core` (ou em um projeto de contratos compartilhado, a avaliar em detalhe pelo `project-planner`), nunca implementações concretas vazadas entre módulos:

- **`IRandomEngine`** — único ponto de acesso a aleatoriedade; método de derivação de sub-stream por contexto (ADR-006).
- **`IEventBus`** — publish/subscribe síncrono de `EventoDePartida` e eventos de decisão de debug (ADR-007).
- **Contrato Match Engine ↔ Season**: `MatchSetupRequest` (Escalação + TeamIdentity de ambos os clubes, matchSeed, KnockoutRules opcional) → `MatchResult` (placar, log de eventos, motivo de encerramento).
- **Contrato Match Engine ↔ Presentation**: apenas via `IEventBus` (assinatura) na direção Match Engine → Presentation; e um `IMatchCommand` (substituição, ajuste tático) na direção Presentation → Match Controller, aceito apenas em janelas de tick válidas.
- **Contrato Data Layer ↔ Draft System**: `DataLoader`/`World` expõem um pool consultável e imutável de `Jogador`es elegíveis; `Draft System` nunca modifica esse pool, apenas marca jogadores como alocados dentro do escopo da própria `Temporada` (RN-19).
- **Contrato Competition System ↔ Match Engine**: `CompetitionConfig`/`KnockoutRules` são passados como dados declarativos de entrada no `MatchSetupRequest` — a Match Engine os interpreta genericamente, nunca contém `if (competição == "Copa do Brasil")` hardcoded (RN-20/21).
- **Contrato Stats ↔ tudo**: `Stats` só tem um contrato de entrada — o stream de `EventoDePartida` via `IEventBus`. Não existe um contrato de "escrita" para `Stats`; toda estatística é sempre recomputável do zero a partir do log, o que também serve como verificação de integridade (RN-09).

A materialização exata desses contratos em C# (nomes de interface, assinatura de método) é detalhe de implementação a ser resolvido pelo `project-planner`/`sprint-planner`/`code-specialist`, respeitando a direção de dependência e os limites de mutação estabelecidos aqui.
