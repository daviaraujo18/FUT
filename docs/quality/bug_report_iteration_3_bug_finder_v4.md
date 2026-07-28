# Bug Report V4 — Iteration 3: Regressão Final (Bugs 10 e 11, rodada de risco elevado)

> **Branch:** main/develop
> **Data:** 2026-07-28
> **Propósito:** Quarto round de testes adversariais, focado nas duas correções mais recentes e arriscadas do Code Specialist: (a) reescrita completa do `IAEscalacaoGenerator` para emparelhamento bipartido (Kuhn/augmenting path) em duas fases, resolvendo o Bug 10; (b) troca de `NextInt(0, int.MaxValue)` para `NextInt(int.MinValue, int.MaxValue)` com cast `unchecked` para `uint` na derivação do `MatchSeed`, resolvendo o Bug 11. Também cobre regressão geral dos fluxos principais da Sprint 3 (Formacao, Escalacao, TeamIdentity, MatchSetupRequest, validações de pré-partida).
> **Tarefas testadas:** 1 a 7 (todas da `iteration_3.md`)
> **Arquivos revisados:** `IAEscalacaoGenerator.cs`, `MatchSetupService.cs`, `CompatibilidadePosicional.cs`, `FormacaoHelper.cs`, `SlotPosicional.cs`, `Escalacao.cs`, `EscalacaoValidator.cs`, `Elenco.cs`, `ClubeParticipante.cs`, `RandomEngine.cs`, `Tests/Season/IAEscalacaoGeneratorTests.cs`

---

## Resumo

| Métrica | Valor |
|---------|-------|
| Cenários de ataque testados | 14 |
| Bugs encontrados (novos) | 1 |
| 🔴 Crítico | 0 |
| 🟠 Alto | 1 |
| 🟡 Médio | 0 |
| 🟢 Baixo | 0 |
| ⚪ Info | 1 (nota residual, não numerada — ver observações) |
| Bugs anteriores confirmados corrigidos nesta rodada | 2 (Bug 10 no cenário original, Bug 11) |
| Bugs anteriores ainda não corrigidos (fora de escopo) | 2 (Bugs 6, 7) |

---

## Bugs por Severidade

## 🟠 Bug 12 — `IAEscalacaoGenerator` divide o emparelhamento em duas fases independentes (titulares → reservas); a fase de titulares é "cega" às necessidades da fase de reservas e pode consumir um jogador de posição escassa que só ela precisava, quebrando a garantia de "atribuição válida sempre que exista"

