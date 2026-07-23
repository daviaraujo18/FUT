# Iteration 1 — Foundation: Core + DataLoader + World

> Status: Concluída | Periodo: 2026-07-22 a 2026-08-04 (2 semanas) | Epico: Epico 1 — Fundacao Tecnica

## Objetivo da Sprint

Estabelecer a base tecnica completa sobre a qual todas as demais sprints serao construidas. Ao final desta sprint, a solution .NET 8 deve estar montada com todos os projetos (class libraries) corretamente referenciados, o modulo `Core` deve fornecer `RandomEngine`, `IEventBus` e tipos-base, o modulo `World` deve representar as entidades permanentes de dominio, o `DataLoader` deve ser capaz de carregar e validar dados JSON externos com fail-fast, e o projeto `Tests` (xUnit) deve conter fixtures e testes basicos cobrindo os modulos produzidos.

**Goal sintetico**: `dotnet build` verde, dados carregados e validados de arquivos JSON externos, fail-fast funcional para dados ausentes.

## Requisitos cobertos

- RF-26 — Carregar clubes, jogadores, estadios e configuracoes de competicao a partir de arquivos externos
- RF-27 — Validar integridade dos dados na inicializacao; fail-fast se dados obrigatorios estiverem ausentes
- RN-23 — Dados carregados exclusivamente de arquivos externos; zero conteudo embutido no codigo
- RN-29 — Toda aleatoriedade via `RandomEngine` central (preparacao estrutural)
- RN-30 — Determinismo total via seed unico (preparacao estrutural)
- NFR-06 — Arquitetura modular e desacoplada (estrutura de projetos)
- NFR-07 — Documentacao de produto agnóstica de stack
- NFR-11 — Dados de clubes/jogadores editaveis pela comunidade sem recompilacao

## ADRs relevantes

- ADR-001 — C#/.NET 8, projetos separados por modulo
- ADR-004 — JSON como formato primario de dados externos (System.Text.Json)
- ADR-006 — RandomEngine central com derivacao de sub-streams por contexto
- ADR-007 — IEventBus in-process sincrono
- ADR-008 — xUnit, testes com rastreabilidade RF/RN

---

## Desenvolvedores

| Dev | Perfil | Foco |
|-----|--------|------|
| Dev 1 | Desenvolvedor C#/.NET | Sequenciamento completo da sprint (unico dev) |

Nota: sprint planejada para desenvolvedor solo. O sequenciamento logico das tarefas respeita as dependencias entre modulos (Core antes de tudo, World antes de DataLoader, fixtures antes de testes).

---

## Backlog

### AREA 1 — Solution e Estrutura de Projetos

#### Tarefa 1.1 — Criar solution .NET 8 com todos os projetos

- User Story: Como desenvolvedor, quero uma solution .NET 8 com todos os projetos ja criados e referenciados corretamente para que o grafo de dependencias entre modulos esteja definido desde o inicio e `dotnet build` passe sem erros.
- Rastreabilidade: ADR-001, NFR-06
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: nenhuma
- Criterios de aceite:
  - [x] Solution `FutSimulator.sln` criada na raiz do repositorio
  - [x] Projetos criados como class libraries: `Core`, `DataLoader`, `World`, `Season`, `Draft`, `MatchEngine`, `CompetitionSystem`, `Stats`, `Persistence`, `Debug`
  - [x] Projetos de apresentacao criados: `Presentation.Text`, `Presentation.TwoD` (stub vazio, sem dependencia de motor grafico)
  - [x] Projeto de composicao/bootstrap criado: `App` (console application)
  - [x] Projeto de testes criado: `Tests` (xUnit, referencia `Core`, `DataLoader`, `World`)
  - [x] Grafo de referencias honra a direcao de dependencia definida na arquitetura: `Core` nao referencia nenhum outro modulo; `DataLoader` referencia apenas `Core` e `World`; `World` referencia apenas `Core`
  - [x] `dotnet build` retorna exit code 0 sem warnings de dependencia circular
  - [x] Arquivo `.gitignore` padrao .NET adicionado
- Status: Concluído

---

### AREA 2 — Modulo Core

#### Tarefa 1.2 — Tipos-base compartilhados (identificadores fortemente tipados e Result/Error)

