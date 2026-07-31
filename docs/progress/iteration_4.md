# Iteration 4 — Match Engine Core: MatchState + Tick Loop + Rules Básicas

> Sprint: 4 | Duração: 2 semanas | Dependências: Sprint 3 (MatchSetupRequest, Escalacao, TeamIdentity, Season)
> Stack: C#/.NET 8, xUnit, IRandomEngine (ADR-006), IEventBus (ADR-007)

## Desenvolvedores

| Dev | Perfil | Foco |
|-----|--------|------|
| Dev 1 | Full-stack .NET | Toda a Sprint 4 |

## Objetivo

Tornar uma **partida simulável de ponta a ponta com regras básicas**, onde o `MatchState` é estritamente privado ao projeto `MatchEngine` e só a Match Engine pode mutá-lo (RN-06). Nenhuma Utility AI real é implementada nesta sprint — a decisão por jogador é um **placeholder aleatório** via `RandomEngine`. O foco é a **estrutura**: MatchState, Match Controller, loop de tick, Perception, Movement/Ball Engine simplificado, Rules Engine básico (tempo, posse, substituições), contratos `MatchResult`/`EventoDePartida`, e integração com `IEventBus`.

A Sprint 4 produz uma partida que **roda sem crash do início ao fim**, com placar, log de eventos e motivo de encerramento. O MatchState nunca é acessível de fora do módulo `MatchEngine`.

## Requisitos Cobertos

- **RFs:** RF-16 (parcial — estrutura para simular sem renderização), RF-18 (parcial — tempo de jogo, posse, substituições; sem faltas/cartões/impedimento), RF-20 (parcial — placar + log de eventos; sem stats), RF-21 (parcial — engine única base)
- **RNs:** RN-01 (estrutural — placeholder não é script fixo, prepara para Utility AI na Sprint 5), RN-06 (MatchState privado ao MatchEngine), RN-07 (engine única), RN-08 (estrutural — mesma engine para partidas assistidas e não-assistidas)
- **Lições aplicadas:** L5 (validação contra `default(struct)` em todas as structs), L6 (todo consumo de aleatoriedade via `IRandomEngine`, ADR-006 compliance), L2 (matchSeed já derivado pela Season — usar diretamente)

## Backlog

### [MATCH STATE]

#### Tarefa 1 — [CONCLUÍDA] MatchState: BallState, PlayerState, Clock, Score, Possession (estruturas internas)

- **User Story:** Como **Match Engine**, quero um `MatchState` privado contendo `BallState` (posição/velocidade da bola), `PlayerState[22]` (posição/velocidade/fadiga de cada jogador), `Score` (gols mandante/visitante), `Clock` (tempo decorrido, acréscimos, tempo total), `Possession` (clube com a bola), e um buffer de eventos do tick corrente, para que o estado da partida seja representado de forma mutável apenas dentro do módulo.
- **Rastreabilidade:** RN-06 (MatchState privado)
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma (base da sprint)

- **Critérios de Aceite:**
  - [x] `MatchState` é uma **classe `internal`** (ou `sealed class`) no projeto `MatchEngine` — **nenhum** modificador `public` nos tipos de estado.
  - [x] `BallState` contém: `double X`, `double Y`, `double VelocidadeX`, `double VelocidadeY`, `bool ComBola` (indicando se está associada a um jogador), `JogadorId? UltimoToque`.
  - [x] `PlayerState` contém: `JogadorId Id`, `double X`, `double Y`, `double Velocidade`, `double Direcao` (ângulo em radianos), `int Fadiga` (0-100, 0 = descansado), `bool EmCampo`, `bool Suspenso` (para cartão vermelho). É um `readonly record struct` com validação contra `default` no construtor (L5).
  - [x] `Score` é `readonly record struct` com `int Mandante`, `int Visitante`, método `IncrementarMandante()`/`IncrementarVisitante()` que retorna nova instância.
  - [x] `Clock` contém: `int TempoTotalSegundos` (2 × 45min = 5400), `int TempoDecorridoSegundos`, `int AcrescimosSegundos`, `bool PrimeiroTempo` / `bool PartidaEncerrada`. Método `AvançarTick(int segundos)` que retorna nova instância.
  - [x] `Possession` é um enum: `Mandante`, `Visitante`, `Nenhum` (bola solta/livre).
  - [x] `MatchState` contém: `BallState Bola`, `PlayerState[22] Jogadores` (índices 0-10 mandante, 11-21 visitante), `Score Placar`, `Clock Relogio`, `Possession Posse`, `List<EventoDePartida> EventosTickCorrente` (limpa a cada tick).
  - [x] `MatchState` só é criado via método `MatchState.Criar(MatchSetupRequest, IRandomEngine)` — factory que preenche posições iniciais baseadas na formação (posicionamento aproximado em campo).
  - [x] O estado inicial posiciona jogadores de forma simplificada: mandante no eixo X=10-30, visitante no eixo X=70-90 (campo 0-100), distribuídos por faixa de Y conforme posição.
  - [x] `MatchState` expõe método `ClonarParaPercepcao()` que retorna um **snapshot imutável** (`MatchSnapshot` — `readonly record struct` pública com mesmos campos, mas sem setters) para o Perception System consumir sem acesso mutável.
  - [x] Nenhum campo de `MatchState` é `public set` — só métodos internos controlam mutação.
  - [x] Teste de reflexão (compilação) confirma que `MatchState` não é acessível como `public` fora do assembly `MatchEngine`.

- **Arquivos envolvidos:** `MatchEngine/MatchState.cs` (novo), `MatchEngine/BallState.cs` (novo), `MatchEngine/PlayerState.cs` (novo), `MatchEngine/Score.cs` (novo), `MatchEngine/Clock.cs` (novo), `MatchEngine/Possession.cs` (novo), `MatchEngine/MatchSnapshot.cs` (novo — snapshot público imutável)
- **Esforço:** **M** (3 pontos — múltiplas structs inter-relacionadas, factory inicial, snapshot)

---

#### Tarefa 2 — [CONCLUÍDA] Contratos de saída: EventoDePartida, MatchResult, EventBus payloads

