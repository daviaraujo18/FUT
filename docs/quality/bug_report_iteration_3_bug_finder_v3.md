# Bug Report V3 — Iteration 3: Regression Testing (Bugs 1–5, 8–9) + Exploração de Novas Áreas

> **Branch:** main/develop
> **Data:** 2026-07-28
> **Propósito:** Terceiro round de testes adversariais — (a) confirmar que as correções aplicadas pelo Code Specialist para os Bugs 1, 2, 3, 4, 5, 8 e 9 resolvem os problemas sem regressão; (b) explorar áreas ainda não cobertas nos rounds anteriores: `IAEscalacaoGenerator`, `IATeamIdentityGenerator`, `MatchSetupService` (derivação de seed), clamping de `TeamIdentity`.
> **Tarefas testadas:** 1 a 7 (todas da `iteration_3.md`)
> **Arquivos revisados:** `MatchSetupService.cs`, `Formacao.cs`, `Escalacao.cs`, `EscalacaoValidator.cs`, `IAEscalacaoGenerator.cs`, `IATeamIdentityGenerator.cs`, `PreMatchValidator.cs`, `TeamIdentity.cs`, `MatchSetupRequest.cs`, `ClubeParticipante.cs`, `FormacaoHelper.cs`, `CompatibilidadePosicional.cs`, `FormacaoValidator.cs`, `Elenco.cs`, `RandomEngine.cs`

---

## Resumo

| Métrica | Valor |
|---------|-------|
| Cenários de ataque testados | 21 |
| Bugs encontrados (novos) | 2 |
| 🔴 Crítico | 0 |
| 🟠 Alto | 1 |
| 🟡 Médio | 1 |
| 🟢 Baixo | 0 |
| ⚪ Info | 0 |
| Bugs anteriores confirmados corrigidos | 7 (Bugs 1, 2, 3, 4, 5, 8, 9) |
| Bugs anteriores ainda não corrigidos (fora de escopo) | 2 (Bugs 6, 7) |

---

## Bugs por Severidade

## 🟠 Bug 10 — `IAEscalacaoGenerator` usa seleção gulosa (greedy, "first-fit") sem priorizar compatibilidade exata, podendo falhar mesmo quando existe atribuição válida

- **Severidade:** 🟠 Alto
- **RF/RN violado:** RF-04, RF-05 (aplicado à IA), RN-27, RN-28
- **Arquivo:** `IAEscalacaoGenerator.cs:23-53`
- **Passos:**
  1. Para cada slot (titular e reserva, nesta ordem fixa definida por `FormacaoHelper`), o gerador executa `disponiveis.FirstOrDefault(j => exato || secundária || CompatibilidadePosicional.SaoCompativeis(...))` — a mesma condição `OR` trata exato, secundário e "compatível por tabela" com a **mesma prioridade**, sem tentar primeiro o jogador de posição exata.
  2. Considere a formação **4-3-3**, cujos slots titulares incluem, nesta ordem: `..., VolanteDefensivo (slot 5), Meia (slot 6), MeiaAtacante (slot 7), ...`.
  3. Pela tabela `CompatibilidadePosicional`: um jogador de posição principal `MeiaAtacante` é compatível com o slot `VolanteDefensivo` (`(VolanteDefensivo, MeiaAtacante) => true`, linha 24), mas um jogador de posição `VolanteDefensivo` **não** é aceito pelo slot `MeiaAtacante` (não há entrada `(MeiaAtacante, VolanteDefensivo)` — aliás, é o Bug 6 de assimetria, ainda em aberto).
  4. Monte um elenco de 20 jogadores para a 4-3-3 em que **não exista nenhum jogador de posição principal `VolanteDefensivo`**, mas existam **dois jogadores de posição `Meia`** (um deles "sobra") e **um jogador de posição `MeiaAtacante`** — todas as demais posições com exatamente 1 jogador por slot (composição plausível de um elenco real, onde a distribuição de posições não é perfeitamente 1:1 com os slots da formação escolhida).
  5. Ao processar o slot 5 (`VolanteDefensivo`), o `FirstOrDefault` encontra tanto o `Meia` "sobra" quanto o `MeiaAtacante` como candidatos compatíveis (ambos batem `SaoCompativeis(VolanteDefensivo, _)`). Dependendo da ordem de iteração do `HashSet<Jogador>` (que segue a ordem de inserção do `elenco` recebido), o gerador pode consumir o `MeiaAtacante` para o slot `VolanteDefensivo`.
  6. Ao chegar no slot 7 (`MeiaAtacante`), o único candidato remanescente que serviria (o `MeiaAtacante` original) já foi consumido; o `Meia` "sobra" não é aceito pelo slot `MeiaAtacante` da forma esperada sem o `MeiaAtacante` já ter sido usado — o slot fica sem candidato.
  7. O método retorna `Failure` com código `SEM_JOGADOR_PARA_SLOT`, **mesmo existindo uma atribuição válida** (o `Meia` extra deveria ter sido usado no slot `VolanteDefensivo` — ele é compatível com esse slot — liberando o `MeiaAtacante` para seu próprio slot exato).