- User Story: Como desenvolvedor de qualquer modulo do sistema, quero identificadores fortemente tipados para entidades de dominio e um tipo `Result<T>` padronizado para que erros de negocio sejam representados de forma explicita e compilador proteja contra confusao de IDs entre entidades.
- Rastreabilidade: ADR-001, NFR-06
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefa 1.1
- Criterios de aceite:
  - [x] `ClubeId`, `JogadorId`, `EstadioId` implementados como `readonly record struct` wrappando `Guid` (nao sao `int` ou `string` nus)
  - [x] Nao e possivel passar um `ClubeId` onde se espera um `JogadorId` (erro de compilacao)
  - [x] Tipo `Result<T>` com casos `Success(T value)` e `Failure(Error error)` implementado em `Core`
  - [x] Tipo `Error` com `Code` (string) e `Message` (string) implementado em `Core`
  - [x] Nenhum dos tipos de `Core` referencia projetos externos ao modulo
  - [x] Testes unitarios em `Tests` cobrem: igualdade de `ClubeId`, diferenca entre `ClubeId` e `JogadorId` (via compilador), criacao de `Result.Success` e `Result.Failure`, acesso a valor e a erro
- Status: Concluído

#### Tarefa 1.3 — RandomEngine central com derivacao de sub-streams

- User Story: Como Match Engine e como Draft System, quero consumir aleatoriedade exclusivamente via `RandomEngine` injetado para que todo o sistema seja deterministico dado o mesmo seed e nenhum modulo possa criar instancias de `System.Random` diretamente.
- Rastreabilidade: RN-29, RN-30, ADR-006
- Estimativa: 3 pontos | Atribuicao: Dev 1
- Dependencias: Tarefa 1.2
- Criterios de aceite:
  - [x] Interface `IRandomEngine` declarada em `Core` com metodos: `NextInt(int min, int max)`, `NextDouble()`, `Shuffle<T>(IList<T> list)`, `Derive(string contextKey): IRandomEngine`
  - [x] Implementacao `RandomEngine` encapsula `System.Random` seedavel; nenhum outro ponto do codebase pode instanciar `System.Random` diretamente (documentado como regra de lint/convencao)
  - [x] `Derive(contextKey)` produz um sub-stream deterministico: dado mesmo seed mestre e mesmo `contextKey`, o sub-stream produzido e identico entre execucoes
  - [x] Dado seed `S` e sequencia de chamadas `[NextInt, NextDouble, NextInt]`, o resultado e identico em duas execucoes independentes com o mesmo seed
  - [x] Sub-streams derivados sao independentes entre si: operacoes no sub-stream `"draft"` nao afetam o sub-stream `"partida-001"`
  - [x] Testes unitarios cobrem: determinismo de sequencia com mesmo seed, divergencia de sequencias com seeds diferentes, independencia de sub-streams derivados
- Status: Concluído

#### Tarefa 1.4 — IEventBus in-process sincrono

- User Story: Como Match Engine, quero publicar `EventoDePartida` num Event Bus desacoplado para que Stats, Debug e Presentation possam assinar eventos sem que a Match Engine precise conhece-los diretamente.
- Rastreabilidade: ADR-007, NFR-06, RN-06
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefa 1.2
- Criterios de aceite:
  - [x] Interface `IEventBus` declarada em `Core` com metodos `Publish<T>(T evento)` e `Subscribe<T>(Action<T> handler)`
  - [x] Implementacao `InProcessEventBus` executa handlers sincronamente no mesmo thread do publicador (sem filas, sem tasks, sem channels)
  - [x] Um mesmo tipo de evento pode ter multiplos assinantes; todos sao chamados na ordem de registro
  - [x] Publicar evento sem assinante registrado nao lanca excecao
  - [x] Assinante pode ser removido via `Unsubscribe<T>(Action<T> handler)` sem afetar os demais
  - [x] Testes unitarios cobrem: publicar sem assinante, um assinante, multiplos assinantes, ordem de chamada, remocao de assinante
- Status: Concluído

---

### AREA 3 — Modulo World (entidades permanentes)

#### Tarefa 1.5 — Entidade Clube

- User Story: Como DataLoader e como Season, quero uma entidade `Clube` imutavel representando um clube permanente para que dados carregados de JSON sejam tipados, validados e reutilizados em multiplas temporadas sem risco de mutacao acidental.
- Rastreabilidade: RF-26, RN-23, full_domain_model.md secao 2.1
- Estimativa: 1 ponto | Atribuicao: Dev 1
- Dependencias: Tarefa 1.2
- Criterios de aceite:
  - [x] `Clube` e um `record` imutavel em `World` com propriedades: `ClubeId Id`, `string Nome`, `string Pais`, `string Sigla`, `string Cores`, `EstadioId EstadioId`, `IReadOnlyList<string> Competicoes`
  - [x] `Clube` nao tem setters publicos; toda construcao e via construtor ou with-expression
  - [x] Projeto `World` referencia apenas `Core`
  - [x] Testes unitarios cobrem: igualdade estrutural de dois `Clube` com mesmo `Id`, diferenca quando `Id` difere