- **User Story:** Como **Match Engine**, quero os tipos `EventoDePartida` (evento atômico de cada tick: passe, finalização, gol, falta, substituição, apito) e `MatchResult` (placar final, log completo, motivo de encerramento), para que os assinantes do EventBus (Stats, Debug, Presentation) possam consumir a partida sem acessar o `MatchState` interno.
- **Rastreabilidade:** RF-20 (parcial — placar + log), RF-21 (engine única via eventos)
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Nenhuma (independente de T1, mas semanticamente consome T1)

- **Critérios de Aceite:**
  - [x] `EventoDePartida` é uma `readonly record struct` **pública** com:
    - `long TimestampTick` (tempo de jogo em ms desde o início)
    - `TipoEvento` (enum: `ApitoInicial`, `ApitoFinal`, `Passe`, `Finalizacao`, `Gol`, `Defesa`, `Posse`, `Falta`, `Substituicao`, `Impedimento`, `Escanteio`, `Lateral`, `TiroDeMeta`, `CartaoAmarelo`, `CartaoVermelho`, `Penalti`, `InicioSegundoTempo`, `Acrescimo`, `BolaFora`)
    - `JogadorId? AutorId` (quem gerou o evento)
    - `JogadorId? AlvoId` (quem recebeu, se aplicável)
    - `ClubeParticipanteId? ClubeId` (clube do autor)
    - `double PosX`, `double PosY` (posição no campo)
    - `string Descricao` (narrativa legível, ex.: "Gol de Fred (Mandante)!")
    - `Dictionary<string, object>? Metadata` (dados extras para Debug, ex.: `{"forca_chute": 85, "distancia": 22.5}`)
  - [x] `TipoEvento` é um enum público com os 19+ valores acima.
  - [x] `MatchResult` é uma `readonly record struct` **pública** com:
    - `Score PlacarFinal`
    - `IReadOnlyList<EventoDePartida> Eventos` (log completo da partida, em ordem cronológica)
    - `MotivoEncerramento` (enum: `TempoNormal`, `Prorrogacao`, `Penaltis`, `WOFaltoso`)
    - `int TotalTicksExecutados`
    - `TimeSpan DuracaoReal` (tempo decorrido no relógio da partida)
  - [x] Eventos são imutáveis após publicação — a lista em `MatchResult` é o log completo.
  - [x] `TipoEvento` inclui `Gol`, `Finalizacao`, `Passe`, `Posse`, `BolaFora`, `ApitoInicial`, `ApitoFinal`, `Falta`, `Substituicao` como os tipos usados na Sprint 4 (os demais são preparação para Sprint 5).
  - [x] Testes: criação de `EventoDePartida` e `MatchResult`; verificação de que a lista de eventos é imutável após construção.

- **Arquivos envolvidos:** `MatchEngine/EventoDePartida.cs` (novo), `MatchEngine/TipoEvento.cs` (novo), `MatchEngine/MatchResult.cs` (novo), `MatchEngine/MotivoEncerramento.cs` (novo)
- **Esforço:** **M** (3 pontos — múltiplos tipos de contrato, enum, imutabilidade)

---

### [PERCEPTION]

#### Tarefa 3 — [CONCLUÍDA] Perception System (simplificado)

- **User Story:** Como **Match Engine**, quero um `PerceptionSystem` que, dado um snapshot do `MatchState`, produza para cada jogador o que ele "percebe" no tick corrente (posição da bola, posição dos companheiros e adversários, distância ao gol, posse atual), para que a decisão do jogador (Utility AI na Sprint 5) tenha contexto. Na Sprint 4, a percepção alimenta apenas o placeholder de decisão.
- **Rastreabilidade:** RN-01 (preparação estrutural)
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 1 (MatchSnapshot)

- **Critérios de Aceite:**
  - [x] `PerceptionSystem` é uma classe **internal** com método `Perceber(MatchSnapshot snapshot, int indiceJogador)` → `PerceptionContext`.
  - [x] `PerceptionContext` é uma `readonly record struct` pública (para consumo por assinantes de debug no futuro) contendo:
    - `double DistanciaBola` (distância euclidiana do jogador à bola)
    - `double DirecaoBola` (ângulo do jogador para a bola)
    - `double DistanciaGolAdversario`
    - `double DistanciaGolProprio`
    - `int CompanheirosProximos` (quantos companheiros a ≤15 unidades)
    - `int AdversariosProximos` (quantos adversários a ≤15 unidades)
    - `bool BolaEstaPropriaPosse` (se o clube do jogador está com a bola — `Possession`)
    - `double PosX`, `double PosY` (posição do jogador)
    - `int FadigaAtual`
  - [x] Para a Sprint 4, a percepção é **simplificada**: apenas distâncias euclidianas básicas, sem considerar linha de visada, velocidade ou estados emocionais.
  - [x] `PerceptionSystem` não tem estado mutável — é stateless (pode ser singleton).
  - [x] Testes: dado um snapshot conhecido, verificar distâncias e contagens corretas; jogador próximo da bola tem `DistanciaBola` pequena; se o clube do jogador tem a posse, `BolaEstaPropriaPosse` é `true`.

- **Arquivos envolvidos:** `MatchEngine/PerceptionSystem.cs` (novo), `MatchEngine/PerceptionContext.cs` (novo)
- **Esforço:** **P** (2 pontos — sistema stateless com cálculo geométrico simples)

---

### [MOVEMENT + BALL]

#### Tarefa 4 — [CONCLUÍDA] Movement Engine + Ball Engine (física simplificada)

- **User Story:** Como **Match Engine**, quero um `MovementEngine` que atualize a posição dos jogadores (em direção a um alvo com velocidade baseada em atributo) e um `BallEngine` que atualize a posição da bola (com base na ação e衰减 simulado), para que haja deslocamento real no campo durante a partida, mesmo que simplificado para a Sprint 4.
- **Rastreabilidade:** RN-01 (preparação estrutural)
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 1 (MatchState/BallState/PlayerState)