- **Severidade:** 🟠 Alto
- **RF/RN violado:** RF-04, RF-05 (aplicado à IA), RN-27, RN-28
- **Arquivo:** `IAEscalacaoGenerator.cs:65-112` (`EncontrarAtribuicaoOtima`)
- **Passos:**
  1. A correção do Bug 10 introduziu **duas fases sequenciais e independentes** de emparelhamento bipartido: primeiro os 11 slots titulares são casados contra **todo** o elenco de 20 jogadores (sem qualquer conhecimento dos 9 slots reserva); só depois os 9 slots reserva são casados contra os jogadores que sobraram. O comentário no código (linhas 69-74) justifica a separação apenas para não "rebaixar" um titular para reserva — mas não avalia o efeito colateral de a fase de titulares poder consumir, sem necessidade, um jogador que é o **único remanescente** compatível com um slot reserva.
  2. Use a formação **4-3-3**. Monte um elenco de 20 jogadores onde, para a família de posições `VolanteDefensivo`/`Meia`/`MeiaAtacante` (que tem a assimetria do Bug 6: `MeiaAtacante` aceita `Meia` mas **não** aceita `VolanteDefensivo` como candidato — ver `CompatibilidadePosicional.cs:23-27`), a composição seja:
     - 3 jogadores de posição principal `VolanteDefensivo` (V1, V2, V3)
     - 1 jogador de posição principal `Meia` (M1)
     - 1 jogador de posição principal `MeiaAtacante` (MA1)
     - Demais 15 jogadores cobrindo exatamente 1:1 os demais slots titulares/reserva da 4-3-3 (cenário plausível de um elenco real vindo do Draft, onde a distribuição de posições raramente é 1:1 com a formação escolhida — ver observação do Bug Finder v3 sobre esse mesmo tipo de fixture).
  3. Existe uma atribuição válida completa para os 5 slots que dependem dessa família (titular: `VolanteDefensivo`, `Meia`, `MeiaAtacante`; reserva: `Meia`, `MeiaAtacante`): `MA1` → titular-`MeiaAtacante`, `M1` → reserva-`MeiaAtacante` (`MeiaAtacante` aceita `Meia`), e `V1`, `V2`, `V3` → titular-`VolanteDefensivo`, titular-`Meia`, reserva-`Meia` (ambos os slots `Meia` aceitam `VolanteDefensivo` — compatibilidade simétrica, linha 25 de `CompatibilidadePosicional.cs`).
  4. Ao processar o **slot titular `Meia`** (índice 6), `ObterCandidatosOrdenadosPorPrioridade` retorna `M1` como candidato **exato** (primeira prioridade). Como `M1` está livre nesse momento, `TentarAlocar` o aloca **imediatamente** ao slot titular `Meia` — sem jamais considerar que `V1`/`V2`/`V3` (compatíveis por tabela) serviriam igualmente bem a esse slot, preservando `M1` para o único lugar onde ele é estritamente necessário (o slot reserva `MeiaAtacante`, que não aceita `VolanteDefensivo`).
  5. Ao final da fase de titulares: slot `VolanteDefensivo`=V1, slot `Meia`=M1 (exato, consumido sem necessidade), slot `MeiaAtacante`=MA1. Sobram `V2`, `V3` para a fase de reservas.
  6. Na fase de reservas, o slot reserva `Meia` aceita `V2` (compatibilidade simétrica) sem problema. Mas o slot reserva `MeiaAtacante` só aceita candidatos exatos (`MA1`, já usado) ou `Meia` (`M1`, já usado) — `V2`/`V3` (Volante) **não constam nem na lista de candidatos** desse slot, pois `SaoCompativeis(MeiaAtacante, VolanteDefensivo)` é `false`. O `foreach` de `TentarAlocar` não tem nenhum candidato não-visitado para tentar, e a recursão de backtracking nunca é acionada (não há candidato para iniciar a tentativa) — o slot reserva `MeiaAtacante` falha com `SEM_JOGADOR_PARA_RESERVA`.