- Status: Concluído

#### Tarefa 1.6 — Entidade Jogador

- User Story: Como DataLoader e como Draft System, quero uma entidade `Jogador` imutavel com atributos tecnicos, fisicos e mentais para que a Utility AI consuma atributos sem conhecer identidade do jogador e o Draft possa sortear candidatos por posicao.
- Rastreabilidade: RF-26, RN-02, RN-03, RN-23, full_domain_model.md secao 2.2
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefa 1.5
- Criterios de aceite:
  - [x] `Jogador` e um `record` imutavel em `World` com propriedades: `JogadorId Id`, `string Nome`, `int Idade`, `string Nacionalidade`, `Posicao PosicaoPrincipal`, `IReadOnlyList<Posicao> PosicoesSecundarias`, `AtributosTecnicos Tecnicos`, `AtributosFisicos Fisicos`, `AtributosMentais Mentais`, `ClubeId ClubeOrigem`
  - [x] `Posicao` e um enum cobrindo: Goleiro, Zagueiro, LateralDireito, LateralEsquerdo, VolanteDefensivo, Meia, MeiaAtacante, PontaDireita, PontaEsquerda, CentroAvante
  - [x] `AtributosTecnicos`, `AtributosFisicos`, `AtributosMentais` sao `record` com atributos numericos (int, intervalo 1-99 documentado); nao ha propriedade `Overall` em nenhum deles (RN-03)
  - [x] `ClubeOrigem` e apenas referencia para exibicao; comentario de codigo documenta que nao determina Draft
  - [x] Testes unitarios cobrem: construcao valida, ausencia de `Overall` (verificar via reflexao que nenhuma propriedade tem esse nome)
- Status: Concluído

#### Tarefa 1.7 — Entidade Estadio

- User Story: Como DataLoader e como World, quero uma entidade `Estadio` imutavel para que informacoes de estadio sejam carregadas de JSON e associadas a clubes sem acoplamento a dados embutidos no codigo.
- Rastreabilidade: RF-26, RN-23, full_domain_model.md secao 2.3
- Estimativa: 1 ponto | Atribuicao: Dev 1
- Dependencias: Tarefa 1.5
- Criterios de aceite:
  - [x] `Estadio` e um `record` imutavel em `World` com propriedades: `EstadioId Id`, `string Nome`, `string Cidade`, `int Capacidade`, `DimensoesLogicas Dimensoes`
  - [x] `DimensoesLogicas` e um `record` com `int ComprimentoLogico` e `int LarguraLogica` (unidade abstrata da Match Engine, nao metros reais)
  - [x] Testes unitarios cobrem: construcao valida e igualdade estrutural
- Status: Concluído

#### Tarefa 1.8 — Entidade CompetitionConfig e KnockoutRules

- User Story: Como Competition System, quero uma entidade `CompetitionConfig` declarativa para que toda regra de competicao (rodadas, desempate, prorrogacao, penaltis) seja lida de arquivo externo e nenhuma regra especifica de competicao esteja embutida no codigo.
- Rastreabilidade: RF-26, RN-20, RN-22, RN-23, full_domain_model.md secao 2.4
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefa 1.5
- Criterios de aceite:
  - [x] `CompetitionConfig` e um `record` imutavel em `World` com propriedades: `string Nome`, `FormatoCompetição Formato`, `int NumeroRodadas`, `int NumeroParticipantes`, `IReadOnlyList<string> CriteriosDesempate`, `KnockoutRules KnockoutRules`, `int ClassificadosPorFase`
  - [x] `FormatoCompeticao` e um enum: `PontosCorridos`, `MataMataPuro`, `GruposMaisMatamate`
  - [x] `KnockoutRules` e um `record` com: `bool TemProrrogacao`, `bool TemPenaltis`, `bool GolForaDesempata` — sendo que `GolForaDesempata` deve sempre ser `false` no MVP (RN-22); documentado via comentario XML
  - [x] Nao existe nenhuma regra especifica de nome de competicao hardcoded dentro de `CompetitionConfig` ou `KnockoutRules`
  - [x] Testes unitarios cobrem: construcao valida, verificacao de que `GolForaDesempata = false` e respeitado no MVP
- Status: Concluído

---

### AREA 4 — Modulo DataLoader

#### Tarefa 1.9 — Parser e validador de Clube (JSON)