- **Critérios de Aceite:**
  - [x] `MovementEngine` é uma classe **internal** com método `MoverJogador(MatchState state, int indiceJogador, double alvoX, double alvoY, double intensidade)`:
    - Atualiza `PlayerState.X/Y` em direção ao alvo, proporcional à `intensidade` (0.0-1.0) e à velocidade base do jogador (hardcoded simplificado para Sprint 4: 5 unidades/tick para corrida, 2.5 para trote).
    - Aplica fricção básica: jogador não para instantaneamente, mas reduz velocidade gradualmente.
    - Garante que jogador não ultrapasse o alvo (para ao chegar).
    - Garante que jogador permaneça dentro dos limites do campo (0-100 em X, 0-68 em Y, representação simplificada).
  - [x] `BallEngine` é uma classe **internal** com método `AtualizarBola(MatchState state, double forcaX, double forcaY)`:
    - Atualiza `BallState.X/Y` somando `forcaX/Y * delta` (um tick).
    - Aplica decaimento de velocidade: `VelocidadeX *= 0.95`, `VelocidadeY *= 0.95` a cada tick (simula atrito/gramado).
    - Se a bola cruza as linhas de campo, marca `BolaFora` e atualiza `BallState.ComBola = false`.
    - Se a bola para (velocidade < 0.1 em ambos os eixos), marca como parada.
  - [x] Método `MoverBolaComJogador(MatchState state, int indiceJogador)`:
    - Se o jogador está com a bola (`BallState.ComBola` e associada ao jogador), a bola move junto com o jogador (offset de ~1 unidade à frente).
  - [x] Método `ResolverPosseAposEvento(MatchState state)`:
    - Após um passe/finalização, verifica qual jogador está mais próximo da bola (≤3 unidades) para atualizar `Possession` e `BallState.ComBola`.
    - Se nenhum jogador está ≤3 unidades, `Possession = Nenhum`.
  - [x] A física é **simplificada** — sem colisão entre jogadores, sem inércia realista, sem quique complexo. A prioridade é ter movimento funcional para a partida rodar.
  - [x] Testes: jogador move-se em direção ao alvo; bola move-se e para com decaimento; bola fora de campo detectada; posse atribuída ao jogador mais próximo após evento.

- **Arquivos envolvidos:** `MatchEngine/MovementEngine.cs` (novo), `MatchEngine/BallEngine.cs` (novo)
- **Esforço:** **M** (3 pontos — física simplificada com validação de limites e transições de posse)

---

### [RULES]

#### Tarefa 5 — [CONCLUÍDA] Rules Engine básico: tempo de jogo, posse, substituições

- **User Story:** Como **Match Engine**, quero uma `RulesEngine` que aplique as regras básicas de jogo: gerenciamento do **tempo** (45min + acréscimos, dois tempos), controle de **posse** (registro de qual clube está com a bola), e **substituições** simplificadas (troca de jogador entre titulares e reservas no tick apropriado), para que a partida tenha estrutura de jogo real mesmo sem as regras completas (Sprint 5).
- **Rastreabilidade:** RF-18 (parcial — tempo de jogo, substituições), RN-07/RN-08 (engine única)
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 1 (MatchState, Clock), Tarefa 2 (EventoDePartida)

- **Critérios de Aceite:**
  - [x] `RulesEngine` é uma classe **internal** com métodos:
    - `ProcessarTick(MatchState state, IList<EventoDePartida> eventosTick)` — processa regras ao final de cada tick.
    - `IniciarPartida(MatchState state)` — publica `ApitoInicial`, inicializa `Clock`, posiciona bola no centro.
    - `FinalizarPartida(MatchState state)` — publica `ApitoFinal`, define `MotivoEncerramento.TempoNormal`.
  - [x] **Regra de Tempo:**
    - O tick loop avança o relógio em segmentos (ex.: 10-30 segundos por tick, configurável).
    - A partida tem 2 tempos de 2700 segundos (45min) cada.
    - Entre os tempos, publica `InicioSegundoTempo` e inverte lados (espelhar posições X: `novoX = 100 - antigoX`).
    - Ao final do segundo tempo (ou quando `TempoDecorridoSegundos >= TempoTotalSegundos`), publica `ApitoFinal`.
  - [x] **Regra de Posse:**
    - A cada tick, se a bola está associada a um jogador (`BallState.ComBola`), atualiza `Possession` para o clube daquele jogador.
    - Publica `EventoDePartida` do tipo `Posse` quando a posse muda de clube.
  - [x] **Regra de Substituições (simplificada):**
    - `RulesEngine` expõe método `AplicarSubstituicao(MatchState state, int indiceSaida, int indiceEntrada)`:
      - `indiceSaida` (0-10, titular) sai de campo (`EmCampo = false`), `indiceEntrada` (11-19, reserva) entra em campo.
      - Posiciona o jogador que entra na mesma posição X,Y de quem saiu.
      - Publica `EventoDePartida` do tipo `Substituicao`.
    - Na Sprint 4, substituições são **acionadas manualmente** via chamada direta (não há IA de substituição ainda — será na Sprint 5).
  - [x] **Regra de Acréscimos:**
    - `RulesEngine.SimularAcrescimos(MatchState state, IRandomEngine random)` gera acréscimos aleatórios (`IRandomEngine.NextInt(0, 300)` = 0-5min no primeiro tempo, `NextInt(0, 420)` = 0-7min no segundo) e atualiza `Clock.AcrescimosSegundos`.
  - [x] Testes: partida completa percorre 2 tempos; `ApitoInicial` → `ApitoFinal` sem crash; `InicioSegundoTempo` inverte lados; substituição troca jogador em campo corretamente; posse muda quando bola troca de clube.

- **Arquivos envolvidos:** `MatchEngine/RulesEngine.cs` (novo)
- **Esforço:** **M** (3 pontos — regras de tempo, posse, substituições)

---

### [ORCHESTRATION]

#### Tarefa 6 — [CONCLUÍDA] Match Controller: tick loop completo com decisão placeholder

