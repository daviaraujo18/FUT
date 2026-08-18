# Lessons Learned — Fut Simulator

> Gerado em: 2026-07-29 | Sprints cobertas: 1, 2, 3
> Cada lição é um acréscimo não duplicado em iteration_N.md, quality/ ou ADRs.

---

## Sprint 2 — Season + Draft System

### L1 — Draft IA aleatória deve ser explicitamente posicional, não global

A RN-16 exige que a IA escolha aleatoriamente entre os 5 candidatos — sem usar atributos para decidir. A implementação inicial usou `RandomEngine.Next()` sobre o pool global, o que exigiu refatoração para isolar a escolha ao slot posicional correto. Lição: toda decisão da IA no Draft deve operar sobre o _conjunto candidato do slot_, não sobre o pool.

### L2 — Seed derivation por contexto exige identificador estável

Para garantir determinismo (RN-30), cada contexto (Draft, Partida) deriva um sub-stream do seed mestre via hash. A lição é que o identificador do contexto (ex.: `matchId`) deve ser **imutável e independente da ordem de execução** — IDs sequenciais baseados em ordem de iteração quebram o determinismo em execução paralela.

---

## Sprint 3 — Team Setup

### L3 — Algoritmo de matching bipartido em vez de greedy para problemas de alocação com constraints

Os Bugs 10 e 12 revelaram que a abordagem _greedy_ (alocar titulares primeiro, depois reservas) falha em cenários de posições escassas. A correção substituiu por emparelhamento bipartido (algoritmo de Kuhn/augmenting path) sobre todos os 20 slots simultaneamente. **Lição:** para problemas de alocação com constraints de compatibilidade entre N itens e M slots, comece com matching bipartido — greedy parece mais simples mas produz bugs sutis de borda.

### L4 — Testes de bit pattern em seed derivation

Bug 11 (bits 31/63 estruturalmente zerados) mostrou que `NextInt(0, int.MaxValue)` fixa o bit mais significativo em zero. Testes estatísticos (distribuição) não pegam esse tipo de erro — apenas testes de **bit pattern** no valor derivado. **Lição:** toda derivação de seed deve ter teste explícito que verifica a estrutura de bits, não apenas a distribuição estatística.

### L5 — Validar construtores contra default(struct)

Bug 9 (`default(Escalacao)` causando NRE) mostrou que `readonly record struct` em C# tem construtor padrão que zera todos os campos — inclusive `JogadorId[]` que fica `null`. **Lição:** toda struct de domínio com arrays deve ter validação defensiva nos validadores contra `default(T)`, pois o compilador não protege contra isso.

### L6 — ADR-006 compliance precisa de verificação em code review

Bug 5 (uso de SHA256 em vez de RandomEngine) mostrou que mesmo com ADR-006 explícito, o desenvolvedor pode inadvertidamente usar uma fonte de aleatoriedade não-coordenada. **Lição:** code review deve incluir verificação explícita de que todo `new Random()`, `Guid.NewGuid()`, hash criptográfico ou similar é intencional e aprovado — o padrão é _sempre_ usar `RandomEngine`. Considere adicionar análise estática ou wrapper que impeça instanciação de `System.Random`.

---

## Gerais

### L7 — Bug Finder adversarial é altamente eficaz para domínios com muitas invariantes

As 5 rodadas de Bug Finder na Sprint 3 encontraram 12 bugs, incluindo 2 críticos e 4 altos. O custo de cada rodada foi baixo comparado ao custo de encontrar esses bugs em produção/testes manuais. **Lição:** manter Bug Finder como etapa obrigatória do pipeline, especialmente nas sprints de Match Engine (Sprints 4-6) onde as invariantes são mais complexas.

### L8 — Quality reports versionados (v1 a v5) permitem rastrear regressão

A estratégia de versionar relatórios de qualidade (`bug_report_iteration_3_bug_finder_v{N}.md`) permitiu rastrear exatamente quando cada bug foi introduzido e quando foi corrigido. **Lição:** manter esse padrão de versionamento para todas as sprints futuras.

### L9 — `record struct` com campo `Dictionary<string, object>` não tem igualdade por valor real

Na Sprint 4, `EventoDePartida` é um `readonly record struct` cujo campo `Metadata` é `Dictionary<string, object>?`. Testes de determinismo (`DeterminismoTests.cs`) que comparavam eventos inteiros com `Assert.Equal(evento1, evento2)` falhavam mesmo com conteúdo logicamente idêntico, porque o `Equals` gerado para `record struct` delega a `Dictionary.Equals`, que é **referência**, não valor — duas execuções independentes produzem instâncias de dicionário distintas. **Lição:** ao comparar `record struct`/`record` que contenham coleções mutáveis não-value-equatable (`Dictionary`, `List` sem override), comparar campo a campo (excluindo a coleção) ou usar comparadores de conteúdo dedicados — nunca assumir que `Assert.Equal`/`==` no tipo composto refletirá igualdade estrutural completa.