- User Story: Como sistema de inicializacao, quero que o DataLoader leia e valide o arquivo JSON de clubes para que erros de dados (campos ausentes, tipos invalidos) sejam reportados imediatamente com mensagem clara, sem deixar o sistema iniciar com dados corrompidos.
- Rastreabilidade: RF-26, RF-27, RN-23
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefas 1.4, 1.5
- Criterios de aceite:
  - [x] `ClubeLoader` le arquivo JSON cujo path e injetado (nao hardcoded); usa `System.Text.Json` sem dependencia externa
  - [x] Retorna `Result<IReadOnlyList<Clube>>` — nunca lanca excecao para erros de validacao de dados
  - [x] Valida: `id` presente e nao-vazio, `nome` presente, `pais` presente, `sigla` presente com 2-4 caracteres, `estadioId` referencia valida (nao nulo)
  - [x] Erro de campo ausente retorna mensagem no formato `"Clube[{index}]: campo '{campo}' e obrigatorio"` (fail-fast RF-27)
  - [x] Testes unitarios cobrem: JSON valido, campo `nome` ausente, `id` duplicado entre dois clubes, arquivo nao encontrado
- Status: Concluído

#### Tarefa 1.10 — Parser e validador de Jogador (JSON)

- User Story: Como sistema de inicializacao, quero que o DataLoader leia e valide o arquivo JSON de jogadores para que atributos invalidos ou jogadores sem posicao definida sejam detectados antes de qualquer Draft ser executado.
- Rastreabilidade: RF-26, RF-27, RN-23
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefas 1.6, 1.9
- Criterios de aceite:
  - [x] `JogadorLoader` le arquivo JSON cujo path e injetado; usa `System.Text.Json`
  - [x] Retorna `Result<IReadOnlyList<Jogador>>`
  - [x] Valida: `id` presente, `nome` presente, `posicaoPrincipal` e um valor valido do enum `Posicao`, atributos numericos no intervalo 1-99
  - [x] Nao existe campo `Overall` no JSON nem no objeto carregado (RN-03)
  - [x] Erro retorna mensagem identificando `Jogador[{index}]` e o campo invalido
  - [x] Testes unitarios cobrem: JSON valido com multiplos jogadores, atributo fora do intervalo, posicao invalida (string nao mapeada para enum), campo `nome` ausente
- Status: Concluído

#### Tarefa 1.11 — Parser e validador de Estadio (JSON)

- User Story: Como sistema de inicializacao, quero que o DataLoader leia e valide o arquivo JSON de estadios para que um clube nao fique com referencia a estadio inexistente.
- Rastreabilidade: RF-26, RF-27, RN-23
- Estimativa: 1 ponto | Atribuicao: Dev 1
- Dependencias: Tarefas 1.7, 1.9
- Criterios de aceite:
  - [x] `EstadioLoader` le arquivo JSON cujo path e injetado; retorna `Result<IReadOnlyList<Estadio>>`
  - [x] Valida: `id` presente, `nome` presente, `capacidade` > 0, `dimensoes` presente com valores > 0
  - [x] Testes unitarios cobrem: JSON valido, capacidade zero ou negativa, ausencia de `id`
- Status: Concluído

#### Tarefa 1.12 — Parser e validador de CompetitionConfig (JSON)

- User Story: Como Competition System, quero que o DataLoader leia e valide os arquivos JSON de configuracao de competicao para que regras de Brasileirao, Copa do Brasil e Libertadores sejam declarativas e verificadas antes da temporada iniciar.
- Rastreabilidade: RF-26, RF-27, RN-20, RN-22, RN-23
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefas 1.8, 1.9
- Criterios de aceite:
  - [x] `CompetitionConfigLoader` le arquivo JSON cujo path e injetado; retorna `Result<IReadOnlyList<CompetitionConfig>>`
  - [x] Valida: `nome` presente, `formato` mapeavel para `FormatoCompeticao`, `numeroRodadas` > 0, `knockoutRules.golForaDesempata` deve ser `false` (RN-22 — se vier `true` no arquivo, loader retorna erro explicando a restricao)
  - [x] Testes unitarios cobrem: JSON valido (Brasileirao pontos corridos), `formato` invalido, `golForaDesempata: true` rejeitado com mensagem clara
- Status: Concluído

#### Tarefa 1.13 — WorldLoader: orquestrador de carregamento com fail-fast