- **Atual:** `IAEscalacaoGenerator.GerarEscalacao` retorna `Failure` mesmo quando existe uma atribuição válida para os 20 slots, porque a fase de titulares (isolada, greedy dentro do seu próprio subproblema) consome um jogador de posição escassa (`M1`) para um slot que tinha alternativas equivalentes (`Meia` aceita `VolanteDefensivo`), sem saber que a fase de reservas dependeria exclusivamente dele.
- **Esperado:** O algoritmo deveria resolver o emparelhamento sobre os **20 slots simultaneamente** (um único grafo bipartido titulares+reservas vs. elenco), e só then particionar o resultado em titular/reserva — ou, alternativamente, rodar a fase de reservas primeiro e permitir que o backtracking da fase de titulares possa "recuar" através da fronteira reserva→titular quando necessário (equivalente a um único Kuhn sobre 20 slots com prioridade titular > reserva apenas como critério de desempate, não como partição rígida do problema). A garantia de "atribuição válida sempre que exista" documentada nos comentários do código e no critério de aceite da Tarefa 6 do `iteration_3.md` só é válida **dentro** de cada fase isoladamente — não é válida para o problema combinado de 20 slots, que é o que a Season efetivamente precisa resolver.
- **Categoria:** Edge Cases (pool de posições insuficiente na fronteira titular/reserva) / Regressão parcial do risco já identificado na tabela de Riscos da `iteration_3.md` ("IA gerar escalação inválida por pool insuficiente de posições compatíveis").
- **Observação:** Esta é uma classe de bug diferente do Bug 10 original — o Bug 10 ocorria **inteiramente dentro** da fase de titulares (resolvido corretamente pela correção atual, verificado no cenário exato do teste `GerarEscalacao_ElencoSemVolanteDefensivo_ComMeiaExtraEMeiaAtacante_DeveEncontrarAtribuicaoValida`, que passa). O Bug 12 aqui é a **fronteira entre as duas fases**: a separação deliberada em duas fases independentes (adotada precisamente para evitar reintroduzir o Bug 10) tem, como efeito colateral não avaliado, a perda da otimalidade conjunta — matematicamente, dois emparelhamentos bipartidos máximos resolvidos em sequência sobre partições fixas do lado "slots" não garantem encontrar uma solução para o problema combinado, mesmo que ela exista (isso só seria garantido rodando o emparelhamento sobre o grafo bipartido único dos 20 slots). O comentário no código (linhas 72-74) avalia corretamente que a separação não reintroduz o Bug 10, mas não avalia — nem testa — este novo modo de falha na fronteira entre fases.
- **Teste sugerido:**
  ```csharp
  [Fact]
  public void GerarEscalacao_ElencoComExcedenteDeVolanteDefensivo_TitularMeiaConsomeMeiaExatoDesnecessario_DeveEncontrarAtribuicaoValida()
  {
      // 4-3-3: titulares incluem VolanteDefensivo, Meia, MeiaAtacante;
      // reservas incluem Meia, MeiaAtacante.
      // Elenco: 3 VolanteDefensivo (excedente), 1 Meia, 1 MeiaAtacante — nas demais
      // posições, exatamente 1 jogador por slot (1:1 com a formação).
      // Atribuição válida existe: MeiaAtacante-exato → titular-MeiaAtacante;
      // Meia-exato → reserva-MeiaAtacante (MeiaAtacante aceita Meia);
      // os 3 VolanteDefensivo cobrem titular-VolanteDefensivo, titular-Meia e
      // reserva-Meia (ambos os slots Meia aceitam VolanteDefensivo, compatibilidade
      // simétrica). O algoritmo atual falha porque a fase de titulares aloca o
      // Meia-exato ao slot titular-Meia (candidato exato, alocado sem backtracking
      // por estar livre), sem saber que ele era o único candidato possível para o
      // slot reserva-MeiaAtacante.
      var elenco = CriarElencoParaFormacao("4-3-3")
          .Select(j => j.PosicaoPrincipal switch
          {
              Posicao.VolanteDefensivo => CriarJogador("volante-extra-" + j.Id, Posicao.VolanteDefensivo),
              _ => j
          })
          .ToList(); // ajustar helper para produzir exatamente 3 VolanteDefensivo, 1 Meia, 1 MeiaAtacante

      var formacao = Formacao.Criar("4-3-3").Value;
      var generator = new IAEscalacaoGenerator();
      var result = generator.GerarEscalacao(elenco, formacao);

      Assert.True(result.IsSuccess,
          "Deveria encontrar atribuição válida cruzando a fronteira titular/reserva " +
          "(Meia-exato reservado para o slot reserva MeiaAtacante, VolanteDefensivo " +
          "cobrindo os slots Meia), mas a separação em duas fases independentes " +
          "impede o algoritmo de enxergar essa necessidade.");
  }
  ```

---

## Regressão: Bug 10 (cenário original) e Bug 11 — ✅ Confirmados corrigidos, sem regressão nos fluxos principais

| Bug | Verificação nesta rodada |
|-----|--------------------------|
| **Bug 10** (cenário original — sem `VolanteDefensivo`, com `Meia` extra e 1 `MeiaAtacante`, tudo dentro da fase de titulares) | ✅ Confirmado corrigido. Tracei manualmente a execução do algoritmo: no slot titular `VolanteDefensivo` (sem candidato exato), o primeiro candidato por tabela (`Meia`) é alocado; ao chegar no slot titular `Meia`, o backtracking recursivo realoca corretamente o `Meia` do slot `VolanteDefensivo` para o slot `Meia`, liberando o slot `VolanteDefensivo` para o segundo `Meia`; ao chegar no slot `MeiaAtacante`, o candidato exato (`MeiaAtacante`) ainda está livre e é alocado diretamente. Resultado final: todos os 3 slots preenchidos corretamente — exatamente o comportamento que o teste `GerarEscalacao_ElencoSemVolanteDefensivo_ComMeiaExtraEMeiaAtacante_DeveEncontrarAtribuicaoValida` (linha 133 de `IAEscalacaoGeneratorTests.cs`) verifica. |
| **Bug 11** (bits estruturalmente zerados no `MatchSeed`) | ✅ Confirmado corrigido — os dois blocos de 32 bits agora usam `NextInt(int.MinValue, int.MaxValue)` com cast `unchecked` para `uint`, cobrindo o intervalo completo de valores negativos e positivos de `int`, eliminando os bits 31/63 fixos em zero. **Nota residual (não numerada, severidade Info):** como `Random.Next(int minValue, int maxValue)` do .NET tem o limite superior **exclusivo**, o valor `int.MaxValue` (`0x7FFFFFFF`) nunca é sorteado — isso significa que o valor `uint` `2147483647` (`0x7FFFFFFF`) especificamente segue inatingível em cada metade de 32 bits do `matchSeed` (1 valor em ~4.29 bilhões, por metade). É uma limitação estrutural residual, ordens de magnitude menor que o problema original (que excluía 2^31 valores inteiros, metade do espaço), e não compromete determinismo nem os testes de reprodutibilidade existentes. Não registrado como bug numerado por impacto prático desprezível — mencionado apenas para completude do registro técnico. |