- **Atual:** `IAEscalacaoGenerator.GerarEscalacao` pode retornar `Failure` de forma dependente da ordem de iteração do elenco, mesmo quando uma escalação válida existe, bloqueando totalmente a preparação de partida para o clube IA (RF-04/RF-05 falham para 100% dos clubes CPU nesse cenário).
- **Esperado:** O algoritmo deveria priorizar candidatos de posição exata (`PosicaoPrincipal == slot.Posicao`) antes de posições secundárias, e posições secundárias antes de compatibilidade ampla (`CompatibilidadePosicional`) — três passadas em ordem de restrição decrescente, ou um algoritmo de emparelhamento bipartido com backtracking (ex.: Hopcroft-Karp / augmenting path) para garantir que uma atribuição válida seja sempre encontrada quando existir.
- **Categoria:** Edge Cases (pool de posições insuficiente / ordem de iteração)
- **Observação:** Este é exatamente o risco que a própria `iteration_3.md` identificou na tabela de Riscos: *"IA gerar escalação inválida por pool insuficiente de posições compatíveis — Alto — IAEscalacaoGenerator deve priorizar compatibilidade exata; fallback para compatibilidade ampla; teste obrigatório na Tarefa 7d"*. A mitigação prevista ("priorizar compatibilidade exata") **não foi implementada** — a Tarefa 7d (`IAEscalacaoGeneratorTests.cs`) só testa elencos construídos 1:1 com os slots da formação (`CriarElencoParaFormacao` gera exatamente um jogador por slot, na posição exata), nunca um elenco com distribuição de posições desbalanceada. Por isso o bug passou despercebido nos testes automatizados.
- **Teste sugerido:**
  ```csharp
  [Fact]
  public void GerarEscalacao_ElencoSemVolanteDefensivo_ComMeiaExtraEMeiaAtacante_DeveEncontrarAtribuicaoValida()
  {
      // 4-3-3 titulares: GK, LD, Z, Z, LE, VolanteDefensivo, Meia, MeiaAtacante, PD, CA, PE
      // Elenco: substitui o VolanteDefensivo por um Meia extra (2 Meia no total) e mantém 1 MeiaAtacante.
      var elenco = CriarElencoParaFormacao("4-3-3") // helper de teste
          .Select(j => j.PosicaoPrincipal == Posicao.VolanteDefensivo
              ? CriarJogador("meia-extra", Posicao.Meia)
              : j)
          .ToList();

      var formacao = Formacao.Criar("4-3-3").Value;
      var generator = new IAEscalacaoGenerator();
      var result = generator.GerarEscalacao(elenco, formacao);

      Assert.True(result.IsSuccess,
          "Deveria encontrar atribuição válida (Meia extra no slot VolanteDefensivo, MeiaAtacante no seu slot exato), " +
          "mas o algoritmo guloso sem priorização de compatibilidade exata pode falhar dependendo da ordem de iteração.");
  }
  ```

---

## 🟡 Bug 11 — `MatchSetupService.PrepararPartida` desperdiça bits na derivação do `MatchSeed`, reduzindo o espaço de entropia efetivo de 64 para ~62 bits

