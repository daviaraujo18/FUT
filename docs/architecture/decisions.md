# Architecture Decisions — Fut Simulator

Registro de ADRs (Architecture Decision Records). Cada decisão relevante da arquitetura vira uma entrada aqui.

> **Status: DECISÕES REGISTRADAS pelo agente `cto` em 2026-07-21.**
>
> Base: `docs/inception/specification.md` (29 RF, 30 RN, 11 NFR), `docs/analysis/full_domain_model.md`, `docs/technical/rules/language-rules.md`.

## Formato

```
## ADR-NNN — Título da decisão
- Data:
- Status: proposta / aceita / substituída / em aberto
- Contexto:
- Decisão:
- Consequências:
- Alternativas consideradas:
```

---

## ADR-001 — Linguagem e runtime principal

- **Data**: 2026-07-21
- **Status**: aceita
- **Contexto**: A Match Engine precisa rodar uma simulação determinística, orientada a regras completas (faltas, cartões, impedimento, substituições, pênaltis, prorrogação), com Utility AI decidindo ação de cada um dos 22 jogadores a cada tick, e cumprir NFR-01 (rodada de 10 partidas ≤5s sem renderização) e NFR-02 (temporada completa ≤3min sem renderização). O produto é single-player desktop offline (não há necessidade de backend/servidor). Precisa também suportar dois modos de apresentação plugáveis (2D e texto) sem acoplar a engine a nenhum deles (NFR-06/07).
- **Decisão**: **C# sobre .NET 8 (LTS)**, organizado em múltiplos projetos (class libraries) dentro de uma única solution, com um projeto de composição/bootstrap (`App`) e projetos de apresentação (`Presentation.Text`, `Presentation.TwoD`) referenciando a engine apenas via interfaces/contratos, nunca o inverso.
- **Consequências**:
  - Tipagem estática forte ajuda a proteger os muitos invariantes do domínio (Elenco = 20, Escalação = 11+9, RN-02 IA não conhece identidade, etc.) em tempo de compilação.
  - Performance nativa (JIT + AOT opcional) confortavelmente atende NFR-01/02 para uma simulação tick-based com regras completas, sem necessitar reescrever partes críticas em linguagem de baixo nível.
  - `System.Text.Json` nativo cobre serialização de dados externos e save files sem dependência pesada adicional.
  - `Task`/`Parallel` da BCL permitem paralelizar as 10 partidas de uma rodada sem biblioteca externa (ver ADR-005).
  - Ecossistema maduro de motores 2D com suporte C# (Godot, MonoGame) evita reinventar rendering (ver ADR-002, deixado em aberto).
  - Curva de build/tooling cross-platform (Windows/Linux/macOS) resolvida pelo próprio .NET SDK.
- **Alternativas consideradas**:
  - **Python** — descartada como linguagem principal. Risco real de não cumprir NFR-01/02 dado o volume de decisões de Utility AI por tick (22 jogadores × ticks × 10 partidas), a menos que partes críticas fossem reescritas em C/Cython — o que quebraria a simplicidade e o "engine única" (RN-07) ao introduzir dois níveis de performance. Tipagem dinâmica também aumenta risco de erosão de invariantes num domínio com tantas regras.
  - **TypeScript/Node.js** — descartada como linguagem principal. Modelo de single-thread orientado a I/O não é o ideal para uma carga CPU-bound como a Match Engine; paralelizar rodada exigiria `worker_threads` com serialização entre threads, adicionando complexidade sem necessidade real (o produto não precisa de servidor web). Ecossistema forte para UI web, mas não há requisito de multiplayer/web aqui.
  - **Rust** — cotada por performance/segurança de memória, descartada como escolha primária por custo de velocidade de desenvolvimento maior (borrow checker, ecossistema de 2D game dev menor/mais novo) sem ganho de performance necessário para os NFRs definidos (5s/3min não são metas extremas). Pode ser revisitada pontualmente se profiling futuro mostrar C# insuficiente — improvável dado o escopo.
  - **Go** — segunda colocada. Goroutines encaixam naturalmente no paralelismo de rodada e existe engine 2D leve (Ebiten). Descartada porque o domínio é rico em composição/herança conceitual (Clube → ClubeParticipante → Elenco → Escalação → TeamIdentity) e o modelo OO/genéricos do C# expressa isso com menos fricção; ecossistema de ferramentas de serialização/debug também é mais maduro no .NET para este perfil de projeto.
  - **Java/Kotlin (JVM)** — alternativa próxima e viável (tipagem forte, performance comparável). Descartada em favor de C# principalmente pelo suporte de primeira classe a motores 2D (Godot/MonoGame) e por ferramentas de serialização JSON mais idiomáticas no .NET.