- User Story: Como sistema de inicializacao (App), quero um ponto de entrada unico `WorldLoader` que carregue todos os dados de mundo em sequencia e retorne ou o mundo completo ou uma lista consolidada de erros, para que qualquer dado ausente ou invalido impeca a temporada de iniciar com mensagem clara ao usuario.
- Rastreabilidade: RF-27, RN-23, ADR-004
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefas 1.9, 1.10, 1.11, 1.12
- Criterios de aceite:
  - [x] `WorldLoader` recebe um objeto `WorldDataPaths` com os caminhos dos quatro arquivos JSON (`clubes`, `jogadores`, `estadios`, `competitionConfigs`)
  - [x] Executa os quatro loaders em sequencia; coleta todos os erros antes de retornar (nao para no primeiro erro — coleta tudo para uma experiencia de usuario completa)
  - [x] Retorna `Result<WorldData>` onde `WorldData` agrega `IReadOnlyList<Clube>`, `IReadOnlyList<Jogador>`, `IReadOnlyList<Estadio>`, `IReadOnlyList<CompetitionConfig>`
  - [x] Valida referencias cruzadas: todo `Clube.EstadioId` deve referenciar um `Estadio` existente no conjunto carregado
  - [x] Valida que existem ao menos 20 clubes e ao menos 400 jogadores (minimo para 20 clubes × 20 jogadores = pool de Draft)
  - [x] Se qualquer validacao falhar, retorna `Result.Failure` com todos os erros coletados concatenados
  - [x] Testes unitarios cobrem: todos os arquivos validos, arquivo de clubes ausente, referencia de estadio inexistente, pool de jogadores insuficiente
- Status: Concluído

---

### AREA 5 — Fixtures e Testes

#### Tarefa 1.14 — Fixtures JSON de dados de exemplo

- User Story: Como desenvolvedor de testes, quero arquivos JSON de dados de exemplo validos e minimalistas para que os testes de DataLoader e futuros testes de integracao tenham uma base reproduzivel sem depender de dados reais de producao.
- Rastreabilidade: RF-26, RN-23, ADR-008
- Estimativa: 2 pontos | Atribuicao: Dev 1
- Dependencias: Tarefas 1.5, 1.6, 1.7, 1.8
- Criterios de aceite:
  - [x] Pasta `Tests/Fixtures/` contem: `clubes.json` (minimo 20 clubes), `jogadores.json` (minimo 440 jogadores — 22 por clube para cobrir pool de Draft com margem), `estadios.json` (minimo 20 estadios), `competition_configs.json` (3 configs: Brasileirao, Copa do Brasil, Libertadores)
  - [x] Os arquivos JSON sao validos segundo os schemas esperados pelos loaders
  - [x] Todos os `EstadioId` referenciados em clubes existem no arquivo de estadios
  - [x] Jogadores cobrem todas as posicoes do enum `Posicao` (nao ha posicao sem nenhum representante)
  - [x] Os tres `CompetitionConfig` de fixtures tem `knockoutRules.golForaDesempata: false`
  - [x] Um arquivo `clubes_invalidos.json` contem ao menos um clube com campo `nome` ausente (para testes negativos)
- Status: Concluído

#### Tarefa 1.15 — Testes unitarios e de integracao dos modulos Core, World e DataLoader

- User Story: Como desenvolvedor, quero uma suite de testes xUnit cobrindo os tres modulos produzidos nesta sprint para que regressoes sejam detectadas automaticamente e a rastreabilidade a RF/RN seja documentada nos nomes dos testes.
- Rastreabilidade: RF-26, RF-27, RN-23, RN-29, RN-30, ADR-008
- Estimativa: 3 pontos | Atribuicao: Dev 1
- Dependencias: Tarefas 1.2, 1.3, 1.4, 1.5, 1.6, 1.7, 1.8, 1.9, 1.10, 1.11, 1.12, 1.13, 1.14
- Criterios de aceite:
  - [x] Todos os testes descritos nos criterios de aceite das tarefas 1.2 a 1.13 estao implementados e passam (`dotnet test` verde)
  - [x] Nomes de teste seguem o padrao `[Metodo]_[Cenario]_[ResultadoEsperado]` com referencia ao requisito no nome ou comentario (`// RF-27`, `// RN-29`)
  - [x] Teste de determinismo do `RandomEngine`: dado seed `42`, sequencia de 100 chamadas `NextInt(0, 100)` produz vetor identico em duas execucoes independentes
  - [x] Teste de independencia de sub-streams: derivar `"contexto-a"` e `"contexto-b"` do mesmo seed produz sequencias diferentes entre si
  - [x] Teste de integracao `WorldLoader`: carrega fixtures validos e retorna `WorldData` com 20 clubes, 440 jogadores, 20 estadios, 3 configs
  - [x] Teste de integracao `WorldLoader`: fixtures com clube apontando para estadio inexistente retorna `Result.Failure` com mensagem identificando o clube e o `EstadioId` invalido
  - [x] `dotnet test` passa inteiramente com `0` testes ignorados e `0` falhas
