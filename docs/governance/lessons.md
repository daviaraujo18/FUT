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