### L10 — `src/Debug/Debug.csproj` referenciado no `.sln` mas ausente do repositório

Ao implementar a Tarefa 6.1 (Sprint 6), `dotnet build FutSimulator.sln` falhou com `MSB3202: arquivo de projeto não encontrado` para `src/Debug/Debug.csproj` — o `.sln` já lista o projeto `Debug` (provavelmente reservado desde a criação inicial da solution, Sprint 1), mas a pasta `src/Debug/` não existe fisicamente no repositório ainda. **Solução:** builds/testes isolados por projeto (`dotnet build tests/Tests.csproj`, que só restaura os projetos referenciados por `ProjectReference`) funcionam normalmente e não são afetados. **Lição:** até a Tarefa 6.4 criar `src/Debug/Debug.csproj` de fato, `dotnet build`/`dotnet test` no nível do `.sln` completo falhará — use os `.csproj` individuais (`tests/Tests.csproj` cobre toda a suíte de testes) como alternativa válida enquanto esse projeto não existir.

> **Resolução (2026-07-31, Tarefa 6.4):** `src/Debug/Debug.csproj` foi criado de fato (mesmo padrão de `Stats.csproj`: `ProjectReference` para Core, Season, MatchEngine), junto com `src/Debug/DebugInspector.cs` e `src/Debug/IEventBusSubscriber.cs`. `dotnet build FutSimulator.sln` completo agora compila com sucesso (0 erros). Débito **resolvido** — registro mantido acima por histórico, não removido.

### L11 — `EventoDePartida.TimestampTick` não carrega um flag de 1º/2º tempo e usa bases temporais distintas conforme o tipo de evento

Na Tarefa 6.5 (`EventLogFormatter`), ao derivar "minuto + tempo (1T/2T)" apenas de `TimestampTick`, foi confirmado em `MatchController.cs` que eventos de jogo corrido usam `TempoDecorridoSegundos * 1000L` (reseta a cada tempo, conforme `Clock.AvancarTick`), enquanto eventos de prorrogação/pênaltis (`InicioProrrogacao`, `FimProrrogacao`, `InicioPenaltis`, `FimPenaltis`) usam `TempoRealSegundos * 1000L` (acumulado, nunca reseta) — duas semânticas diferentes no mesmo campo. Além disso, como `EventoDePartida` não serializa o flag `Clock.PrimeiroTempo`, eventos do 1º tempo durante o acréscimo (`TempoDecorridoSegundos >= 2700s`, antes da virada oficial) são estruturalmente indistinguíveis de eventos do início do 2º tempo por timestamp puro. **Lição:** qualquer consumidor read-only do log de eventos (Debug, Stats, replay) que precise reconstruir "em que tempo/fase da partida" um evento ocorreu deve tratar `TimestampTick` por **tipo de evento**, não com uma fórmula única — e assumir que a ambiguidade de acréscimo do 1º tempo é uma limitação conhecida do modelo de dados atual (não corrigida nesta tarefa, pois exigiria adicionar um campo novo a `EventoDePartida`, fora do escopo P/2 pontos da Tarefa 6.5). Relevante para a Tarefa 6.6 (replay determinístico), que também consome o log completo de eventos.

### L12 — Testes com seed de RNG fixo e múltiplos "gates" de probabilidade em sequência são frágeis a qualquer recalibração de coeficientes

Na Tarefa 6.10a (Sprint 6), o teste `ProcessarFalta_SegundoAmarelo_ExpulsaJogador` usava um valor de agressividade (70) cuja probabilidade de falta (`FoulDetector.DetectarFalta`), com o seed fixo 42, ficava abaixo do draw real do RNG — o teste falhava não porque a lógica de expulsão por segundo amarelo (`CardSystem.AplicarCartao`) estivesse incorreta, mas porque o método `ProcessarFalta` retorna cedo (`return false`) quando a falta não é detectada, nunca chegando a avaliar o cartão. Um teste irmão com agressividade=90 (prob. mais alta) já passava com o mesmo seed. **Lição:** ao escrever testes de integração que dependem de um "gate" de probabilidade anterior (aqui, detecção de falta) para exercitar a lógica realmente sob teste (aqui, expulsão por segundo amarelo), use valores de atributo que tornem esse gate anterior o mais determinístico possível (agressividade alta, ex. 90+) e adicione uma asserção explícita sobre o gate (`Assert.True(falta, ...)`) — nunca assuma implicitamente que o gate vai passar só porque outro teste com parâmetros parecidos passa. Qualquer recalibração futura de coeficientes de probabilidade (Rules Engine) pode reabrir esse tipo de falha silenciosa em testes que não isolam o gate explicitamente.