- **Severidade:** 🟡 Médio
- **RF/RN violado:** RN-29, RN-30, NFR-04 (Determinismo/robustez)
- **Arquivo:** `MatchSetupService.cs:60-63`
- **Passos:**
  1. `matchEngine.NextInt(0, int.MaxValue)` retorna um `int` no intervalo `[0, int.MaxValue)`, ou seja, sempre com o bit mais significativo (bit 31) igual a zero (o range máximo é `2^31 - 2`).
  2. `high = (ulong)matchEngine.NextInt(...)` — os 32 bits altos de `matchSeed` (bits 32-63) recebem esse valor via `high << 32`; como o valor de origem nunca usa o bit 31, o **bit 63 de `matchSeed` é sempre 0**.
  3. `low = (uint)matchEngine.NextInt(...)` — mesma limitação: o **bit 31 de `matchSeed` é sempre 0**.
  4. Resultado: `matchSeed` (declarado como `ulong`, presumivelmente para oferecer ~1.8×10¹⁹ valores possíveis) na prática só varia dentro de um subconjunto de ~2⁶² valores possíveis, com dois bits fixos em zero.
- **Atual:** `MatchSeed` nunca ocupa o espaço completo de 64 bits; dois bits estão sempre zerados independentemente da seed de entrada.
- **Esperado:** Usar `NextInt(int.MinValue, int.MaxValue)` (ou uma chamada de 64 bits, se `IRandomEngine` vier a expor uma) para preencher os 32 bits altos e baixos completamente, evitando bits estruturalmente fixos no `MatchSeed` que será a raiz de determinismo de toda a Match Engine (Sprint 4).
- **Categoria:** Edge Cases / Integrações (ADR-006 — consistência da geração de seeds)
- **Teste sugerido:**
  ```csharp
  [Fact]
  public void PrepararPartida_MatchSeed_NuncaTemBits31E63Zerados_ApósMuitasExecucoes()
  {
      // Rodar PrepararPartida com várias seeds/partidaIndex e verificar que,
      // ao longo de N execuções, os bits 31 e 63 do MatchSeed eventualmente assumem valor 1.
      // Se nunca assumirem 1 em N execuções (N grande), confirma a limitação estrutural.
  }
  ```
- **Nota:** Severidade Média porque não quebra nenhum critério de aceite explícito da Sprint 3 nem os testes de determinismo existentes (`PrepararPartida_Determinismo_*`), mas reduz a qualidade da fonte de aleatoriedade que alimentará a Match Engine na Sprint 4, indo de encontro ao espírito do NFR-04 (robustez/qualidade do RNG) e do ADR-006.

---

## Regressão: Bugs 1, 2, 3, 4, 5, 8, 9 — ✅ Confirmados corrigidos, sem novas regressões

| Bug | Verificação nesta rodada |
|-----|--------------------------|
| **Bug 1** (partial update sem rollback) | ✅ `MatchSetupService.PrepararPartida` usa `try/finally` com `success` flag; `mandante`/`visitante` têm `Escalacao`/`TeamIdentity` salvos antes do `try` e restaurados no `finally` se `success == false`. Testado com falha do visitante após sucesso do mandante — rollback correto. |
| **Bug 2** (`Formacao` construtor silencioso) | ✅ Construtor público sem parâmetros documentado explicitamente como "cria formação inválida com slots vazios" (uso deliberado para `default`/`new Formacao()`); construtor com nome é **privado**; única via de criação válida é `Formacao.Criar(nome)` → `Result<Formacao>`, que propaga `Failure` de `FormacaoHelper.ObterSlots`. `EscalacaoValidator` e `IAEscalacaoGenerator` verificam `slots.Count != 20` defensivamente antes de indexar. |
| **Bug 3** (cobrador `default` não validado) | ✅ `EscalacaoValidator.ValidarEscalacao` verifica `CobradorPenalti.HasValue && CobradorPenalti.Value == default` (e equivalentes para Faltas/Escanteios), retornando `Failure` com códigos `COBRADOR_*_DEFAULT`. |
| **Bug 4** (duplicação de validação) | ✅ `EscalacaoValidator` não mais verifica se o cobrador está "dentro da escalação" (isso permanece só em `Escalacao.Criar`) — verifica apenas o caso `default`. Duplicação removida conforme recomendado. |
| **Bug 5** (SHA256 em vez de RandomEngine) | ✅ `MatchSetupService.PrepararPartida` agora recebe `IRandomEngine seasonEngine` e deriva via `seasonEngine.Derive($"match_{partidaIndex}")`, seguindo o padrão ADR-006 (mesmo usado no Draft). `RandomEngine.Derive` usa HMACSHA256 apenas para gerar a sub-seed determinística (não consome `_random.Next()`), preservando RN-30. |
| **Bug 8** (seasonEngine nulo) | ✅ Guarda explícita `if (seasonEngine is null) return Error.From("SEASON_ENGINE_NULO", ...)` logo no início de `PrepararPartida`, antes de qualquer mutação de estado. |
| **Bug 9** (`default(Escalacao)` causa NRE) | ✅ `EscalacaoValidator.ValidarEscalacao` verifica `escalacao.Titulares is null \|\| escalacao.Titulares.Length != 11` e o equivalente para `Reservas` **antes** de qualquer indexação, retornando `Failure` com códigos `ESCALACAO_TITULARES_INVALIDA`/`ESCALACAO_RESERVAS_INVALIDA`. |