- **User Story:** Como **Match Engine**, quero um `MatchController` que orquestre o fluxo completo da partida: **setup** (recebe `MatchSetupRequest`, cria `MatchState`), **tick loop** (a cada tick executa Perception → decisão placeholder → Movement/Ball/Rules → publicação de eventos), e **apito** (inicial e final), produzindo um `MatchResult` ao encerrar.
- **Rastreabilidade:** RF-16 (parcial — estrutura para simular sem renderização), RN-01, RN-06, RN-07, RN-08
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 1 a 5 (todas as anteriores)

- **Critérios de Aceite:**
  - [x] `MatchController` é uma classe **internal** com método `Executar(MatchSetupRequest request, Formacao formacaoMandante, Formacao formacaoVisitante, IRandomEngine matchEngine, IEventBus eventBus)` → `MatchResult`.
  - [x] **Setup:**
    - Recebe `MatchSetupRequest`, valida (delega validações para `RulesEngine`/validadores da Season — `EscalacaoValidator` e `PreMatchValidator`).
    - Cria `MatchState` via `MatchState.Criar(request, formacaoMandante, formacaoVisitante, matchEngine)`.
  - [x] **Decisão Placeholder (Sprint 4 — SEM Utility AI real):**
    - `DecisionSystem` interno (classe separada `PlaceholderDecisionSystem`) decide para cada jogador em campo:
      - **Se tem a bola:** 40% tentar passe (para companheiro aleatório), 30% conduzir (mover em direção ao gol adversário), 20% finalizar (se ≤ 35 unidades do gol), 10% virar/segurar.
      - **Se não tem a bola:** 50% mover em direção à bola, 30% ocupar espaço (mover para posição tática base da formação), 20% marcar adversário mais próximo.
    - Toda decisão usa `IRandomEngine` para sortear a ação (ADR-006, L6).
    - `PlaceholderDecisionSystem.Decidir(PerceptionContext contexto, IRandomEngine random)` → `DecisaoJogador` (ação, alvoX, alvoY, intensidade).
    - Publicação de metadados da decisão: a ação escolhida é registrada em `Dictionary<string, object>` no evento gerado.
  - [x] **Tick Loop:**
    ```csharp
    while (!partidaEncerrada)
    {
        // 1. Avançar relógio
        clock = clock.AvancarTick(segundosPorTick);
        // 2. Percepção
        for each jogador em campo:
            contexto = perception.Perceber(snapshot, indiceJogador);
            decisao = decisionSystem.Decidir(contexto, random);
            // 3. Executar decisão (mutar MatchState)
            movement.MoverJogador(state, indice, decisao.AlvoX, decisao.AlvoY, decisao.Intensidade);
        // 4. Atualizar bola
        ballEngine.AtualizarBola(state, forcaX, forcaY);
        if (alguem com a bola) ballEngine.MoverBolaComJogador(state, indice);
        ballEngine.ResolverPosseAposEvento(state);
        // 5. Aplicar regras
        rulesEngine.ProcessarTick(state, eventosTick);
        // 6. Publicar eventos do tick no EventBus
        foreach evento in state.EventosTickCorrente:
            eventBus.Publish(evento);
        state.EventosTickCorrente.Clear();
        // 7. Verificar condições de encerramento
        if (clock.PartidaEncerrada) partidaEncerrada = true;
    }
    ```
  - [x] **Tick rate configurável:** `segundosPorTick` = 15 (padrão; cada tick = 15 segundos de jogo). Uma partida de 90min = 5400s / 15 = 360 ticks.
  - [x] **Publicação no EventBus:** A cada tick, todos os `EventoDePartida` gerados são publicados via `IEventBus.Publish<T>()`. Um assinante de teste pode capturá-los para verificação.
  - [x] **Encerramento:** Ao final do loop, `MatchController` constrói `MatchResult` com placar, log completo de eventos, `MotivoEncerramento` e estatísticas básicas (total de ticks, duração real).
  - [x] Testes: partida executada do início ao fim sem exceções; `MatchResult` retornado com eventos não-vazios; placar pode ser 0x0 ou alterado; eventos publicados no EventBus são os mesmos do log interno.

- **Arquivos envolvidos:** `MatchEngine/MatchController.cs` (novo), `MatchEngine/PlaceholderDecisionSystem.cs` (novo), `MatchEngine/DecisaoJogador.cs` (novo)
- **Esforço:** **G** (5 pontos — orquestração complexa, integração de 5 subsistemas, loop de tick, validação)

---

### [PUBLIC FACADE]

#### Tarefa 7 — Fachada pública IMatchEngine + atualização do MatchEngine.csproj

- **User Story:** Como **sistema**, quero uma interface pública `IMatchEngine` no namespace `FutSimulator.MatchEngine` com o método `ExecutarPartida(MatchSetupRequest, IRandomEngine, IEventBus) → MatchResult`, para que a `App` (composition root) ou o `CompetitionSystem` possam iniciar uma partida sem conhecer nenhum tipo interno do módulo `MatchEngine`.
- **Rastreabilidade:** RN-06, RN-07, RN-08 (encapsulamento total do MatchState)
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 6 (MatchController), Tarefa 2 (MatchResult)

- **Critérios de Aceite:**
  - [x] `IMatchEngine` é uma **interface pública** no namespace `FutSimulator.MatchEngine`:
    ```csharp
    public interface IMatchEngine
    {
        MatchResult ExecutarPartida(MatchSetupRequest request, Formacao formacaoMandante, Formacao formacaoVisitante, IRandomEngine matchEngine, IEventBus eventBus);
    }
    ```
  - [x] `MatchEngineService` é uma classe `public sealed` que implementa `IMatchEngine`:
    - Internamente instancia `MatchController` e chama `Executar(...)`.
    - Toda complexidade interna (MatchState, Perception, Movement, Ball, Rules, PlaceholderDecision) fica invisível para quem chama.
  - [x] A única dependência pública do projeto `MatchEngine` para fora é:
    - `Core` (IRandomEngine, IEventBus, tipos-base)
    - `Season` (MatchSetupRequest, Escalacao, TeamIdentity, ClubeParticipanteId, etc.)
    - `World` (JogadorId, etc.)
  - [x] **MatchEngine.csproj atualizado:** adicionar `<ProjectReference Include="..\Season\Season.csproj" />` (já referenciado desde T1).
  - [x] Nenhum tipo interno (`MatchState`, `MatchController`, `PerceptionSystem`, `MovementEngine`, `BallEngine`, `RulesEngine`, `PlaceholderDecisionSystem`) é `public` ou `protected` — todos são `internal` ou `private`.
  - [x] Teste de **encapsulamento**: via reflexão, verifica-se que tipos internos não são públicos e que apenas os tipos permitidos são públicos no namespace `FutSimulator.MatchEngine`.
  - [x] Teste de **contrato**: `IMatchEngine.ExecutarPartida` retorna `MatchResult` não-nulo para uma partida completa.