### L13 — Asserções negativas sobre ausência de eventos raros em N seeds fixos são inerentemente frágeis a recalibração

O teste `T5_13GapTests.Integracao_TiposDeEvento_9TiposAparecem_AoLongoDeMultiplasPartidas` continha duas asserções extras (`Assert.DoesNotContain`) afirmando que uma configuração de atributos "agressiva" nunca produziria evento de `Penalti` em 60 seeds, e vice-versa para a configuração "forte vs. fraco" nunca produzir `CartaoVermelho`. Essas asserções não decorriam do requisito funcional real (AC 13k exige apenas que os 9 tipos de evento apareçam na união de múltiplas configurações/partidas) — eram uma coincidência observada durante uma sessão de calibração anterior, congelada em teste. Após a Tarefa 6.10a recalibrar o peso de agressividade em `FoulDetector`/`CardSystem`, a configuração "agressiva" passou a produzir `Penalti` em pelo menos uma das 60 seeds, quebrando a asserção negativa sem que houvesse qualquer regressão funcional real. **Lição:** testes de integração estatística sobre eventos probabilísticos devem afirmar apenas o que o requisito exige (aqui, presença dos 9 tipos na união das configurações) — nunca "seguridade" sobre a ausência de um evento raro-mas-possível ao longo de N seeds, pois isso acopla o teste a uma coincidência de calibração que qualquer ajuste futuro de coeficientes pode legitimamente quebrar.

### L14 — Fixtures de teste que chamam `ClubeParticipanteId.New()` (GUID) duas vezes para "duas execuções da mesma partida" introduzem não-determinismo artificial no `ClubeId` dos eventos

Na Tarefa 6.6 (`DeterminismoReplayTests`), o helper `CriarSetupPartida` (mesmo padrão já usado em `DeterminismoTests.cs` da Sprint 4 e `KnockoutRulesHandlerTests.cs` da Sprint 5) gera `MandanteId`/`VisitanteId` via `ClubeParticipanteId.New()`, que usa `Guid.NewGuid()` — não-determinístico por design (identidade de instância de partida, não semente de RNG). Como os testes de replay chamam o helper duas vezes (uma por "execução" da mesma partida lógica), cada chamada recebia GUIDs de clube novos e diferentes. Isso passou despercebido em `DeterminismoTests.cs` porque suas comparações mais fortes (`EventosCompletosSaoIguais`) usavam poucas seeds de partidas de tempo normal curtas, onde a chance de o `ClubeId` divergir em um evento comparado era baixa; ao escrever a suíte de mata-mata da Tarefa 6.6 (prorrogação + pênaltis, partidas bem mais longas, muito mais eventos de bola parada com `ClubeId` preenchido), a divergência apareceu em 3 de 5 seeds testadas. **Lição:** ao construir fixtures para testes de determinismo/replay que comparam duas (ou mais) "execuções da mesma partida", qualquer identificador gerado por GUID/aleatoriedade não-semeada (`Guid.NewGuid()`, `New()` sem parâmetro de seed) deve ser gerado **uma única vez** e reutilizado em todas as execuções comparadas — nunca regerado a cada chamada do helper de setup, mesmo que os parâmetros de seed (`matchSeed`, `randomSeed`) sejam idênticos. Esse é um bug de fixture de teste, não de engine; passou despercebido por múltiplas sprints (Sprint 4 e 5) só não gerou falso-negativo grave porque os cenários testados até então não exercitavam o suficiente os eventos que carregam `ClubeId`.

### L15 — Assinantes de vida longa do `EventBus` devem sempre segmentar por `MatchId`, nunca assumir "log de uma única partida"