---

## ADR-002 — Motor/biblioteca de renderização 2D

- **Data**: 2026-07-21 (decisão registrada em 2026-07-30)
- **Status**: **aceita**
- **Contexto**: NFR-06/07 exigem que a camada de apresentação seja trocável sem tocar a Match Engine. A Match Engine deve ser 100% headless (biblioteca pura, sem dependência de nenhum motor gráfico); a apresentação 2D é uma camada consumidora de eventos via contrato/EventBus.
- **Decisão**: **MonoGame**. Biblioteca .NET pura (sem runtime externo como Godot), referenciável como DLL sem processo separado — alinha com a arquitetura headless-first da Match Engine. Mais leve que Godot para 2D top-down simples (campo, jogadores, bola — sem física 3D). API madura e estável para o escopo do MVP. Suporte cross-platform nativo via .NET.
- **Consequências**: `Presentation.TwoD` é um projeto isolado que referencia MonoGame e consome apenas contratos de eventos/estado expostos pela Match Engine (ver `integration.md`), nunca o contrário. A Match Engine permanece 100% headless. A Sprint 11 deixa de ser bloqueada estruturalmente; a decisão resolve ADR-002 e libera o Épico 7 para planejamento completo.
- **Alternativas consideradas**:
  - **Godot (via GodotSharp/C#)** — Descartada. Exige runtime do Godot e processo separado para executar a cena, o que adiciona complexidade desnecessária para referenciar a Match Engine como biblioteca headless. Godot é mais adequado para jogos completos autocontidos, não para uma camada de visualização plugável sobre uma engine de simulação headless.
  - **raylib-cs** — Descartada. Binding C# sobre a biblioteca C raylib. Embora leve, tem ecossistema menor, documentação menos madura para .NET, e menos exemplos de consumo como DLL referenciada a partir de outro projeto .NET.
  - **MonoGame** — **Escolhida**. Biblioteca .NET pura, sem runtime externo. Pode ser referenciada como DLL diretamente da solution. Comunidade madura, suporte cross-platform nativo via .NET. Perfeita para o escopo 2D top-down simples do MVP.

---

## ADR-003 — Persistência (save/load)

- **Data**: 2026-07-21
- **Status**: aceita
- **Contexto**: RF-23–25 e NFR-08/09 exigem save/load apenas entre partidas, contendo temporada/competições/classificação/estatísticas/elencos/TeamIdentity/escalações (nunca MatchState), e o save deve ser auto-suficiente.
- **Decisão**: Save é um **arquivo JSON versionado por temporada** (`schemaVersion` explícito no topo do documento), serializado via `System.Text.Json`, escrito em disco local (ex.: pasta de saves do usuário). Um save = um snapshot completo e auto-suficiente do agregado "Temporada em andamento" (Season + Competitions + Standings + Stats + Elencos + TeamIdentity + Escalações). Nenhuma entidade transiente da Match Engine (`MatchState`, `BallState`, `PlayerStates`) é serializada.
- **Consequências**: Save é legível/inspecionável (facilita debug e suporte à comunidade). Simples de versionar migrações de schema no futuro (checar `schemaVersion` no load). Não há necessidade de motor de banco de dados para um jogo single-player local.
- **Alternativas consideradas**:
  - **SQLite/banco relacional** — descartada. Over-engineering para um save que é essencialmente um único agregado de estado por temporada, não um conjunto de queries relacionais; adiciona dependência e complexidade de migração sem benefício real, e é menos natural para a exigência de "save auto-suficiente" (NFR-09) do que um documento único.
  - **Serialização binária proprietária** — descartada como padrão. Prejudica inspecionabilidade/debug (RF-28/29 exigem explicabilidade) e diverge da cultura de dados abertos já adotada para os dados de mundo (JSON/CSV externos).

**Addendum (2026-08-03, registrado pelo CTO ao fechamento da Sprint 8) — Política de breaking change de `schemaVersion` pré-lançamento:**

- **Contexto**: na Tarefa 8.15 (correção pós-Bug Finder), `SchemaVersion.Atual` avançou de 1 para 2 para cobrir estado de mata-mata (`ConfrontoMataMata`) e cursores de `SeasonCalendario` que a versão 1 não persistia. Nenhuma migração automática de versão 1 → 2 foi implementada; saves da versão 1 são rejeitados explicitamente no load (fail-fast, comportamento já previsto por esta ADR). Essa foi a primeira mudança real de `schemaVersion` do projeto e estabelece um precedente que precisa ficar explícito, não implícito.
- **Decisão**: enquanto o Fut Simulator não tiver usuários reais em produção (jogo não lançado, nenhum save de usuário externo em risco), incrementar `schemaVersion` **sem** escrever código de migração é uma prática aceitável e deliberada — o custo de manter compatibilidade retroativa de um formato de save que ainda está estabilizando é maior que o benefício, dado que o único efeito de uma versão incompatível é "saves antigos de teste/desenvolvimento precisam ser recriados". Esta prática **deixa de ser aceitável a partir do momento em que o jogo tiver uma release distribuída para usuários reais** — a partir desse marco, todo incremento de `schemaVersion` exige uma estratégia de migração (script de migração explícito, ou best-effort de campos ausentes com defaults documentados) como parte do mesmo PR/tarefa que altera o schema, nunca como débito adiado.
- **Consequências**: nenhuma ação imediata necessária (o projeto ainda está pré-lançamento). Este addendum existe para não deixar essa transição de política implícita — quando o `project-planner`/CTO planejar a sprint que prepara o primeiro lançamento/release do jogo, a introdução de uma estratégia de migração de `schemaVersion` deve ser adicionada explicitamente ao escopo dessa sprint (ver também lição L17 em `governance/lessons.md`).
- **Alternativas consideradas**: implementar migração de schema desde já (versão 1 → 2) — descartada por over-engineering; não há saves reais a proteger ainda, e o formato de save provavelmente sofrerá outras mudanças estruturais antes do lançamento (ex.: Sprint 9, `SeasonRecords`).

---

## ADR-004 — Formato dos dados externos (mundo: clubes, jogadores, estádios, competições)

- **Data**: 2026-07-21
- **Status**: aceita (com item em aberto)
- **Contexto**: RN-23 exige que clubes/jogadores/estádios/competições só sejam carregados de arquivos externos, zero conteúdo embutido no código.
- **Decisão**: **JSON como formato primário** para todas as entidades de mundo (`Clube`, `Jogador`, `Estádio`, `CompetitionConfig`), pois mapeia diretamente para os POCOs de domínio (atributos aninhados de jogador, cores de clube, `KnockoutRules` declarativo de competição) sem necessidade de achatar estruturas como exigiria CSV.
- **Consequências**: Um único `DataLoader` baseado em `System.Text.Json` com validação de schema (fail-fast conforme RF-26/27) cobre todos os tipos de dado de mundo.
- **Decisão em aberto**: se haverá também suporte a **CSV** como formato alternativo de importação em massa (útil para edição comunitária em planilha) é uma decisão de escopo de MVP a ser confirmada pelo `project-planner` — não descartada, apenas não comprometida agora para não inflar o escopo inicial sem necessidade comprovada.
- **Alternativas consideradas**: CSV como formato único — descartado como primário porque não representa naturalmente estruturas aninhadas (atributos de jogador, regras declarativas de competição) sem convenções extras de achatamento.

---

## ADR-005 — Estratégia de paralelismo/serialização das partidas de uma rodada

- **Data**: 2026-07-21
- **Status**: aceita
- **Contexto**: NFR-01 exige rodada de 10 partidas ≤5s sem renderização. RN-29/30 exigem que aleatoriedade e determinismo sejam preservados independentemente da forma de execução.
- **Decisão**: Cada partida da rodada é simulada com sua própria instância de `RandomEngine`, derivada deterministicamente do seed mestre da Temporada mais um identificador estável da partida (ex.: `matchSeed = derive(masterSeed, matchId)`). Como partidas de uma mesma rodada não compartilham estado entre si, elas podem ser executadas em paralelo (`Task.WhenAll`/`Parallel.ForEach` da BCL) como margem de segurança de performance, sem qualquer efeito sobre o determinismo — o resultado de cada partida depende apenas do seu próprio `matchSeed`, nunca da ordem ou do grau de paralelismo de execução.
- **Consequências**: Execução sequencial simples já deve ser suficiente para o NFR na maioria dos hardwares; paralelismo é uma otimização opcional a ativar se o profiling mostrar necessidade. A decisão de ativar paralelismo de fato (vs. manter sequencial por simplicidade) fica para `project-planner`/`sprint-planner` validarem com benchmark real durante a implementação da Match Engine.
- **Alternativas consideradas**: Execução estritamente sequencial sem opção de paralelismo — não descartada, é o fallback natural; a decisão aqui é apenas deixar a porta aberta arquiteturalmente (seeds independentes por partida) para que paralelismo seja possível sem redesenho, caso necessário.

---

## ADR-006 — RandomEngine central

- **Data**: 2026-07-21
- **Status**: aceita
- **Contexto**: RN-29/30 exigem uma única fonte de aleatoriedade e determinismo total dado mesma BD + configuração + seed + entradas do usuário.
- **Decisão**: Um único tipo `RandomEngine` (projeto `Core`) encapsula um PRNG seedável exposto **apenas** através dele — nenhum outro código no sistema pode instanciar `System.Random` ou qualquer gerador diretamente. A `Temporada` guarda o seed mestre; sub-streams determinísticos são derivados por contexto (Draft, cada Partida) via função de derivação estável (ex.: hash do seed mestre + identificador do contexto), permitindo replay e paralelismo (ADR-005) sem perda de reprodutibilidade.
- **Consequências**: Qualquer ponto do código que precise de aleatoriedade (Draft, Probability Engine, Utility AI quando aplicável) depende do `RandomEngine` injetado, nunca de uma fonte global ambígua. Isso também viabiliza o modo debug (RF-28/29): qualquer decisão pode ser re-executada com o mesmo sub-stream.
- **Alternativas consideradas**: Múltiplas instâncias de `System.Random` espalhadas pelo código sem coordenação — descartada, é exatamente o que RN-29 proíbe.

---

## ADR-007 — Modelo de comunicação entre módulos (Event Bus)

- **Data**: 2026-07-21
- **Status**: aceita
- **Contexto**: RN-06 exige que só a Match Engine mute o `MatchState`; outros sistemas (Rendering, Stats, Debug) devem apenas observar. NFR-06/07 exigem desacoplamento de apresentação.
- **Decisão**: Event Bus **in-process, síncrono, in-memory** (não é um message broker externo — não há necessidade de rede/persistência de fila para um jogo single-player local). A Match Engine publica `EventoDePartida` a cada tick relevante; `Rendering` (2D/texto), `Stats` e `Debug` são assinantes read-only. Contrato de evento é um objeto imutável (o próprio `EventoDePartida` do domínio).
- **Consequências**: Zero dependência de infraestrutura externa. Publicação síncrona simplifica raciocínio sobre ordem determinística dos eventos (importante para RN-30). Assinantes lentos (ex.: renderização 2D) não podem bloquear o avanço da simulação em partidas não assistidas — modo headless não deve ter assinantes de rendering.
- **Alternativas consideradas**: Message broker externo (ex.: filas) — descartado, complexidade desnecessária para processo único local. Callbacks diretos hardcoded sem abstração de bus — descartado, violaria NFR-06 (acoplaria Match Engine diretamente aos consumidores).

---

## ADR-008 — Estratégia de testes

- **Data**: 2026-07-21
- **Status**: aceita
- **Contexto**: RN-30 (determinismo total) e RF-28/29 (explicabilidade) exigem verificação rigorosa de reprodutibilidade, além de cobertura convencional de regras de negócio.
- **Decisão**: **xUnit** para testes unitários e de integração (projeto `Tests` na mesma solution). Categoria dedicada de **testes de replay determinístico**: dado mesmo seed + config + entradas, o log de `EventoDePartida` resultante deve ser byte-a-byte (ou estruturalmente) idêntico entre execuções — inclusive entre execução sequencial e paralela de uma rodada (valida ADR-005).
- **Consequências**: Testes de replay funcionam como guarda-corpo automático contra regressões de determinismo. Regras de negócio (RN) e requisitos funcionais (RF) devem ter teste de aceite rastreável ao identificador (RN-XX/RF-XX) na descrição do teste.
- **Alternativas consideradas**: NUnit/MSTest — frameworks equivalentes, xUnit escolhido por ser o padrão de fato mais comum em projetos .NET modernos, sem motivo técnico forte para divergir.

---

## ADR-009 — `MatchId` como campo estrutural de `EventoDePartida`/`MatchState`

- **Data**: 2026-08-02
- **Status**: aceita
- **Contexto**: Na Sprint 6, rodadas sucessivas de Bug Finder sobre os módulos `Stats` e `Debug` (assinantes read-only de vida longa do `IEventBus`, ADR-007) descobriram uma classe recorrente de bug: `EstatisticaAggregator`, `ClassificacaoCalculator` e `DebugInspector` assumiam implicitamente que o log de eventos acumulado pertencia a **uma única partida**. Essa premissa se rompe estruturalmente assim que o mesmo assinante sobrevive a múltiplas partidas — cenário real desde que a Tarefa 6.7 (ADR-005) provou execução paralela de partidas de uma rodada via `Task.WhenAll`. Os sintomas incluíram: gols contra incorretos com 3+ clubes/2+ partidas, minutos jogados travados em 90 (nunca somados entre partidas), posse perdida ou zerada na fronteira/intercalação entre partidas concorrentes, e decisões de Utility AI de partidas distintas misturadas nas consultas do `DebugInspector`. Não era um bug pontual — era a ausência de um identificador de partida em `EventoDePartida`, o único tipo que os módulos consumidores (RN-09) têm permissão de enxergar.
- **Decisão**: Adicionado o campo `MatchId` (`ulong`) a `EventoDePartida` e a `MatchState`, reaproveitando o `MatchSeed` já existente em `MatchSetupRequest` (descartada a alternativa de introduzir um novo `Guid` por partida) — `MatchSeed` já satisfaz a lição L2 (`governance/lessons.md`): identificador estável, independente da ordem de execução, sem mecanismo de geração novo. `MatchId` foi adicionado como último parâmetro do construtor de `EventoDePartida`, com valor padrão `0`, para não quebrar nenhum dos ~44 pontos de construção pré-existentes; os ~24 pontos de construção em código de produção (`MatchController`, `RulesEngine`, `BallEngine`, `KnockoutRulesHandler`, `Rules/SetPieceResolver`) foram atualizados para propagar `state.MatchId`. `MatchSetupService.PrepararPartida` ganhou também um parâmetro opcional `contextoId` para prevenir colisão de `MatchId` entre competições diferentes que eventualmente reutilizem o mesmo índice de partida sob a mesma seed mestre. Toda a cadeia de agregação (`EstatisticaAggregator`, `ClassificacaoCalculator`, `DebugInspector`) e a suíte de replay/determinismo (`AssertLogsIdenticos`) foram atualizadas para segmentar/validar por `MatchId`.
- **Consequências**:
  - `EventoDePartida` deixa de ser "opaco quanto à partida de origem" — qualquer novo assinante de vida longa do `EventBus` (futuras Sprints — ex.: SeasonRecords completo na Sprint 9) tem, desde já, um campo confiável para segmentar agregação por partida, evitando reintroduzir a mesma classe de bug.
  - Estabelece um contrato implícito daqui em diante: **todo módulo que consome `EventoDePartida` via `IEventBus` de forma acumulativa/plurianual (mais de uma partida no mesmo assinante) deve agrupar por `MatchId` antes de agregar qualquer estatística que dependa de estado/ordem entre eventos** (gols contra, minutos, posse, decisões por tick). Registrado também como lição em `governance/lessons.md` (L15).
  - Mudança estrutural de baixo risco de regressão (parâmetro opcional com default, compatível com todas as chamadas existentes) mas de alta superfície (~24 pontos de produção tocados) — justifica registro formal como ADR em vez de tratar como detalhe de implementação de uma tarefa isolada.
  - Não invalida nem substitui ADR-005 (paralelismo) ou ADR-007 (Event Bus) — é um refinamento que torna a combinação dos dois (assinantes de vida longa + partidas paralelas) segura.
- **Alternativas consideradas**:
  - **Não persistir `MatchId` em `EventoDePartida`; exigir que cada assinante seja recriado por partida** — descartada. Contradiz o desenho já estabelecido de `Stats`/`Debug` como assinantes de vida longa (natural para agregação de temporada, ex. Classificação/SeasonRecords) e apenas empurraria a responsabilidade de rastrear a partida para fora do domínio, sem ganho.
  - **`Guid` novo gerado por partida como identificador** — descartada em favor de reaproveitar `MatchSeed`, que já é estável e determinístico por construção (L2), evitando introduzir uma segunda fonte de identidade de partida.
  - **Inserir `MatchId` como parâmetro obrigatório no meio da assinatura existente** — descartada; parâmetro opcional ao final com default preserva compatibilidade binária/de código com todos os ~44 pontos de construção pré-existentes, reduzindo o raio de explosão da mudança.

---

## ADR-010 — Separação de `AppCore` como composition root puro, distinto de `App` (ponto de entrada executável)

- **Data**: 2026-08-20
- **Status**: aceita
- **Contexto**: A Tarefa 10.3 (Sprint 10) precisava que `Presentation.Text` consumisse `AppHost`/`SeasonLoopOrquestrador`/`CompositionRoot` (até então definidos em `App`, o único projeto `OutputType=Exe` da solution) para implementar o laço interativo real (`SeasonLoopConsole`). Isso exige `Presentation.Text.csproj` → `App.csproj`. Mas `App.csproj` também precisa, para montar o executável de fato, referenciar `Presentation.Text.csproj` (é ele quem contém o menu/UI que o processo real deve rodar) — as duas referências simultâneas formam um ciclo (`App` → `Presentation.Text` → `App`) que o `dotnet build` rejeita. Na Tarefa 10.3, esse ciclo foi resolvido superficialmente removendo de `App.csproj` duas `ProjectReference` (`Presentation.Text`/`Presentation.TwoD`) que, à época, nenhum código de produção de fato usava — o que deixou a sprint compilando, mas criou uma armadilha estrutural: quando a Sprint 10 finalmente precisou religar `Program.cs` a `Presentation.Text` (para o processo real oferecer o menu), o mesmo ciclo reapareceria de imediato. Uma rodada independente de Bug Finder (`bug_report_iteration_10_bug_finder_v1.md`, Bug 1, 🔴 Crítico) confirmou exatamente esse sintoma em produção: `dotnet run --project src/App` carregava o mundo e terminava, porque `App.csproj` genuinamente não podia referenciar `Presentation.Text.csproj` sem o ciclo — toda a UI da Sprint 10 era estruturalmente inalcançável a partir do processo real, apesar de `dotnet test` reportar 1319/1319 verdes (`Tests.csproj` referencia ambos os projetos livremente e por isso nunca exercitava a topologia real de referências do executável — ver L20, `governance/lessons.md`).
- **Decisão**: Extraído um novo projeto `src/AppCore/AppCore.csproj`, contendo exclusivamente `AppHost`, `CompositionRoot`, `SeasonLoopOrquestrador` e os demais tipos de composição/orquestração que antes viviam em `App` — nenhuma lógica nova, apenas movimentação de arquivos existentes. `App.csproj` (que permanece o único `OutputType=Exe` da solution, contendo só `Program.cs`) passa a referenciar `AppCore` + `Presentation.Text`. `Presentation.Text.csproj` passa a referenciar `AppCore` (nunca mais `App`). O ciclo é quebrado estruturalmente: a composição/orquestração (`AppCore`) é agora um projeto "puro" consumido por ambos os lados (o executável e a camada de apresentação), enquanto `App` fica reduzido ao seu papel real — ponto de entrada do processo, sem lógica própria (já era esse o princípio declarado desde a Tarefa 10.2, apenas não refletido ainda na topologia de projetos). Acompanha a correção um `ProgramSmokeTests.cs` novo, que invoca `Program.Main` de verdade (não apenas os tipos de `Presentation.Text` isoladamente) — o smoke test que a lição L20 declara obrigatório para qualquer sprint que entrega/modifica um `OutputType=Exe`.
- **Consequências**:
  - `App` deixa de ser, ao mesmo tempo, "o composition root" e "o executável" — papéis que colidiam estruturalmente assim que um consumidor real de apresentação precisou existir. Esse é um refinamento do princípio já implícito desde a Sprint 8 (`CompositionRoot` como fonte única de fiação), agora expresso como fronteira de projeto, não apenas de classe.
  - Qualquer futura camada de apresentação adicional (`Presentation.TwoD`, Sprint 11) deve seguir o mesmo padrão: referenciar `AppCore`, nunca `App`. `App.csproj` só cresce em `ProjectReference` para novos projetos de apresentação que o executável real precise montar — nunca no sentido inverso.
  - `Tests.csproj` continua referenciando todos os projetos livremente (nenhuma mudança) — isso é aceitável e esperado para testes unitários/integração; o ponto desta ADR é que a topologia de `App`/`AppCore`/`Presentation.*` (o subgrafo que importa para o processo real) agora é acíclica e reflete exatamente o que o executável publicado pode alcançar.
  - Nenhuma mudança de comportamento observável para o usuário — puramente reorganização de projeto para tornar buildável (e, agora, testado por smoke test real) o cenário que a Sprint 10 sempre pretendeu entregar.
- **Alternativas consideradas**:
  - **Inverter a direção e fazer `AppHost`/`CompositionRoot`/`SeasonLoopOrquestrador` viverem em `Presentation.Text`** — descartada: esses tipos não são conceitualmente de apresentação (não dependem de console/texto), e amarrar a composição a uma camada de apresentação específica impediria `Presentation.TwoD` (Sprint 11) de reaproveitá-los sem depender de `Presentation.Text`.
  - **Manter tudo em `App` e mover `Program.cs`/`Main` para um projeto novo** (`App.Console` ou similar) que referencia tanto `App` quanto `Presentation.Text` — tecnicamente equivalente, mas deixaria `App.csproj` com um nome que sugere "é o executável" sem realmente sê-lo (ainda teria `OutputType` de biblioteca), mais confuso para navegação futura do que nomear explicitamente o composition root puro como `AppCore` e manter `App` como o `Exe` real.
  - **Não corrigir estruturalmente; manter `Presentation.Text` chamável apenas via teste** — descartada de imediato: invalidaria o objetivo central declarado da Sprint 10 (loop de temporada pausável em produção, débito da Tarefa 8.12/L17) e deixaria o jogo genuinamente injogável fora de `dotnet test`.

---

## Decisões pendentes conhecidas (fora do escopo desta sessão)

- Confirmação de suporte a CSV como formato de dado adicional (ADR-004, em aberto).
- Ativação de fato do paralelismo de rodada vs. manter sequencial (ADR-005 — depende de benchmark).
- Estrutura exata de pastas de save no sistema de arquivos do usuário (detalhe de implementação, não arquitetural).
- Estratégia de migração de `schemaVersion` (ADR-003, addendum 2026-08-03) — permanece deliberadamente não implementada até a sprint de preparação do primeiro lançamento do jogo; não é um débito, é uma política registrada.