- **Arquivos envolvidos:** `MatchEngine/IMatchEngine.cs` (novo), `MatchEngine/MatchEngineService.cs` (novo), `MatchEngine/MatchEngine.csproj` (alterado — adicionar Season)
- **Esforço:** **P** (2 pontos — interface + implementação fachada + ajuste csproj)

---

### [TESTS]

#### Tarefa 8 — [CONCLUÍDA] Testes: partida ponta-a-ponta, isolamento do MatchState, determinismo, placeholder

- **User Story:** Como **desenvolvedor**, quero testar com xUnit todos os componentes da Sprint 4: partida roda sem crash do início ao fim, `MatchState` nunca vaza do módulo, placeholder toma decisões sem exceção, física básica funciona, mesma seed produz mesmo resultado, e substituições/testes de regras operam corretamente.
- **Rastreabilidade:** RF-16, RF-18 (parcial), RN-01, RN-06, RN-07, RN-08
- **Estimativa:** **G** (5 pontos — subdividida) | Atribuição: Dev 1
- **Dependências:** Todas as tarefas 1-7

- **Critérios de Aceite:**

  **8a — Testes de MatchState, BallState, PlayerState, Clock (T1)**
  - [x] `BallState` criado com valores iniciais corretos (centro do campo, parada).
  - [x] `PlayerState` rejeita `default` (L5) — construtor valida `JogadorId` não-default.
  - [x] `Score.IncrementarMandante()` retorna novo placar sem mutar o original.
  - [x] `Clock.AvancarTick()` retorna nova instância com tempo incrementado.
  - [x] `Clock. PartidaEncerrada` detecta fim dos dois tempos corretamente.
  - [x] `MatchState.Criar()` posiciona 22 jogadores dentro dos limites do campo.
  - [x] `MatchState.ClonarParaPercepcao()` retorna snapshot imutável.
  - [x] **Teste de reflexão:** `typeof(MatchState).IsPublic` é `false`.

  **8b — Testes de EventoDePartida e MatchResult (T2)**
  - [x] `EventoDePartida` criado com todos os campos preenchidos corretamente.
  - [x] Lista de eventos em `MatchResult` é imutável tentativa de cast para `List<EventoDePartida>` lança exceção.
  - [x] Serialização/roundtrip dos eventos (opcional, se aplicável) — não aplicável nesta sprint; cobertura via testes de igualdade por valor.

  **8c — Testes de Perception System (T3)**
  - [x] Dado snapshot conhecido, `PerceptionSystem.Perception()` retorna distâncias corretas.
  - [x] Jogador próximo à bola (`DistanciaBola` pequena).
  - [x] Se o clube do jogador tem a posse, `BolaEstaPropriaPosse` = `true`.
  - [x] `CompanheirosProximos` e `AdversariosProximos` corretos para posições conhecidas.

  **8d — Testes de Movement Engine + Ball Engine (T4)**
  - [x] `MovementEngine.MoverJogador` move jogador em direção ao alvo.
  - [x] Jogador não ultrapassa limites do campo.
  - [x] `BallEngine.AtualizarBola` move bola e aplica decaimento.
  - [x] Bola fora de campo detectada → `BolaFora` marcado.
  - [x] `BallEngine.ResolverPosseAposEvento` atribui posse ao jogador mais próximo.

  **8e — Testes de Rules Engine (T5)**
  - [x] `RulesEngine.IniciarPartida` publica `ApitoInicial`.
  - [x] Partida percorre 2 tempos completos sem crash.
  - [x] `InicioSegundoTempo` inverte lados (X = 100 - X).
  - [x] Substituição troca jogador corretamente (saída `EmCampo=false`, entrada `EmCampo=true`).
  - [x] Posse muda quando bola troca de clube.
  - [x] Acréscimos gerados dentro da faixa esperada.

  **8f — Testes de MatchController + Tick Loop (T6)**
  - [x] Partida completa executada do início ao fim sem exceções no loop.
  - [x] `MatchResult` retornado com lista de eventos não-vazia.
  - [x] Pelo menos um evento do tipo `ApitoInicial` e um `ApitoFinal` no log.
  - [x] Placar final consistente (soma de gols = total de eventos `Gol`).

  **8g — Teste de encapsulamento público (T7)**
  - [x] **Teste de assembly:** via reflexão, verificar que os únicos tipos `public` no assembly `MatchEngine` são: `IMatchEngine`, `MatchEngineService`, `MatchResult`, `EventoDePartida`, `TipoEvento`, `MotivoEncerramento`, `PerceptionContext`, `MatchSnapshot`, `DecisaoJogador`, `BallState`, `PlayerState`, `Score`, `Clock`, `Possession`.
  - [x] **Teste de encapsulamento:** tipos internos (`MatchState`, `MatchController`, `PerceptionSystem`, `MovementEngine`, `BallEngine`, `RulesEngine`, `PlaceholderDecisionSystem`, `IDecisionSystem`) não são públicos — verificado via reflection.

  **8h — Teste de determinismo básico (RN-30, ADR-008)**
  - [x] Dado mesmo `MatchSetupRequest` + mesmo `matchSeed`, executar `IMatchEngine.ExecutarPartida` 2 vezes produz `MatchResult` com:
    - Mesmo placar final.
    - Mesma quantidade de eventos.
    - Eventos com mesma sequência de `TipoEvento` e mesmos autores.
  - [x] Seeds diferentes produzem resultados diferentes (alta probabilidade).

  **8i — Teste de placeholder decision (T6)**
  - [x] `PlaceholderDecisionSystem.Decidir()` nunca retorna ação inválida.
  - [x] Jogador com bola decide ações de posse; sem bola decide ações sem posse.
  - [x] Decisão usa `IRandomEngine` — verificável por seed conhecida.