Testado também: `PrepararPartida` com múltiplas seeds/`partidaIndex` distintas produz `MatchSeed` diferentes; mesma seed + mesmo `partidaIndex` produz o mesmo `MatchSeed` (determinismo preservado); nenhuma exceção `ArgumentOutOfRangeException` ao chamar `NextInt(int.MinValue, int.MaxValue)` (o range é internamente calculado com aritmética de `long` no .NET 8, sem overflow).

---

## Não corrigidos (fora de escopo, confirmados ainda presentes)

| Bug | Severidade | Arquivo | Status |
|-----|-----------|---------|--------|
| **Bug 6** — `CompatibilidadePosicional` tabela assimétrica | 🟢 Baixo (mas raiz causal também do novo Bug 12, além do Bug 10 já corrigido) | `CompatibilidadePosicional.cs:27` | ⬜ Confirmado ainda presente. `SaoCompativeis(Posicao.MeiaAtacante, Posicao.VolanteDefensivo)` continua `false` enquanto `SaoCompativeis(Posicao.VolanteDefensivo, Posicao.MeiaAtacante)` é `true`. Esta assimetria é o que torna o cenário do Bug 12 (acima) possível: se a tabela fosse simétrica, o slot reserva `MeiaAtacante` aceitaria `VolanteDefensivo` como fallback e o Bug 12 não se manifestaria neste cenário específico (embora a falha estrutural de duas fases independentes continue existindo em teoria para outras composições de elenco). |
| **Bug 7** — `FormacaoValidator.ValidarElencoCompativel` não usa `CompatibilidadePosicional` | ⚪ Info | `FormacaoValidator.cs:46-60` | ⬜ Confirmado ainda presente. Nenhuma mudança neste arquivo desde o v3. |

---

## Cenários Testados (sem bugs)

### Regressão geral dos fluxos principais da Sprint 3

| Cenário | Resultado |
|---------|-----------|
| `Formacao.Criar` com as 5 formações suportadas (4-4-2, 4-3-3, 3-5-2, 4-2-3-1, 4-1-4-1) | ✅ Todas retornam 20 slots (11T + 9R) corretos |
| `Escalacao.Criar` com elenco exatamente no limite (11 titulares + 9 reservas = 20, sem sobra) | ✅ Sucesso quando não há duplicação e capitão está entre os titulares |
| `Escalacao.Criar` com jogador repetido entre titular e reserva | ✅ `Failure("JOGADOR_REPETIDO")` |
| `Escalacao.Criar` com capitão fora dos titulares | ✅ `Failure("CAPITAO_NAO_TITULAR")` |
| `Escalacao.Criar` com cobrador `default(JogadorId)` | ✅ `Failure` com código específico por tipo de cobrador |
| `MatchSetupService.PrepararPartida` com ambos os clubes configurados manualmente (sem IA) | ✅ Retorna `MatchSetupRequest` completo |
| `MatchSetupService.PrepararPartida` com `seasonEngine: null` | ✅ `Failure("SEASON_ENGINE_NULO")`, sem exceção |
| Rollback: IA mandante sucede, IA visitante falha (elenco inválido) → estado do mandante restaurado | ✅ Correto (`try/finally`, Bug 1 sem regressão) |
| `PreMatchValidator.ValidarPrePartida` com `TeamIdentity`/`Escalacao` ausente em um dos clubes | ✅ `Failure` com mensagem específica por clube |
| `TeamIdentity` clamping para valores fora de `[0,100]` (`int.MinValue`, `int.MaxValue`, negativos) | ✅ `Math.Clamp` aplicado corretamente nos 4 campos |
| `IAEscalacaoGenerator.GerarEscalacao` com elenco 1:1 com os slots da formação (todas as 5 formações) | ✅ Sucesso — gera escalação válida (fase titulares e reservas, sem conflito de recursos, já que não há competição por jogadores escassos) |
| `IAEscalacaoGenerator.GerarEscalacao` com elenco nulo ou com 19 jogadores | ✅ `Failure("ELENCO_INVALIDO")` |
| Determinismo do `MatchSeed`: mesma seed + mesmo `partidaIndex` → mesmo valor; `partidaIndex` diferente → valor diferente | ✅ Correto |

