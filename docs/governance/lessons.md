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