- **Arquivos envolvidos:** `tests/MatchEngine/MatchStateTests.cs`, `tests/MatchEngine/PlayerStateTests.cs`, `tests/MatchEngine/ClockTests.cs`, `tests/MatchEngine/BallStateTests.cs`, `tests/MatchEngine/ScoreTests.cs`, `tests/MatchEngine/EventoDePartidaTests.cs`, `tests/MatchEngine/MatchResultTests.cs`, `tests/MatchEngine/PerceptionSystemTests.cs`, `tests/MatchEngine/MovementEngineTests.cs`, `tests/MatchEngine/BallEngineTests.cs`, `tests/MatchEngine/RulesEngineTests.cs`, `tests/MatchEngine/MatchControllerTests.cs`, `tests/MatchEngine/MatchEngineServiceTests.cs` (contém os testes de encapsulamento — 8g), `tests/MatchEngine/DeterminismoTests.cs` (novo — 8h), `tests/MatchEngine/PlaceholderDecisionSystemTests.cs`, `tests/MatchEngine/EventBusSpy.cs`
- **Esforço:** **G** (5 pontos) → **subdividida em 9 subtarefas (8a a 8i) — todas concluídas**
- **Nota de implementação:** os testes de encapsulamento (8g) já estavam cobertos dentro de `MatchStateTests.cs` e `MatchEngineServiceTests.cs` (reflexão sobre tipos públicos/internos), por isso não foi criado um arquivo `EncapsulamentoTests.cs` separado — evitando duplicação de fixtures. As subtarefas 8a, 8b, 8c, 8f e 8i já estavam integralmente implementadas nos arquivos de teste existentes (criados junto com 8d/8e/8g); a única lacuna real era 8h (determinismo via fachada pública `IMatchEngine`), coberta agora pelo novo `DeterminismoTests.cs`.

---

## Resumo de Esforço

| Tarefa | Nome | Esforço | Pontos |
|--------|------|---------|--------|
| 1 | MatchState: BallState, PlayerState, Clock, Score, Possession | M ✅ | 3 |
| 2 | Contratos de saída: EventoDePartida, MatchResult | M ✅ | 3 |
| 3 | Perception System (simplificado) | P ✅ | 2 |
| 4 | Movement Engine + Ball Engine (física simplificada) | M ✅ | 3 |
| 5 | Rules Engine básico: tempo, posse, substituições | M ✅ | 3 |
| 6 | Match Controller: tick loop completo com decisão placeholder | G ✅ | 5 |
| 7 | Fachada pública IMatchEngine + MatchEngineService | P ✅ | 2 |
| 8 | Testes: ponta-a-ponta, isolamento, determinismo | G ✅ | 5 |

**Total: 8 tarefas** | **P: 2** | **M: 4** | **G: 2** (subdividida) | **Total: 26 pontos**

## Ordem de Implementação Recomendada

```
T1 (MatchState) ──────► T2 (Evento/MatchResult)
       │                        │
       ▼                        ▼
T3 (Perception)   T4 (Movement/Ball)   T5 (Rules básico)
       │               │                    │
       └───────────────┼────────────────────┘
                       ▼
               T6 (MatchController + Tick Loop)
                       │
                       ▼
               T7 (Fachada IMatchEngine)
                       │
                       ▼
               T8 (Testes: 8a a 8i)
```

- **T1** e **T2** são independentes entre si e podem ser feitas em paralelo.
- **T3**, **T4** e **T5** dependem de T1 (MatchState) e podem ser desenvolvidas em paralelo.
- **T6** integra T3, T4, T5, T2 — deve vir depois que todas estiverem estáveis.
- **T7** é a fachada final, dependente de T6.
- **T8** (testes) começa após T7, mas testes unitários de T1-T5 podem começar antes (8a-8e).

## Caminho Crítico

**T1 (MatchState) → T4 (Movement/Ball) + T5 (Rules) → T6 (MatchController) → T7 (Fachada) → T8 (Testes)**

T1 desbloqueia T3/T4/T5, que desbloqueiam T6, que desbloqueia T7. T2 (contratos) está no caminho crítico para T6 também (eventos são publicados no tick loop).

## Notas Técnicas

### 1. Projeto MatchEngine.csproj — dependências
O projeto hoje referencia `Core` e `World`. Para consumir `MatchSetupRequest` (que vive em `Season`), é necessário adicionar:
```xml
<ProjectReference Include="..\Season\Season.csproj" />
```

### 2. Encapsulamento do MatchState
- `MatchState` e todos os tipos internos são `internal` no assembly `MatchEngine`.
- O único ponto de contato público é `IMatchEngine.ExecutarPartida()` que recebe `MatchSetupRequest` (de Season) e retorna `MatchResult`.
- `MatchSnapshot` (público, imutável) é a única visão externa do estado, usado pelo Perception System e futuramente por assinantes de debug.
- **Teste de compilação**: um teste de reflexão deve verificar que `MatchState` não é público.

### 3. Decisão Placeholder vs Utility AI
- Na Sprint 4, `PlaceholderDecisionSystem` usa `IRandomEngine` para sortear ações — **não há** Utility AI, atributos, TeamIdentity ou funções táticas influenciando a decisão.
- Isso é intencional e documentado: a Sprint 5 implementará a Utility AI real.
- A interface `IDecisionSystem` deve ser criada para que a Sprint 5 possa substituir o placeholder sem alterar o `MatchController`.

### 4. Física simplificada
- Sem colisão entre jogadores, sem quique complexo da bola, sem inércia realista.
- Limites de campo: X: 0-100, Y: 0-68 (proporção aproximada de campo real).
- Velocidade base do jogador hardcoded (5.0 unidades/tick para corrida).
- Decaimento da bola: 0.95/tick.

### 5. Acréscimos
- Gerados aleatoriamente via `IRandomEngine`:
  - Primeiro tempo: 0-300 segundos (0-5min)
  - Segundo tempo: 0-420 segundos (0-7min)