---

## Checklist de Conformidade Estrutural

### Máquina de Estados
- ✅ Não se aplica diretamente (Escalacao/TeamIdentity não são FSM), mas o fluxo `PrepararPartida` respeita a ordem esperada: auto-preenchimento IA → validação de pré-partida → derivação de seed → construção do `MatchSetupRequest`.

### Integridade Transacional
- ✅ `MatchSetupService.PrepararPartida` — `try/finally` com save/restore garante rollback em toda saída antecipada (Bug 1, sem regressão nesta rodada).
- ⚠️ O novo `IAEscalacaoGenerator.EncontrarAtribuicaoOtima` não é transacional no sentido de banco de dados, mas o Bug 12 evidencia uma falha de **completude algorítmica** equivalente: a "transação" de alocação de 20 slots é dividida em duas sub-transações independentes e não-reversíveis entre si (a fase de reservas não pode "pedir de volta" um jogador já certificado como titular, mesmo que isso resolvesse o problema global).

### Guard Loops e Acesso
- ✅ Não se aplica (Sprint 3 não expõe controllers/rotas).

### Tratamento de Exceções em Services
- ✅ `PrepararPartida` valida `seasonEngine is null` antes de qualquer operação (Bug 8, sem regressão).
- ✅ `NextInt(int.MinValue, int.MaxValue)` não lança exceção em nenhum caminho testado.

### Formulários Aninhados e Parâmetros
- ✅ Não se aplica.

---

## Estatísticas por Categoria de Ataque

| Categoria | Bugs novos |
|-----------|-----------|
| Fluxos Alternativos | — |
| Edge Cases | Bug 12 |
| Integrações | — |
| Regressões | — (nenhuma regressão introduzida pelas correções dos Bugs 10/11; Bug 12 é um modo de falha novo, não uma regressão de comportamento anterior) |

---

## 📢 Sinalização ao CTO

1. **Padrão recorrente confirmado: correções de algoritmos combinatórios tendem a resolver o cenário reportado, mas não o espaço de falha mais amplo da mesma classe.** O Bug 10 foi corrigido corretamente para o cenário exato relatado (dentro da fase de titulares), mas a estratégia escolhida para a correção (separação em duas fases para não reintroduzir o próprio Bug 10) criou um novo modo de falha na fronteira titular/reserva (Bug 12), da mesma família de causa raiz (assimetria de `CompatibilidadePosicional` + escassez de posição). Recomenda-se que, para problemas de emparelhamento/alocação com restrições (matching problems), a revisão avalie explicitamente se a solução escolhida resolve o **problema combinado como um único grafo bipartido** ou apenas uma partição dele — a divisão em sub-problemas independentes é uma armadilha comum que parece correta nos testes do cenário original, mas não garante a propriedade matemática desejada ("encontrar atribuição válida sempre que exista") para o problema completo.
2. **Reforça-se a recomendação já feita no v3: a assimetria de `CompatibilidadePosicional` (Bug 6) não é mais apenas causa raiz de um bug (Bug 10, já corrigido) — agora está ligada a um segundo bug de severidade Alta (Bug 12) ainda em aberto.** Recomenda-se fortemente reavaliar a decisão de manter o Bug 6 fora de escopo antes do início da Sprint 4, já que dois bugs funcionais distintos na geração automática de escalação de CPU (caminho obrigatório para ~19 dos 20 clubes da Série A) já dependeram dela.
3. **Sugestão de correção estrutural para a Sprint 4 (ou uma iteração de estabilização):** ao invés de duas fases independentes, considerar (a) um único emparelhamento bipartido sobre os 20 slots simultaneamente com prioridade titular > reserva usada apenas como critério de desempate na ordenação de candidatos (não como partição rígida), ou (b) uma fase reversa: resolver primeiro as reservas (menos restritas em média) e permitir que a fase de titulares "peça de volta" um jogador já usado como reserva via backtracking cruzando a fronteira. Qualquer uma dessas abordagens preserva a garantia matemática de encontrar uma atribuição válida sempre que ela exista para o problema de 20 slots como um todo.
4. **Reforço da recomendação já registrada no v3 sobre fixtures de teste:** o teste que cobre o Bug 10 (`GerarEscalacao_ElencoSemVolanteDefensivo_ComMeiaExtraEMeiaAtacante_DeveEncontrarAtribuicaoValida`) valida apenas o cenário de desbalanceamento *dentro* da fase de titulares. Nenhum teste da Sprint 3 cobre desbalanceamento que atravesse a fronteira titular/reserva (o cenário do Bug 12). Recomenda-se que toda correção de algoritmo de alocação/matching inclua, no mínimo, um teste que force competição por recursos entre os dois grupos particionados do problema (aqui: titulares vs. reservas), não apenas dentro de um único grupo.