- Status: Concluído

---

## Caminho Critico

```
1.1 (Solution)
  └── 1.2 (Tipos-base)
        ├── 1.3 (RandomEngine)          ← sem dependentes nesta sprint
        ├── 1.4 (EventBus)              ← sem dependentes nesta sprint
        ├── 1.5 (Clube)
        │     ├── 1.6 (Jogador)
        │     ├── 1.7 (Estadio)
        │     └── 1.8 (CompetitionConfig)
        │           └── 1.9 (ClubeLoader)
        │                 ├── 1.10 (JogadorLoader)
        │                 ├── 1.11 (EstadioLoader)
        │                 └── 1.12 (CompetitionConfigLoader)
        │                       └── 1.13 (WorldLoader)
        │                             └── 1.14 (Fixtures)
        │                                   └── 1.15 (Testes)
```

Caminho critico linear: 1.1 → 1.2 → 1.5 → 1.9 → 1.13 → 1.14 → 1.15.
Tarefas 1.3 e 1.4 (Core: RandomEngine e EventBus) podem ser desenvolvidas em paralelo apos 1.2.
Tarefas 1.6, 1.7 e 1.8 (World) podem ser desenvolvidas em paralelo apos 1.5.

## Riscos

| # | Risco | Impacto | Mitigacao |
|---|-------|---------|-----------|
| R-S1-01 | Schema JSON de `Jogador` (atributos) mal dimensionado agora gera retrabalho nas sprints 2-5 | Alto | Definir os atributos tecnicos/fisicos/mentais completos na Tarefa 1.6, revisando o modelo de dominio antes de fechar |
| R-S1-02 | Pool de fixtures insuficiente (menos de 400 jogadores) bloqueia testes de Draft na Sprint 2 | Medio | Tarefa 1.14 valida minimo de 440 jogadores; gerar com script se necessario |
| R-S1-03 | Grafo de referencias entre projetos criado errado em 1.1 exige refactor custoso | Medio | Revisar direcao de dependencias contra `architecture.md` seccao 6 antes de fechar 1.1 |
| R-S1-04 | ADR-004 em aberto sobre CSV: nao implementar CSV agora; DataLoader JSON e suficiente para o MVP | Baixo | Nenhuma acao necessaria nesta sprint — confirmar que `DataLoader` nao tem dependencia de CSV |

## Definicao de Pronto (Definition of Done)

Uma tarefa esta pronta quando:
- [ ] Implementacao compilada sem warnings
- [ ] Todos os criterios de aceite da tarefa verificados manualmente ou via teste automatico
- [ ] Testes unitarios associados passam (`dotnet test`)
- [ ] Nenhuma classe ou metodo novo quebra a direcao de dependencias definida em `architecture.md` secao 6

A sprint esta pronta quando:
- [ ] `dotnet build` retorna exit code 0 para toda a solution
- [ ] `dotnet test` retorna 0 falhas e 0 testes ignorados
- [ ] `WorldLoader` carrega fixtures validos sem erro
- [ ] `WorldLoader` rejeita dados invalidos com mensagem clara (fail-fast RF-27)
- [ ] Nenhuma entidade de `World` contem `Overall` como propriedade ou campo (RN-03)
- [ ] Nenhum modulo usa `new System.Random()` diretamente — toda aleatoriedade via `IRandomEngine` (RN-29)
- [ ] Os tres modulos (`Core`, `DataLoader`, `World`) nao contem nenhum dado embutido de clubes, jogadores ou estadios (RN-23)

---

---

## Bugs Corrigidos (pós-Sprint 1)

12 bugs identificados pelo Bug Finder foram corrigidos em 2026-07-21:

| # | Gravidade | Bug | Arquivo | Correção |
|---|-----------|-----|---------|----------|
| 1 | 🔴 Crítico | RandomEngine.Derive quebra determinismo (viola RN-30) | `src/Core/RandomEngine.cs` | Substituído `_random.Next()` por HMACSHA256(BitConverter.GetBytes(_seed)) + contextKey |
| 2 | 🔴 Crítico | JogadorLoader.GetInt32() sem catch causa crash em JSON malformado | `src/DataLoader/JogadorLoader.cs` | Criado `TryGetInt32()` + `LerAtributo()` com Result<T> |
| 3 | 🔴 Crítico | Idade com JSON null causa crash | `src/DataLoader/JogadorLoader.cs` | Verificação de `ValueKind` + `TryLoadIdade()` |
| 4 | 🟠 Alto | Atributos ausentes default 50 (viola RN-23) | `src/DataLoader/JogadorLoader.cs` | `LerAtributo()` retorna erro se campo ausente |
| 5 | 🟠 Alto | Validação de Overall case-sensitive | `src/DataLoader/JogadorLoader.cs` | `EnumerateObject()` com `OrdinalIgnoreCase` |
| 6 | 🟠 Alto | WorldLoader mínimo inconsistente (400 vs 440) | `tests/DataLoader/JogadorLoaderTests.cs` | Teste ajustado para `>= 400` |
| 7 | 🟠 Alto | ClubeLoader não valida Cores como obrigatório | `src/DataLoader/ClubeLoader.cs` | Adicionada validação com fail-fast |
| 8 | 🟡 Médio | CompetitionConfig aceita knockoutRules ausente para mata-mata | `src/DataLoader/CompetitionConfigLoader.cs` | Valida presença de knockoutRules + prorrogação/penaltis |
| 9 | 🟡 Médio | EventBus handler com exceção quebra cadeia | `src/Core/InProcessEventBus.cs` | Try-catch por handler |
| 10 | 🟡 Médio | Idade sem validação de range | `src/DataLoader/JogadorLoader.cs` | Adicionada validação 15-50 |
| 11 | 🟡 Médio | Atributos sem validação de domínio | `src/World/AtributosTecnicos.cs`, `AtributosFisicos.cs`, `AtributosMentais.cs` | Construtor com `ArgumentOutOfRangeException` |
| 12 | 🟡 Médio | Faltam testes de edge case para loaders | `tests/DataLoader/*.cs`, `tests/World/AtributosTests.cs` | Adicionados 20+ testes de edge case |

Segunda rodada de bugs (corrigidos em 2026-07-21):

| # | Gravidade | Bug | Arquivo | Correção |
|---|-----------|-----|---------|----------|
| 13 | 🔴 Crítico | EstadioLoader.GetInt32() crash em campo não-numérico | `src/DataLoader/EstadioLoader.cs` | Uso de `TryGetInt32()` do `JsonHelpers` com verificação de `ValueKind` antes de `GetInt32()` |
| 14 | 🟠 Alto | CompetitionConfigLoader.GetInt32()/GetBoolean() crash em tipos inválidos | `src/DataLoader/CompetitionConfigLoader.cs` | Uso de `TryGetInt32()` e `TryGetBoolean()` do `JsonHelpers` com validação de tipo |
| 15 | 🟠 Alto | JogadorLoader idade ausente default 25 (viola RN-23) | `src/DataLoader/JogadorLoader.cs` | `TryLoadIdade()` retorna `Result.Failure` se campo `'idade'` ausente (sem default fictício) |
| 16 | 🟡 Médio | EstadioLoader não valida IDs duplicados | `src/DataLoader/EstadioLoader.cs` | Adicionado `HashSet<string>` com verificação de duplicata |
| 17 | 🟡 Médio | EventBus.Subscribe aceita handler null | `src/Core/InProcessEventBus.cs` | `ArgumentNullException.ThrowIfNull(handler)` em `Subscribe` e `Unsubscribe` |
| 18 | 🟡 Médio | CompetitionConfigLoader não valida classificadosPorFase para GruposMaisMatamate | `src/DataLoader/CompetitionConfigLoader.cs` | Validação pós-leitura: se formato for GruposMaisMatamate e classificados ≤ 0, retorna erro |
| 19 | 🟡 Médio | JogadorLoader posicoesSecundárias inválidas são ignoradas silenciosamente (viola RF-27) | `src/DataLoader/JogadorLoader.cs` | Extraído `LoadPosicoesSecundarias()` com `Result`; retorna erro se `Enum.TryParse` falhar |

Terceira rodada de bugs (corrigidos em 2026-07-21):

| # | Gravidade | Bug | Arquivo | Correção |
|---|-----------|-----|---------|----------|
| 20 | 🟡 Médio | EventBus.Publish engole exceções silenciosamente | `src/Core/InProcessEventBus.cs` | `catch { }` substituído por `catch (Exception ex)` com `Console.Error.WriteLine` |
| 26 | 🟠 Alto | WorldLoader não valida CompetitionConfigs vazio | `src/DataLoader/WorldLoader.cs` | Adicionada validação `if (configs.Count == 0)` após checagem de pool |
| 27 | 🟡 Médio | RandomEngine.Shuffle sem teste de determinismo | `tests/Core/RandomEngineTests.cs` | Adicionado `Shuffle_MesmoSeed_MesmaOrdem()` |
| 28 | 🟡 Médio | Loaders sem teste de JSON malformado | `tests/DataLoader/ClubeLoaderTests.cs`, `EstadioLoaderTests.cs`, `CompetitionConfigLoaderTests.cs`, `JogadorLoaderTests.cs` | Adicionado `Load_JsonMalformado_RetornaErro()` para cada loader |