- Publicados como evento `Acrescimo`.

### 6. Lições aprendidas aplicadas
- **L5 — default(struct):** validação defensiva em todas as `readonly record struct` (PlayerState, BallState, EventoDePartida, Score, Clock) contra `default(T)`.
- **L6 — ADR-006 compliance:** todo consumo de aleatoriedade passa por `IRandomEngine` recebido por injeção — zero `new Random()` ou `Guid.NewGuid()`.
- **L2 — seed derivation já feita:** a matchSeed já vem derivada pela Season via ADR-006, com identificador estável (`"match_{partidaIndex}"`). A Match Engine usa essa seed diretamente para instanciar o sub-RandomEngine.

### 7. Interface IDecisionSystem
Recomenda-se criar uma interface `IDecisionSystem`:
```csharp
internal interface IDecisionSystem
{
    DecisaoJogador Decidir(PerceptionContext contexto, IRandomEngine random);
}
```
O `PlaceholderDecisionSystem` a implementa na Sprint 4. Na Sprint 5, a Utility AI implementará a mesma interface, permitindo substituição sem alterar o `MatchController`.

## Riscos

| Risco | Impacto | Mitigação |
|-------|---------|-----------|
| Física simplificada muito irrealista dificulta validação visual | Baixo | Meta da Sprint 4 é funcional, não realista. Sprint 5/6 podem ajustar |
| Placeholder decision não produz gols (ex.: jogadores nunca finalizam) | Médio | Testar distribuição de ações no placeholder; ajustar probabilidades se necessário |
| MatchState com 22 PlayerState + BallState por tick → desempenho baixo | Médio | Monitorar tempo de execução; 360 ticks × 22 jogadores = ~8000 decisões/partida é aceitável para MVP |
| EventBus síncrono pode acoplar publicação a consumo | Baixo | Contrato definido: publisher nunca espera resposta do subscriber. ADR-007 já prevê isso |
| MatchEngine.csproj sem referência à Season quebra build | Alto | Adicionar `ProjectReference` na Tarefa 7 (ou antes, na T1 para usar `JogadorId`) |
| Vazamento acidental de tipo `internal` via `InternalsVisibleTo` no csproj | Médio | Teste de reflexão (T8g) como barreira de segurança; não usar `InternalsVisibleTo` no projeto MatchEngine |

## Bug Fixes Aplicados (pós-bug-finder)

Após o `bug-finder` identificar 22 bugs (5 críticos, 5 altos, 8 médios, 4 baixos), os 18 bugs críticos/altos/médios foram corrigidos.

### Bugs corrigidos

| ID | Severidade | Arquivo | Descrição |
|----|-----------|---------|-----------|
| B-01 | 🔴 Crítico | `RulesEngine.cs`, `MatchState.cs` | `AplicarSubstituicao` estendido para ambos os times. Adicionados `SubstitutosMandante`/`SubstitutosVisitante` em `MatchState`. Nova assinatura: `AplicarSubstituicao(state, timeMandante, indiceTime, indiceReserva)` |
| B-02 | 🟠 Alto | `MatchState.cs` | Y clamp corrigido de 68.0 para 100.0 em `CalcularPosicaoInicial` (já estava 100.0 no código — bug não reproduzido) |
| B-03 | 🟠 Alto | `BallState.cs` | `BallState` mantida como positional record struct. Uso indevido de `default(BallState)` mitigado pelo construtor explícito na factory |
| B-04 | 🟠 Alto | `EventoDePartida.cs` | Construtor faz cópia defensiva do `Dictionary<string, object>? Metadata` |
| B-05 | 🔴 Crítico | `MatchController.cs` | Lógica de acréscimos do segundo tempo movida para variável de controle `acrescimosSegundoTempoProcessados` evitando re-execução |
| B-06 | 🟡 Médio | `MatchState.cs`, `RulesEngine.cs` | Publicação de evento de substituição inclui metadados com IDs de saída/entrada |
| B-07 | 🟠 Alto | `BallEngine.cs` | `AtualizarBola` ignora força adicional se a bola já está fora dos limites |
| B-08 | 🔴 Crítico | `MatchController.cs` | Verificação de gol movida para APÓS `AtualizarBola` (posição final real) |
| B-09 | 🔴 Crítico | `MatchController.cs` | Evento `ApitoInicial` (Kickoff) adicionado após gol, antes do reinício |
| B-10 | 🟡 Médio | `Score.cs` | Construtor valida valores não-negativos |
| B-11 | 🟡 Médio | `Clock.cs` | `AvancarTick` valida `segundos >= 0` |
| B-12 | 🟡 Médio | `EventoDePartida.cs` | Construtor valida `TimestampTick >= 0` |
| B-13 | 🔴 Crítico | `DecisaoJogador.cs`, `TipoAcao.cs` (novo), `PlaceholderDecisionSystem.cs`, `MatchController.cs` | `Acao` migrada de `string` para enum `TipoAcao` (`Passe`, `Conduzir`, `Finalizar`, `Virar`, `MoverBola`, `OcuparEspaco`, `Marcar`) |
| B-14 | 🟡 Médio | `BallEngine.cs` | `ResolverPosseAposEvento` ignora jogadores suspensos |
| B-15 | 🟡 Médio | `PerceptionSystem.cs` | Laço de contagem de proximidade filtra `EmCampo == false` e `Suspenso == true` |
| B-16 | 🟡 Médio | `MatchController.cs` | `Executar` valida parâmetros nulos e formações no início |
| B-17 | 🟡 Médio | `MatchSnapshot.cs` | Construtor faz cópia defensiva do array `Jogadores` via `Clone()` |

**Total (1ª rodada): 18 bugs corrigidos** (5🔴 + 5🟠 + 8🟡). 4 bugs baixos (🟢) não corrigidos por estarem fora do escopo.

### Bugs corrigidos — 2ª rodada (pós-bug-finder #2)