Ao final da Tarefa 6.9 (Sprint 6), múltiplas rodadas de Bug Finder sobre `Stats`/`Debug` encontraram a mesma causa raiz repetida sob formas diferentes: `EstatisticaAggregator.DerivarEstatisticasClubes` (gols contra, depois posse — inclusive sob eventos intercalados de partidas concorrentes e fora de ordem cronológica de chegada), `EstatisticaAggregator.DerivarEstatisticasJogadores` (minutos jogados travados em 90, nunca somados) e `DebugInspector` (decisões de partidas concorrentes misturadas nas consultas por tick/jogador/tipo de ação) — todos desenhados corretamente como assinantes read-only de vida longa do `IEventBus` (RN-09, ADR-007, uso natural para agregação de temporada), mas com lógica de agregação que assumia implicitamente "o log acumulado é de uma única partida". Essa premissa nunca foi verdadeira em geral e ficou provadamente falsa a partir da Tarefa 6.7 (`Task.WhenAll`, ADR-005: partidas de uma rodada rodam concorrentemente e publicam no mesmo `EventBus` compartilhado). A correção estrutural (ADR-009) foi adicionar `MatchId` a `EventoDePartida`/`MatchState` e reescrever cada agregação para agrupar por `MatchId` antes de qualquer cálculo que dependa de estado/ordem entre eventos. **Lição:** qualquer módulo que consome `EventoDePartida` via `IEventBus` de forma acumulativa/de vida longa (mais de uma partida no mesmo assinante — o padrão natural para Stats/Debug/SeasonRecords) deve **sempre** segmentar por `MatchId` antes de agregar, nunca assumir "log de partida única", mesmo que os testes originais da tarefa (fixture de 1 partida) passem — o Bug Finder deve testar explicitamente o cenário de múltiplas partidas (sequenciais, concorrentes e intercaladas) para qualquer assinante desse tipo introduzido a partir de agora.

---

## Sprint 7 — Competition System (lição de processo)

### L16 — [Processo] "Zero débito técnico"/"100% concluído" nunca deve ser escrito antes de confirmar que a rodada final de Bug Finder já rodou e foi triada

Ao fechar a Sprint 7, a seção "Débitos Técnicos" de `iteration_7.md` foi escrita afirmando "Sprint 7 encerrada sem débito técnico novo" antes de a rodada de sign-off do Bug Finder ter sido conferida — essa rodada, na sequência, reportou um achado 🟡 Médio real e pendente (`CalendarioBrasileiraoGenerator` com `NumeroClubes = 20` hardcoded em vez de `config.NumeroParticipantes`, violando RN-20/NFR-10). O bug técnico em si foi corrigido no mesmo dia (ver `iteration_7.md`, Tarefa 7.2), mas o problema de processo é distinto do bug: a documentação de fechamento afirmou um estado ("zero débito") sem que o passo que o verificaria de fato — o sign-off do Bug Finder — já tivesse concluído. É o mesmo padrão de causa raiz (não técnica, de disciplina documental) já visto na Sprint 5 (DoD com checklist 100% desmarcado apesar do corpo do documento afirmar "Concluída") e na Sprint 6 (checkboxes do DoD desatualizados em `[ ]` apesar do código já comprovar conclusão) — nesses dois casos a documentação estava **atrasada** em relação ao código; na Sprint 7 o erro foi o inverso, a documentação **adiantada** em relação à verificação. **Lição:** a seção de "Débitos Técnicos"/DoD de qualquer `iteration_N.md` só pode afirmar "zero débito" ou "100% concluído" **depois** que a rodada final de Bug Finder (sign-off) já rodou e seus achados (se houver) já foram triados — nunca antes, mesmo que todas as tarefas individuais já estejam com checkbox `[x]`. Se a seção precisar ser escrita antes por sequenciamento de processo, deve conter uma nota explícita de "pendente de confirmação pós-Bug Finder" em vez de uma afirmação categórica, e ser revisada assim que o sign-off concluir — independentemente de o achado, se houver, ser corrigido no mesmo dia.

---

## Sprint 8 — Full Season Loop + Persistence (lições de arquitetura e processo)

### L17 — [Processo/Arquitetura] Mecanismo pronto e testado ≠ funcionalidade utilizável; "sem consumidor real" é uma decisão de sequenciamento a registrar explicitamente, não um vazio a esconder