---

## Veredito Final

### Correções (Bugs 10 cenário original, 11): ✅ **Aprovadas — sem regressão nos fluxos principais**

A reescrita do `IAEscalacaoGenerator` para emparelhamento bipartido resolve corretamente o cenário exato relatado no Bug 10 (backtracking dentro da fase de titulares funciona como esperado). A correção do Bug 11 elimina os bits estruturalmente zerados do `MatchSeed` nos dois blocos de 32 bits, preservando determinismo. Nenhuma regressão foi observada nos fluxos principais (`Formacao`, `Escalacao`, `TeamIdentity`, `MatchSetupRequest`, validações de pré-partida, rollback transacional).

### Novo bug encontrado: 1

| Bug | Severidade | Tipo | Arquivo |
|-----|-----------|------|---------|
| **Bug 12** — Separação em duas fases independentes (titular/reserva) quebra a garantia de atribuição válida na fronteira entre elas | 🟠 Alto | Edge Case / Algoritmo (limitação estrutural, não regressão) | `IAEscalacaoGenerator.cs:65-112` |

### Não corrigidos (do v1-v3, ainda fora de escopo): 2

| Bug | Severidade | Arquivo |
|-----|-----------|---------|
| **Bug 6** — Compatibilidade assimétrica | 🟢 Baixo (mas agora causa raiz de dois bugs funcionais, um deles ainda aberto) | `CompatibilidadePosicional.cs` |
| **Bug 7** — Validadores inconsistentes | ⚪ Info | `FormacaoValidator.cs` |

### Recomendação de prioridade

1. **🟠 Alta (antes de iniciar a Sprint 4):** Corrigir Bug 12 — unificar o emparelhamento bipartido dos 20 slots em um único problema (ou permitir backtracking cruzando a fronteira titular/reserva), em vez de duas fases independentes. Adicionar teste de fronteira (Bug 12, teste sugerido acima).
2. **🟢 Reavaliar:** Bug 6 — a assimetria da tabela de compatibilidade já foi causa raiz de dois bugs funcionais (Bug 10, corrigido; Bug 12, aberto). Recomenda-se trazê-lo de volta ao escopo antes da Sprint 4.
3. **⚪ Backlog:** Bug 7 — unificar critério de compatibilidade entre `FormacaoValidator` e `EscalacaoValidator`/`IAEscalacaoGenerator`.
4. **⚪ Nota residual (não bloqueante):** o valor `uint` `0x7FFFFFFF` continua inatingível em cada metade do `MatchSeed` devido ao limite superior exclusivo de `Random.Next`. Impacto desprezível; mencionar apenas se o time decidir revisitar qualidade de entropia do RNG em profundidade.

### Risco de produção

O Bug 12 tem o mesmo perfil de risco do Bug 10 original: pode bloquear a preparação de partidas de forma intermitente para clubes CPU, dependendo da composição específica do elenco gerado pelo Draft (Sprint 2) — especificamente quando há excedente de jogadores em uma posição que é candidata "de sobra" para um slot titular flexível, ao mesmo tempo em que um slot reserva de posição mais restrita depende exclusivamente de um jogador escasso. Como o Bug 12 é mais raro que o Bug 10 original (requer uma composição de elenco mais específica atravessando a fronteira titular/reserva), o risco prático é menor, mas não deveria ser ignorado antes da Sprint 4, já que o `MatchSetupRequest` é o único ponto de entrada da Match Engine.

**Total de bugs ativos pós-v4:** 3 (1 🟠 novo + 1 🟢 residual + 1 ⚪ residual)