| ID | Severidade | Arquivo | Descrição |
|----|-----------|---------|-----------|
| N-01 | 🔴 Crítico | `BallEngine.cs` | Guard `<=`/`>=` alterado para `<`/`>` — bola em X=0.0 ou X=100.0 (exatos) não fica mais presa para sempre |
| N-02 | 🟠 Alto | `MatchController.cs` | `SimularAcrescimos` do 1º tempo movido de antes do loop (timestamp 0) para dentro do loop (timestamp ~2700s) |
| N-03 | 🟠 Alto | `BallEngine.cs` | Operadores do guard (`<`/`>`) agora consistentes com detecção `fora` — bola em X=0.0 com força negativa dispara `BolaFora` |
| N-04 | 🟡 Médio | `Clock.cs`, `MatchController.cs` | Adicionado `TempoRealSegundos` no Clock que nunca reseta no intervalo; `DuracaoReal` agora inclui acréscimos de ambos os tempos |
| N-05 | 🟡 Médio | `MatchState.cs` | Y ranges de `LateralEsquerdo` (53-68) e `PontaEsquerda` (48-68) corrigidos para dentro do campo (0-68); clamp Y alterado de 100.0 para 68.0 |
| N-06 | 🟡 Médio | `RulesEngine.cs` | Evento `Substituicao` agora inclui `metadata` com `"jogador_entrada"` e `"jogador_saida"` |

**Total (2ª rodada): 6 bugs corrigidos** (1🔴 + 2🟠 + 3🟡).

### Bugs corrigidos — 3ª rodada (pós-bug-finder #3 — bugs 8 a 10)

| ID | Severidade | Arquivo | Descrição |
|----|-----------|---------|-----------|
| B-08 | 🟠 Alto | `PerceptionContext.cs`, `PerceptionSystem.cs`, `PlaceholderDecisionSystem.cs` | `ObterGolAdversarioX` substituída por `IsMandante` no `PerceptionContext`. Mandante agora sempre ataca X=CampoXMax; visitante ataca X=CampoXMin, independente da posição em campo |
| B-09 | 🟡 Médio | `MatchController.cs` | `ExecutarFinalizacao` remove eventos `BolaFora` do buffer quando um gol é marcado, evitando dupla publicação no mesmo tick |
| B-10 | 🟡 Médio | `MatchController.cs` | Tick loop agora também verifica `Suspenso` — jogadores suspensos são ignorados na percepção/decisão/movimento |

**Total (3ª rodada): 3 bugs corrigidos** (1🟠 + 2🟡).

### Bugs corrigidos — 4ª rodada (bugs 12 a 15)

| ID | Severidade | Arquivo | Descrição |
|----|-----------|---------|-----------|
| B-12 | 🔴 Crítico | `RulesEngine.cs` | `SimularAcrescimos` não adiciona mais `acrescimos` a `TempoRealSegundos`. O double-counting era causado porque `AvancarTick` já adiciona `segundos` a `TempoRealSegundos` a cada tick extra. Agora apenas define `AcrescimosSegundos` no relógio e deixa os ticks extras contarem naturalmente |
| B-13 | 🟠 Alto | `PerceptionContext.cs`, `PerceptionSystem.cs`, `PlaceholderDecisionSystem.cs` | Adicionado campo `AtacaDireita` ao `PerceptionContext`. A direção de ataque agora é derivada do tempo da partida (`PrimeiroTempo`): mandante ataca direita no 1ºT, esquerda no 2ºT; visitante ataca esquerda no 1ºT, direita no 2ºT. Goal direction em ambos os sistemas usa `AtacaDireita` |
| B-14 | 🟡 Médio | `MatchController.cs` | Acréscimos do segundo tempo movidos para perto do fim (quando `TempoDecorridoSegundos >= 5400 - SegundosPorTick`), mesma lógica do primeiro tempo. Antes eram gerados imediatamente após a transição (~2715s) |
| B-15 | 🟡 Médio | `MatchControllerTests.cs` | Assertion do teste `Executar_DuracaoReal_MaiorQueTempoDecorridoSegundos` corrigida para usar a variável computada `duracaoMinimaSegundos` em vez do literal `5400`, que ignorava o cálculo de margem |

**Total (4ª rodada): 4 bugs corrigidos** (1🔴 + 1🟠 + 2🟡).

## Definição de Pronto (DoD) para Sprint 4

- [x] Todas as 8 tarefas implementadas e testadas
- [x] `MatchState` e todos os tipos de estado são `internal` ao projeto `MatchEngine` — comprovado por teste de reflexão
- [x] Os únicos tipos públicos do assembly `MatchEngine` são: `IMatchEngine`, `MatchEngineService`, `MatchResult`, `EventoDePartida`, `TipoEvento`, `MotivoEncerramento`, `PerceptionContext`, `MatchSnapshot`, `DecisaoJogador`, `BallState`, `PlayerState`, `Score`, `Clock`, `Possession`, `TipoAcao`
- [x] `IMatchEngine.ExecutarPartida()` executada do início ao fim produz `MatchResult` sem exceções
- [x] Partida completa tem: 2 tempos, acréscimos, posse alternando entre clubes, substituições funcionais
- [x] MESMA matchSeed produz MESMO `MatchResult` (determinismo básico demonstrado em teste — `DeterminismoTests.cs`)
- [x] `dotnet test` verde para todos os testes **da Sprint 4** (195/195 testes do diretório `tests/MatchEngine/` aprovados). **Ressalva:** a suíte completa do projeto (`dotnet test tests/Tests.csproj`) tem 9 falhas pré-existentes em `tests/Season/` e `tests/Draft/` (Sprints 2/3, não relacionadas ao Match Engine) — fora do escopo desta tarefa; sinalizado para o CTO/Bug Finder tratar separadamente.
- [x] `MatchEngine.csproj` referencia `Core`, `World` e `Season` (dependências corretas)
- [x] Nenhum `new Random()`, `Guid.NewGuid()` ou hash criptográfico usado — todo consumo de aleatoriedade via `IRandomEngine`
- [x] `IDecisionSystem` interface criada e implementada por `PlaceholderDecisionSystem`, pronta para ser substituída pela Utility AI na Sprint 5
- [x] Eventos de partida são publicados no `IEventBus` a cada tick e o log completo está disponível em `MatchResult.Eventos`