Nenhuma regressão foi observada nos fluxos principais (criação de `Formacao`/`Escalacao`, validação de pré-partida, geração automática de IA, determinismo de seed) como consequência dessas correções.

---

## Não corrigidos (fora de escopo, confirmados ainda presentes)

| Bug | Severidade | Arquivo | Status |
|-----|-----------|---------|--------|
| **Bug 6** — `CompatibilidadePosicional` tabela assimétrica | 🟢 Baixo | `CompatibilidadePosicional.cs` | ⬜ Confirmado ainda presente. Ex.: `SaoCompativeis(Posicao.MeiaAtacante, Posicao.VolanteDefensivo)` continua `false` enquanto `SaoCompativeis(Posicao.VolanteDefensivo, Posicao.MeiaAtacante)` é `true`. Esta assimetria é a causa raiz que torna o **Bug 10** (novo, acima) possível. |
| **Bug 7** — `FormacaoValidator.ValidarElencoCompativel` não usa `CompatibilidadePosicional` | ⚪ Info | `FormacaoValidator.cs:46-60` | ⬜ Confirmado ainda presente. Continua comparando apenas `PosicaoPrincipal`/`PosicoesSecundarias`, sem chamar `CompatibilidadePosicional.SaoCompativeis`, mantendo critério diferente do `EscalacaoValidator`/`IAEscalacaoGenerator`. |

---

## Cenários Testados (sem bugs)

### Regressões (Bugs 1–5, 8–9)

| Cenário | Resultado |
|---------|-----------|
| Rollback: IA mandante sucede, IA visitante falha → estado do mandante restaurado | ✅ Correto |
| Rollback: `PreMatchValidator` falha após ambas IAs sucederem → estado de ambos restaurado | ✅ Correto |
| `Formacao.Criar` com nome válido/inválido/nulo/vazio | ✅ Correto (`Result<Formacao>` em todos os casos) |
| `new Formacao()` / `default(Formacao)` → slots vazios, detectado defensivamente por validadores downstream | ✅ Correto |
| Cobrador `default(JogadorId)` rejeitado pelo `EscalacaoValidator` e pelo `Escalacao.Criar` | ✅ Correto |
| Cobrador nulo (não definido) aceito, fallback para capitão na IA | ✅ Correto |
| `PrepararPartida(seasonEngine: null)` → `Failure("SEASON_ENGINE_NULO")`, sem `NullReferenceException` | ✅ Correto |
| `ValidarEscalacao(default(Escalacao), ...)` → `Failure` descritiva, sem `NullReferenceException` | ✅ Correto |
| Determinismo: mesma seed + mesmo `partidaIndex` → mesmo `MatchSeed` | ✅ Correto |
| Determinismo: mesma seed + `partidaIndex` diferente → `MatchSeed` diferente | ✅ Correto |

### Áreas novas exploradas