Quarta rodada de bugs (corrigidos em 2026-07-21):

| # | Gravidade | Bug | Arquivo | Correção |
|---|-----------|-----|---------|----------|
| 24 | 🔴 Crítico | TryGetInt32 crasha com números decimais | `src/DataLoader/JsonHelpers.cs`, `src/DataLoader/JogadorLoader.cs` | Substituído `element.GetInt32()` por `element.TryGetInt32(out value)` nativo do .NET 6+ |
| 25 | 🟠 Alto | Loaders crasham se raiz do JSON não for array | `src/DataLoader/JogadorLoader.cs`, `ClubeLoader.cs`, `EstadioLoader.cs`, `CompetitionConfigLoader.cs` | Verificação `doc.RootElement.ValueKind == JsonValueKind.Array` antes de enumerar |
| 26 | 🟠 Alto | Propriedades-array malformadas crasham via EnumerateArray() | `src/DataLoader/JogadorLoader.cs`, `ClubeLoader.cs`, `CompetitionConfigLoader.cs` | Verificação de `ValueKind == JsonValueKind.Array` antes de `EnumerateArray()` |
| 27 | 🟡 Médio | JogadorLoader aceita clubeOrigem vazio como válido | `src/DataLoader/JogadorLoader.cs` | Validação `string.IsNullOrWhiteSpace(clubeStr)` com fail-fast |
| 28 | 🟡 Médio | Loaders ignoram itens não-string em arrays silenciosamente (viola RF-27) | `src/DataLoader/ClubeLoader.cs`, `CompetitionConfigLoader.cs` | Verificação `ValueKind == JsonValueKind.String` no loop; retorna erro se não for |
| 29 | 🟡 Médio | JogadorLoader aceita nacionalidade vazia sem validação | `src/DataLoader/JogadorLoader.cs` | Validação `string.IsNullOrWhiteSpace(nac)` com fail-fast |

Quinta rodada de bugs (corrigidos em 2026-07-21):

| # | Gravidade | Bug | Arquivo | Correção |
|---|-----------|-----|---------|----------|
| 30 | 🔴 Crítico | GetString() crash em todos os loaders para campos string com tipo inválido | `src/DataLoader/JsonHelpers.cs`, `ClubeLoader.cs`, `EstadioLoader.cs`, `JogadorLoader.cs`, `CompetitionConfigLoader.cs` | Criado `TryGetString()` em `JsonHelpers.cs` com verificação de `ValueKind` antes de `GetString()`; substituídos 16 locais vulneráveis nos 4 loaders |
| 31 | 🟡 Médio | cidade em EstadioLoader aceita null e tipo inválido silenciosamente | `src/DataLoader/EstadioLoader.cs` | Substituído `cidProp.GetString() ?? ""` por `TryGetString()` com validação: campo presente mas null ou não-string → erro |

Sexta rodada de bugs (corrigidos em 2026-07-21):

| # | Gravidade | Bug | Arquivo | Correção |
|---|-----------|-----|---------|----------|
| 32 | 🟡 Médio | Enum.TryParse aceita string numérica em `posicaoPrincipal` | `src/DataLoader/JogadorLoader.cs:50` | Adicionado `|| !Enum.IsDefined(typeof(Posicao), posicao)` após `TryParse` |
| 33 | 🟡 Médio | Enum.TryParse aceita string numérica em `posicoesSecundarias` | `src/DataLoader/JogadorLoader.cs:143` | Adicionado `|| !Enum.IsDefined(typeof(Posicao), posSec)` após `TryParse` |
| 34 | 🟡 Médio | Enum.TryParse aceita string numérica em `formato` | `src/DataLoader/CompetitionConfigLoader.cs:40` | Adicionado `|| !Enum.IsDefined(typeof(FormatoCompeticao), formato)` após `TryParse` |

## Resumo

| Metrica | Valor |
|---------|-------|
| Total de tarefas | 15 (original) + 34 bugs corrigidos |
| Total de pontos estimados | 27 |
| Devs | 1 |
| Periodo | 2026-07-22 a 2026-08-04 |
| Testes originais | 48 |
| Testes adicionados (bugs) | 84 |
| Total de testes | 132 — todos passando |
| Proximo agente recomendado | Code Reviewer |