Ao fechar a Sprint 8, `SeasonSaveService`/`SeasonLoadService`/`SeasonCalendario.ReconstruirDeSnapshot` (Tarefas 8.7-8.12, corrigidos na Tarefa 8.15) estavam corretos e cobertos por testes adversariais — inclusive para o caso de mata-mata concorrente em múltiplos torneios — mas não são chamados em nenhum lugar de `CompositionRoot`/`AppHost`/`Program.cs`; e `SeasonLoopOrquestrador.ExecutarTemporadaCompleta` permanece atômico, sem nenhum ponto de pausa real exposto a um usuário de produção (débito já registrado na Tarefa 8.12). Avaliação do CTO ao fechamento: isso **não** é um débito de execução da Sprint 8 — é consequência estrutural de a Sprint 8 não ter, ainda, nenhum ponto de entrada interativo real (`Program.cs` roda apenas o modo headless; a primeira camada com um usuário de fato pausando entre rodadas para interagir é `Presentation.Text`, Sprint 10). Fiar save/load no `CompositionRoot` agora, sem consumidor, seria trabalho especulativo (YAGNI) sobre uma interface que ainda não se sabe a forma exata. **Lição:** quando uma sprint entrega um mecanismo de domínio tecnicamente completo e testado mas sem nenhum ponto de entrada de produção que o invoque, isso deve ser explicitamente registrado como "sequência natural, aguardando consumidor real" (com a sprint específica que introduzirá esse consumidor nomeada) — nunca deixado como item ambíguo de "débito técnico genérico" que soa como falha de execução. A responsabilidade de amarrar o mecanismo ao ponto de entrada deve ser adicionada explicitamente ao escopo da sprint que introduz esse consumidor (aqui: Sprint 10, `Presentation.Text` — não Sprint 9, que não tem nenhum ponto de entrada interativo próprio).

### L18 — [Arquitetura] Mudança de `schemaVersion` sem migração é aceitável apenas antes do lançamento — e essa fronteira precisa estar em documento, não na memória de quem decidiu

A Tarefa 8.15 incrementou `SchemaVersion.Atual` de 1 para 2 (cobertura de mata-mata) sem escrever nenhum código de migração, decisão correta para um projeto solo ainda não lançado, mas que só é obviamente correta enquanto essa condição ("não lançado, sem saves de usuário reais") permanecer verdadeira. Sem um registro formal, essa mesma decisão poderia ser repetida displicentemente após o lançamento, quebrando saves reais de usuários. **Lição:** toda decisão de "breaking change aceitável sem migração porque ainda não há usuários reais" deve ser registrada como política formal (ver addendum de ADR-003, `docs/architecture/decisions.md`) com a condição de expiração explícita ("até o lançamento") — não apenas como uma nota de rodapé da tarefa que a tomou.

---

## Sprint 9 — Estatísticas Finais + Encerramento de Temporada (corolário de arquitetura)

### L19 — [Arquitetura] Corolário de L17: dar um consumidor real a um mecanismo não basta — é preciso confirmar que TODA a cadeia de fiação de dependências compartilha as mesmas instâncias, não pares paralelos desconectados

A Tarefa 9.7 aplicou L17 corretamente — `Debug` (`DebugInspector`/`EventLogFormatter`) ganhou seu primeiro consumidor real de produção (`RelatorioDebugTemporada`, chamado de fato por `SeasonLoopOrquestrador`/`AppHost`), fechando o gap aberto desde a Sprint 6. Mesmo assim, uma rodada de Bug Finder pós-fechamento (BF9-13) encontrou que `CompositionRoot.Build` assinava `EstatisticaAggregator`/`DebugInspector` ao bus do `AppHost`, mas `SeasonLoopOrquestrador` (via `CriarSeasonLoopOrquestrador()` e, sobretudo, `IniciarNovaTemporada`) criava outro bus/agregador/inspector internamente — dois conjuntos de instâncias desconectados coexistindo. Qualquer consumidor lendo `AppHost.EstatisticaAggregator`/`EventBus`/`InspectorDebug` receberia sempre um acumulador vazio no fluxo real de produção, apesar de todos os testes unitários passarem (cada teste, isoladamente, só exercitava um dos dois conjuntos). Ou seja: "ter um consumidor real que chama o mecanismo" não é suficiente — o mecanismo, o consumidor e todo ponto de exposição (`AppHost`, `CompositionRoot`, orquestrador, e qualquer caminho de rejogabilidade como `IniciarNovaTemporada`) precisam compartilhar literalmente as mesmas instâncias, com fonte única de verdade, mesmo após múltiplas execuções/rejogabilidades (RF-01). **Lição:** ao fechar o gap "mecanismo sem consumidor real" (L17), a verificação não termina em "existe uma chamada de produção" — deve incluir uma checagem explícita e testada (não apenas manual/documental) de que toda a cadeia de composição/DI (composition root → host → orquestrador → todo ponto de entrada alternativo, como reinício/rejogabilidade) resolve para as MESMAS instâncias compartilhadas, nunca conjuntos paralelos silenciosamente divergentes. Corrigido na Sprint 9 (fase de correção pós-fechamento, BF9-13) via fonte única de verdade em `SeasonLoopOrquestrador` (propriedades com setter privado) e `AppHost` encaminhando por propriedades computadas — nunca mantendo cópia própria.