| Cenário | Resultado |
|---------|-----------|
| `IAEscalacaoGenerator.GerarEscalacao` com elenco 1:1 com os slots da formação (todas as 5 formações) | ✅ Sucesso — gera escalação válida |
| `IAEscalacaoGenerator` — capitão escolhido por maior `Passe + Liderança` entre titulares | ✅ Correto conforme implementado |
| `IAEscalacaoGenerator` — cobrador de pênalti escolhido pelo melhor `Finalizacao` entre toda a escalação | ✅ Correto |
| `IAEscalacaoGenerator.GerarEscalacao` com elenco nulo ou com 19 jogadores | ✅ `Failure("ELENCO_INVALIDO")` |
| `IAEscalacaoGenerator.GerarEscalacao` com formação de slots vazia (`Formacao` inválida) | ✅ `Failure("SLOTS_INVALIDOS")` — defensivo, sem exceção |
| `IATeamIdentityGenerator.GerarTeamIdentity()` — sempre retorna `TeamIdentity.Default` (não-nula) | ✅ Correto para o MVP |
| `TeamIdentity` clamping — valores `Pressao`/`LinhaDefensiva`/`Amplitude`/`Ritmo` fora de `[0,100]` (negativos, > 100, `int.MinValue`, `int.MaxValue`) | ✅ Correto — `Math.Clamp` aplicado no construtor privado em todos os 4 campos |
| `TeamIdentity.Criar` com `funcoesIndividuais = null` | ✅ Correto — fallback para `Dictionary<int, FuncaoIndividual>` vazio (não-nulo), evitando NRE downstream |
| `PreMatchValidator.ValidarPrePartida` com TeamIdentity/Escalacao ausente em um, ambos, ou nenhum dos clubes | ✅ Correto — mensagens de erro consolidadas e específicas por clube (mandante/visitante) |
| `RandomEngine.Derive` chamado múltiplas vezes com a mesma `contextKey` → mesma sub-seed (baseada em HMACSHA256 da seed mestre) | ✅ Correto — não consome `_random.Next()`, preservando RN-30 |
| `MatchSetupService.PrepararPartida` com `mandante == visitante` (mesma referência de objeto) | ⚠️ Não testado nos testes automatizados existentes, mas não é um cenário de negócio válido (uma partida sempre envolve dois clubes distintos na Season) — não reportado como bug por falta de relevância de domínio. |

---

## Checklist de Conformidade Estrutural

### Integridade Transacional
- ✅ `MatchSetupService.PrepararPartida` — `try/finally` com save/restore garante rollback em toda saída antecipada (Bug 1, confirmado corrigido).
- ✅ Nenhuma nova violação de atomicidade encontrada.

### Guard Loops e Acesso
- ✅ Não se aplica (Sprint 3 não expõe controllers/rotas).

### Tratamento de Exceções em Services
- ✅ `PrepararPartida` valida `seasonEngine is null` antes de qualquer operação (Bug 8 corrigido).
- ✅ `RandomEngine.Derive` não lança exceção para `contextKey` válida (`HMACSHA256`/`BitConverter` não lançam para entradas normais de string).
- ⚠️ Observação (não bloqueante): `MatchSetupService.PrepararPartida` continua sem um `catch` explícito ao redor da derivação de seed — se `seasonEngine.Derive`/`matchEngine.NextInt` lançarem uma exceção inesperada (ex.: implementação customizada de `IRandomEngine` que valide `contextKey` e lance `ArgumentException`), a exceção propagaria sem virar `Result.Failure`. Com a implementação atual de `RandomEngine` isso não ocorre na prática, mas o contrato `Result<T>` do projeto não está 100% blindado contra implementações alternativas de `IRandomEngine`. Não reportado como bug numerado por não ser reprodutível com o código atual — registrado como observação para o CTO (ver seção de sinalização abaixo).

### Formulários Aninhados e Parâmetros
- ✅ Não se aplica.

---

## Estatísticas por Categoria de Ataque

| Categoria | Bugs novos |
|-----------|-----------|
| Fluxos Alternativos | — |
| Edge Cases | Bug 10, Bug 11 |
| Integrações | Bug 11 |
| Regressões | — (nenhuma regressão introduzida pelas correções 1–5, 8–9) |

---

## 📢 Sinalização ao CTO

1. **Padrão recorrente: mitigação de risco identificada em `iteration_3.md` mas não implementada.** A tabela de Riscos da própria `iteration_3.md` previu corretamente o problema do Bug 10 ("IA gerar escalação inválida por pool insuficiente de posições compatíveis") e propôs a mitigação certa ("priorizar compatibilidade exata"), mas a tarefa de teste correspondente (7d) só cobriu o caminho feliz (elenco 1:1 com os slots). Recomenda-se que, quando um risco é identificado explicitamente no planejamento da sprint, o Code Reviewer/Bug Finder trate a ausência de teste para esse risco específico como um item obrigatório de checklist antes da aprovação — não apenas confiar que "a tarefa foi implementada".
2. **Assimetria de `CompatibilidadePosicional` (Bug 6, ainda em aberto) é a causa raiz de um bug de severidade mais alta (Bug 10).** Isso é uma evidência concreta de que "bugs de baixa severidade fora de escopo" podem se tornar causa raiz de bugs de severidade mais alta em outras partes do sistema que dependem da mesma tabela. Sugestão: reavaliar a decisão de deixar o Bug 6 fora de escopo, já que ele não é mais apenas uma inconsistência cosmética — está diretamente ligado a uma falha funcional (Bug 10) na geração automática de escalação para times CPU, que é caminho crítico obrigatório para toda partida da Season (RF-04/RF-05).
3. **Testes de geradores automáticos (`IAEscalacaoGenerator`, `IATeamIdentityGenerator`) usam apenas elencos "perfeitos" (1:1 com os slots da formação).** Nenhum teste da Sprint 3 exercita um elenco com distribuição de posições desbalanceada/realista (ex.: Draft real onde a distribuição de posições no elenco de 20 jogadores raramente corresponde exatamente à necessidade de uma formação específica). Recomenda-se, para a Sprint 4 ou uma iteração de estabilização, criar fixtures de elenco "desbalanceado" (baseadas em distribuições reais de posição do Draft da Sprint 2) para testar os geradores de IA sob condições mais realistas.

---

## Veredito Final

### Correções (Bugs 1, 2, 3, 4, 5, 8, 9): ✅ **Todas aprovadas — nenhuma regressão**

Todas as sete correções aplicadas pelo Code Specialist desde o relatório v2 foram verificadas e continuam corretas. Nenhum dos cenários de regressão testados (rollback, factory de formação, validação de cobradores, guarda de `seasonEngine`, arrays nulos em `Escalacao`) apresentou falha.

### Novos bugs encontrados: 2

| Bug | Severidade | Tipo | Arquivo |
|-----|-----------|------|---------|
| **Bug 10** — Greedy sem priorização de compatibilidade exata | 🟠 Alto | Edge Case / Algoritmo | `IAEscalacaoGenerator.cs:23-53` |
| **Bug 11** — Bits estruturalmente zerados no `MatchSeed` | 🟡 Médio | Edge Case / Integração (ADR-006) | `MatchSetupService.cs:60-63` |

### Não corrigidos (do v1/v2, ainda fora de escopo): 2

| Bug | Severidade | Arquivo |
|-----|-----------|---------|
| **Bug 6** — Compatibilidade assimétrica | 🟢 Baixo (mas agora causa raiz do Bug 10 — ver sinalização ao CTO) | `CompatibilidadePosicional.cs` |
| **Bug 7** — Validadores inconsistentes | ⚪ Info | `FormacaoValidator.cs` |

### Recomendação de prioridade

1. **🟠 Alta (antes de iniciar a Sprint 4):** Corrigir Bug 10 — reordenar a busca de candidatos no `IAEscalacaoGenerator` em 3 passadas (exato → secundário → compatível por tabela) ou trocar por algoritmo de emparelhamento bipartido com backtracking. Adicionar teste com elenco desbalanceado (Tarefa 7d ainda pendente na prática).
2. **🟡 Média:** Corrigir Bug 11 — usar range completo de 32 bits (`int.MinValue`/`int.MaxValue` ou equivalente `unchecked`) na derivação de `MatchSeed` para não desperdiçar bits de entropia.
3. **🟢 Baixa/Reavaliar:** Bug 6 deveria subir de prioridade dado seu vínculo causal com o Bug 10 — recomenda-se trazê-lo de volta ao escopo da Sprint 4 em vez de mantê-lo como debt indefinido.
4. **⚪ Backlog:** Bug 7 — unificar critério de compatibilidade entre `FormacaoValidator` e `EscalacaoValidator`/`IAEscalacaoGenerator`.

### Risco de produção

Os Bugs 10 e 11 têm impacto direto na Sprint 4 (Match Engine), que consumirá tanto o `MatchSetupRequest` (incluindo `Escalacao` de clubes CPU, potencialmente indisponível por falha do Bug 10 em ~19 dos 20 clubes da Série A) quanto o `MatchSeed` (cuja qualidade de entropia afeta o Bug 11). Recomenda-se resolver ambos antes de iniciar a Sprint 4, especialmente o Bug 10, que pode bloquear a preparação de partidas de forma intermitente e difícil de depurar (dependente da composição específica do elenco gerado pelo Draft).

**Total de bugs ativos pós-v3:** 4 (1 🟠 novo + 1 🟡 novo + 1 🟢 residual + 1 ⚪ residual)
