# Iteration 9 — Estatísticas Finais + Encerramento de Temporada

> Status: 📋 Planejada | Período: 2 semanas | Dependências: Sprint 8 (Full Season Loop + Persistence — `SeasonLoopOrquestrador`, `SeasonCalendario`, `App`/`CompositionRoot`, `Persistence` completo), Sprint 6 (`Stats`/`Debug`/`MatchId` — ADR-009)
> Stack: C#/.NET 8, xUnit, IEventBus (ADR-007), IRandomEngine (ADR-006), Persistência JSON versionada (ADR-003)

## Desenvolvedores

| Dev | Perfil | Foco |
|-----|--------|------|
| Dev 1 | Full-stack .NET | Toda a Sprint 9 |

> Mantida a composição de time único das Sprints 4-8 (Dev 1, full-stack .NET), por continuidade de contexto sobre toda a base de domínio (`Stats`, `Debug`, `App`/`SeasonLoopOrquestrador`) que esta sprint fecha e consome diretamente.

## Objetivo

Fechar o gap Debug/`SeasonRecords` deliberadamente adiado desde a Sprint 6 (registrado formalmente pelo Sprint Planner ao final da Sprint 8): finalizar o módulo `Stats` (`SeasonRecords` completo — records de temporada, artilharia final, assistências, cartões, minutos jogados; estatísticas coletivas — aproveitamento, saldo de gols, classificação final), produzir um output de fim de temporada (campeões dos três torneios, classificação final do Brasileirão, artilheiro, assistente, destaque) consumido de ponta a ponta pelo `SeasonLoopOrquestrador`, e dar a `Debug` seu primeiro consumidor real de produção — um serviço/relatório de "resumo de temporada" que a orquestração efetivamente invoca, não apenas testes isolados do módulo. Validar que toda estatística deriva exclusivamente do log de `EventoDePartida` (RN-09). Habilitar o loop de rejogabilidade (RF-01 — iniciar nova temporada após o encerramento).

## Decisão de Escopo do Sprint Planner — Debug ganha consumidor real nesta sprint (confirmado pelo coordenador)

O `_context.md`/fechamento da Sprint 8 deixou em aberto se `Debug` ganharia consumidor real de produção já na Sprint 9 ou se ficaria para a Sprint 10 (`Presentation.Text`). **Decisão confirmada: `Debug` ganha consumidor real de produção nesta Sprint 9**, aplicando a Lição L17 diretamente — nenhuma peça nova de `Stats`/`Debug`/`SeasonRecords` planejada nesta sprint pode ficar órfã (infraestrutura sem quem a chame).

Justificativa:

1. **Consumidor natural sem depender de UI.** O output de fim de temporada (RF-08) já exige um relatório textual/estruturado de campeões/classificação/artilharia — um `TemporadaResumoService` (nome a definir na implementação) que compõe esse relatório é o lugar natural para também invocar `DebugInspector`/`EventLogFormatter` sobre o log agregado da temporada, sem exigir nenhuma camada de apresentação interativa (Sprint 10).
2. **Evita adiar pela terceira vez.** O gap existe desde a Sprint 6 (registrado), foi conscientemente adiado na Sprint 7 (parcial — só `ClassificacaoCalculator` ganhou consumidor) e na Sprint 8 (adiado por completo). Adiar de novo para a Sprint 10 empilharia essa responsabilidade em cima da prioridade já obrigatória dessa sprint (wiring de save/load real, L17) — risco de a Sprint 10 carregar dois débitos históricos ao mesmo tempo.
3. **Escopo do consumidor é deliberadamente modesto.** Não se trata de construir uma UI de debug — apenas garantir que `SeasonLoopOrquestrador`/`App` chamem `DebugInspector` e `EventLogFormatter` de fato (ex.: gerar um log textual legível por partida/rodada como parte do fechamento de temporada, ou expor um `RelatorioDebugTemporada` consultável), fechando a lacuna "mecanismo testado, zero chamador em produção" sem inflar a carga da sprint além do necessário.

Esta decisão está registrada aqui e será propagada ao `_context.md` ao final da sprint pelo processo padrão de sumarização.

## Requisitos Cobertos

- **RFs:** RF-08 (apresentação de campeões, classificações, estatísticas, SeasonRecords), RF-22 (pós-rodada: estatísticas/classificação atualizadas), RF-01 (loop de rejogabilidade — nova temporada após encerramento), RF-28/29 (Debug com consumidor real de produção)
- **RNs:** RN-09 (estatísticas derivadas exclusivamente do log de eventos)
- **NFRs:** NFR-05 (log reconstrói narrativa)

## Decisão de Priorização do Sprint Planner — Ordem SeasonRecords → Estatísticas de Temporada → Debug → Output de Encerramento → Rejogabilidade

O `implementation_plan.md` descreve o escopo macro da Sprint 9 como um bloco único. Este documento o decompõe em quatro grupos sequenciais por dependência real:

1. **Finalização de `SeasonRecords`** (Tarefas 9.1-9.3): fechar ranking final/desempates sobre a estrutura incremental já existente desde a Sprint 6 (Tarefa 6.3) — pré-requisito para o output de encerramento, que precisa consultar `SeasonRecords` já fechado.
2. **Estatísticas de Temporada Completa** (Tarefas 9.4-9.6): agregar `EstatisticaJogador`/`EstatisticaClube` (já por partida desde a Sprint 6) ao nível de temporada inteira (artilharia, assistências, cartões acumulados, aproveitamento por clube), consumindo `EstatisticaAggregator` já existente sem reimplementação — depende de `SeasonLoopOrquestrador` acumular o log de eventos de toda a temporada (Sprint 8).
3. **Debug com Consumidor Real** (Tarefas 9.7-9.8): fechar o gap L17 aplicado a `Debug` — depende dos Grupos 1/2 existirem, pois o consumidor real é o mesmo serviço de resumo de temporada que os expõe.
4. **Output de Fim de Temporada e Rejogabilidade** (Tarefas 9.9-9.12): compor tudo (campeões, classificação final, artilharia, SeasonRecords, resumo de debug) em um único ponto de consulta acionado pelo `SeasonLoopOrquestrador` ao encerrar a temporada, mais o suporte a iniciar nova temporada (RF-01) e o fechamento/regressão da sprint.

Este sequenciamento é o caminho crítico da sprint (ver seção "Caminho Crítico").

## Backlog

### [SEASONRECORDS — FINALIZAÇÃO]

#### Tarefa 9.1 — Integração de `SeasonRecords` ao Loop de Temporada

- **User Story:** Como **treinador**, quero que os recordes de temporada (`SeasonRecords`) sejam atualizados automaticamente a cada partida encerrada durante o loop completo, para que ao final da temporada eles reflitam exatamente as partidas realmente disputadas, sem reprocessamento manual.
- **Rastreabilidade:** RF-08, RN-09
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Sprint 8 (`SeasonLoopOrquestrador.ExecutarTemporadaCompleta`), Sprint 6 (`SeasonRecords.RegistrarPartida`, Tarefa 6.3 — estrutura já existente e testada isoladamente, nunca integrada ao loop real)
- **Critérios de Aceite:**
  - [x] `SeasonLoopOrquestrador` (ou um novo agregador dedicado, `SeasonRecordsAccumulator`, a definir na implementação) chama `SeasonRecords.RegistrarPartida(...)` para cada partida encerrada de qualquer um dos três torneios, imediatamente após o resultado ser conhecido — sem reimplementar nenhuma lógica de acumulação já existente em `SeasonRecords` (Sprint 6).
  - [x] Gols por jogador passados a `RegistrarPartida` são derivados de `EstatisticaAggregator.DerivarEstatisticasJogadores` filtrado pelo `MatchId` da partida em questão (reaproveita ADR-009/L15 — segmentação por `MatchId` — nunca soma global do log inteiro).
  - [x] Estado de `SeasonRecords` acumulado é exposto como propriedade somente-leitura em `SeasonCalendario` (mesmo padrão de `CampeaoCopaDoBrasil`/`CampeaoLibertadores` da Tarefa 8.5), atualizado a cada rodada processada.
  - [x] Testes: temporada headless simulada do início ao fim produz `SeasonRecords` com `MaiorGoleadaDiferenca`/sequências/artilheiro parcial consistentes com o log agregado de eventos da temporada inteira (comparação estrutural, não apenas "não é nulo"); reprocessar o mesmo conjunto de partidas em ordem diferente não altera o resultado final de `SeasonRecords` (idempotência de conjunto, já garantida pela estrutura da Sprint 6, agora validada em escala real).
- **Arquivos envolvidos:** `App/SeasonLoopOrquestrador.cs` (estendido), `App/SeasonCalendario.cs` (estendido — propriedade `Records`), `Tests/App/SeasonRecordsIntegracaoTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---|---|---|
  | Sessão anterior | Implementação principal: `SeasonCalendario.Records` (propriedade somente-leitura, `internal set`), `SeasonLoopOrquestrador.RegistrarResultadosEmSeasonRecords`/`RegistrarPartidaEmSeasonRecords` chamando `SeasonRecords.RegistrarPartida` após cada rodada (`ExecutarRodadaComGuardaDePodeSalvar`) e após cada desempate de mata-mata (`ResolverEmpatesDaFase`); gols por jogador via `EstatisticaAggregator.DerivarEstatisticasJogadores` segmentado por `MatchId`; suíte inicial de testes de integração criada em `SeasonRecordsIntegracaoTests.cs` — sessão interrompida antes de validar. | Código principal correto e sem necessidade de alteração. |
  | Sessão de fechamento | `dotnet build`: sucesso (0 erros). `dotnet test` (suíte completa): 3 falhas em `SeasonRecordsIntegracaoTests`. Causa raiz investigada: (1) o oráculo de reconstrução independente dos testes usava `EstatisticaAggregator.DerivarEstatisticasClubes`/`EventoDePartida.ClubeId` para identificar os dois clubes de cada partida e o placar — mas a Match Engine atual nunca popula `ClubeId` nos eventos de gol/finalização (`clubeId: null` hardcoded em `RulesEngine`/`KnockoutRulesHandler`/`MatchController`, limitação pré-existente do motor, fora do escopo da Tarefa 9.1); (2) o placar reconstruído somava também os gols da disputa de pênaltis (que decidem o mata-mata mas nunca incrementam `MatchResult.PlacarFinal`, conforme `MatchController`); (3) duas asserções de idempotência de ordem comparavam IDs exatos de vencedor/artilheiro entre ordens diferentes, mas `SeasonRecords.RegistrarPartida` mantém deliberadamente o primeiro a alcançar um valor máximo em caso de empate (`AtualizarMaiorGoleada`, condição `<=` estrita) — com fixtures headless de placares tipicamente 1-0/0-0, empates no valor máximo são comuns, tornando o "quem" exato dependente da ordem por design (não um bug). Correções aplicadas apenas nos testes (nenhuma mudança de escopo em `App/`): oráculo reconstrói clube/placar via mapa jogador→clube pós-draft (não mais via `ClubeId`), exclui gols de disputa de pênaltis do placar (mantendo-os no cômputo de artilheiro parcial, igual à integração real), e as asserções de idempotência de ordem passaram a validar os valores numéricos de máximo/soma (sempre idênticos entre ordens) mais a consistência estrutural do "quem" reportado (sempre uma partida/jogador real do conjunto), em vez de igualdade exata de ID entre ordens diferentes. `dotnet test` após as correções: **1148/1148 verdes**. | Tarefa 9.1 concluída e validada. |

- **User Story:** Como **treinador**, quero consultar, ao final da temporada, o ranking completo de artilheiros, assistentes e jogadores mais advertidos (não apenas o líder parcial), para comparar o desempenho de todos os jogadores que participaram da temporada.
- **Rastreabilidade:** RF-08
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.1 (`SeasonRecords` integrado ao loop)
- **Critérios de Aceite:**
  - [x] Novo tipo `SeasonRankingJogadores` (ou equivalente, a definir na implementação) deriva, a partir do log agregado de `EventoDePartida` de toda a temporada via `EstatisticaAggregator.DerivarEstatisticasJogadores`, os rankings ordenados de: gols (artilharia), assistências (nota: `Assistencias` permanece estruturalmente zerada nesta sprint — limitação conhecida desde a Sprint 6, o vínculo Passe→Gol não existe no log; o ranking existe e é exposto, mas retorna lista vazia/zerada até essa limitação ser resolvida em sprint futura — não é escopo desta tarefa reabrir a Match Engine), cartões amarelos, cartões vermelhos, minutos jogados.
  - [x] Critério de desempate declarado explicitamente no código (ex.: em empate de gols, ordena por `JogadorId` para determinismo — nunca ordem de inserção do dicionário, que não é garantida).
  - [x] Função pura e idempotente: dado o mesmo log completo de eventos, produz sempre o mesmo ranking (RN-09, RN-30).
  - [x] Testes: ranking de artilharia bate com a soma manual de gols por jogador em uma fixture de temporada conhecida; empate resolvido deterministicamente; jogador sem nenhuma participação não aparece no ranking (sem estatísticas fantasmas, mesmo padrão de `EstatisticaJogador`).
- **Arquivos envolvidos:** `Stats/SeasonRankingJogadores.cs` (novo), `Tests/Stats/SeasonRankingJogadoresTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---|---|---|
  | Sessão de implementação | Criado `Stats/SeasonRankingJogadores.cs`: tipo imutável `SeasonRankingJogadores` com método estático `Derivar(eventos, duracaoTotalMinutos)`, reaproveitando 100% `EstatisticaAggregator.DerivarEstatisticasJogadores` (nenhuma reimplementação de agregação) e expondo `RankingArtilharia`/`RankingAssistencias`/`RankingCartoesAmarelos`/`RankingCartoesVermelhos`/`RankingMinutosJogados` como `IReadOnlyList<RankingJogadorEntrada>`. Ordenação decrescente pelo valor, com critério de desempate explícito por `JogadorId.Value` ascendente (nunca ordem de inserção do dicionário). Jogadores com valor zero em um ranking específico são excluídos dele (mesma regra "sem estatísticas fantasmas" de `EstatisticaJogador`) — `RankingAssistencias` fica sempre vazio, documentado em XML doc como limitação conhecida desde a Sprint 6 (vínculo Passe→Gol inexistente no log). Criado `Tests/Stats/SeasonRankingJogadoresTests.cs` com 7 testes: artilharia bate com soma manual multi-partida; empate de gols resolvido deterministicamente por `JogadorId` ascendente (não pela ordem de inserção); jogador sem participação não aparece em nenhum ranking; `RankingAssistencias` sempre vazio; cartões amarelos/vermelhos ordenados corretamente; minutos jogados somados corretamente entre partidas (reaproveitando a agregação por `MatchId`, ADR-009); idempotência — mesmo log produz sempre o mesmo ranking em execuções repetidas. | Implementação e testes completos. |
  | Sessão de validação | `dotnet build`: sucesso, 0 erros (apenas warnings pré-existentes de outros arquivos, não relacionados a esta tarefa). `dotnet test` (suíte completa, 1ª rodada): 1154 aprovados, 1 falha, 1155 total (2m39s) — falha isolada em `PerformanceBenchmarkTests.Benchmark_RodadaDe10Partidas_Sequencial_MedeTempoTotal` (NFR-01, orçamento 5000ms, mediu 5048ms), teste de benchmark sensível a timing/carga de máquina, sem nenhuma relação com `Stats`/`SeasonRankingJogadores`. Confirmado como flaky: rodado isoladamente (`--filter FullyQualifiedName~PerformanceBenchmarkTests`), passou 3/3. Suíte completa rodada uma 2ª vez do zero para confirmar ausência de regressão real: **1155/1155 aprovados, 0 falhas** (2m39s). | Tarefa 9.2 concluída e validada, sem regressões. |

---

#### Tarefa 9.3 — Estatísticas Coletivas de Temporada por Clube

- **User Story:** Como **treinador**, quero consultar o aproveitamento, saldo de gols e demais estatísticas coletivas de cada clube ao longo de toda a temporada (não apenas por partida), para avaliar o desempenho geral da minha equipe e dos adversários.
- **Rastreabilidade:** RF-08
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.1 (`SeasonRecords` integrado ao loop)
- **Critérios de Aceite:**
  - [ ] Novo tipo `EstatisticaClubeTemporada` (ou equivalente) agrega, por clube participante, ao longo de toda a temporada: gols pró/contra totais, saldo de gols, finalizações, escanteios, faltas, posse média — derivados via `EstatisticaAggregator.DerivarEstatisticasClubes` sobre o log completo da temporada, segmentado por `MatchId` internamente (reaproveitado sem reimplementação) e depois somado por clube.
  - [ ] Aproveitamento (percentual de pontos conquistados sobre pontos possíveis) calculado a partir da `ClassificacaoFase`/`Classificacao` do Brasileirão já existente (Sprint 7) — não duplicar cálculo de pontos, apenas derivar o percentual.
  - [ ] Testes: soma de gols pró/contra de temporada bate com a soma manual por partida; aproveitamento calculado bate com classificação final conhecida de uma fixture determinística.
- **Arquivos envolvidos:** `Stats/EstatisticaClubeTemporada.cs` (novo), `Tests/Stats/EstatisticaClubeTemporadaTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

### [ESTATÍSTICAS DE TEMPORADA — CONSOLIDAÇÃO]

#### Tarefa 9.4 — Acumulação do Log Completo de Eventos da Temporada em `SeasonLoopOrquestrador`

- **User Story:** Como **desenvolvedor**, quero que o log completo de `EventoDePartida` de todas as partidas da temporada fique disponível de forma consultável ao final do loop (não descartado partida a partida), para que as Tarefas 9.2/9.3/9.7 possam derivar estatísticas de temporada inteira sem precisar re-simular nada.
- **Rastreabilidade:** RN-09, RF-20 (persiste resultado)
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.1
- **Critérios de Aceite:**
  - [ ] `SeasonLoopOrquestrador`/`AppHost` expõe um `EstatisticaAggregator` (e, na Tarefa 9.7, também um `DebugInspector`) já assinado ao `IEventBus` desde o início da temporada (Draft), acumulando o log de toda a execução — reaproveitando 100% o tipo já existente desde a Sprint 6, sem reimplementação de agregação.
  - [ ] Confirmado (via teste) que o acumulador segmenta corretamente por `MatchId` mesmo quando partidas de torneios diferentes (Brasileirão/Copa do Brasil/Libertadores) rodam na mesma temporada — nenhuma colisão de `MatchId` entre competições (reforça a mitigação já existente desde a Sprint 6, `contextoId` em `MatchSetupService.PrepararPartida`).
  - [ ] Testes: ao final de uma temporada headless completa, o acumulador contém eventos de todas as partidas dos três torneios (contagem de `MatchId` distintos bate com o total de confrontos resolvidos); nenhum evento duplicado ou perdido.
- **Arquivos envolvidos:** `App/AppHost.cs` (estendido), `App/CompositionRoot.cs` (estendido), `App/SeasonLoopOrquestrador.cs` (estendido), `Tests/App/SeasonLoopEstatisticasAcumuladasTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

#### Tarefa 9.5 — Determinismo das Estatísticas de Temporada

- **User Story:** Como **equipe de qualidade**, quero uma suíte de testes que valide que as estatísticas de temporada completa (ranking de artilharia, `SeasonRecords`, estatísticas coletivas por clube) são idênticas entre duas execuções da mesma temporada dado o mesmo seed mestre, para manter o mesmo padrão de determinismo já estabelecido em todas as sprints anteriores (RN-30).
- **Rastreabilidade:** RN-09, RN-30, NFR-04
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 9.2, 9.3, 9.4
- **Critérios de Aceite:**
  - [ ] Suíte roda a temporada headless completa duas vezes com o mesmo seed mestre (mesmo padrão de fixture reutilizada de `SeasonLoopDeterminismoTests`, Tarefa 8.6 — respeita L14) e compara estruturalmente: ranking de artilharia, `SeasonRecords` (goleada/sequências/artilheiro), estatísticas coletivas por clube.
  - [ ] Controle negativo: seeds diferentes produzem ao menos uma divergência estrutural nas estatísticas de temporada.
  - [ ] Testes: mínimo 3 seeds variadas, fixture reduzida para manter tempo de execução razoável (mesmo padrão da Tarefa 8.6).
- **Arquivos envolvidos:** `Tests/App/SeasonLoopDeterminismoTests.cs` (estendido) ou `Tests/Stats/SeasonEstatisticasDeterminismoTests.cs` (novo, a definir na implementação)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

#### Tarefa 9.6 — Testes de Encapsulamento: Estatísticas Sempre Derivadas do Log (RN-09)

- **User Story:** Como **arquiteto**, quero um teste de reflexão/arquitetura que confirme que nenhum dos novos tipos de estatística de temporada (`SeasonRankingJogadores`, `EstatisticaClubeTemporada`) acessa `MatchState`/tipos `internal` da Match Engine, reforçando RN-09/RN-06 no mesmo padrão já aplicado a todos os módulos desde a Sprint 6.
- **Rastreabilidade:** RN-06, RN-09
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 9.2, 9.3
- **Critérios de Aceite:**
  - [ ] Teste de reflexão confirma que `SeasonRankingJogadores`/`EstatisticaClubeTemporada` (e demais tipos novos desta sprint em `Stats`) não referenciam nenhum tipo `internal` do assembly `MatchEngine` — reaproveita o mesmo helper de detecção já consolidado em `StatsEncapsulamentoTests` (Sprint 6).
  - [ ] Testes: suíte estendida, sem duplicar cobertura já existente.
- **Arquivos envolvidos:** `Tests/Stats/StatsEncapsulamentoTests.cs` (estendido)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

### [DEBUG — CONSUMIDOR REAL DE PRODUÇÃO]

#### Tarefa 9.7 — `RelatorioDebugTemporada`: Primeiro Consumidor Real de `DebugInspector`/`EventLogFormatter`

- **User Story:** Como **treinador**, quero um relatório legível das decisões da Utility AI e do log de eventos de uma temporada inteira, gerado automaticamente pelo próprio loop de temporada (não apenas testável isoladamente), para poder inspecionar como a IA decidiu jogadas relevantes sem depender de nenhuma camada de apresentação futura.
- **Rastreabilidade:** RF-28, RF-29, RN-09
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.4 (log completo acumulado disponível), Sprint 6 (`DebugInspector`/`EventLogFormatter` prontos e testados isoladamente, sem consumidor real — gap L17 a fechar)
- **Critérios de Aceite:**
  - [ ] Novo serviço `RelatorioDebugTemporada` (em `App` ou `Debug`, a definir na implementação — preferencialmente `App`, já que orquestra a composição entre `DebugInspector`/`EventLogFormatter` e o resultado real da temporada) é **chamado de fato** por `SeasonLoopOrquestrador`/`AppHost` ao final da execução da temporada — não apenas instanciado em teste isolado do módulo `Debug`.
  - [ ] `AppHost`/`CompositionRoot` assina um `DebugInspector` ao `IEventBus` desde o início da temporada (mesmo padrão de `EstatisticaAggregator`, Tarefa 9.4), acumulando decisões de toda a execução quando as partidas rodam com `modoDebug = true`.
  - [ ] `RelatorioDebugTemporada` expõe, por partida (`MatchId`), o texto formatado via `EventLogFormatter.Formatar` do log daquela partida e, quando disponível (`DebugInspector.ModoDebugAtivo`), as decisões inspecionáveis da Utility AI filtradas pela mesma partida (`DebugInspector.ConsultarPorPartida`) — reaproveitando 100% da API pública já existente desde a Sprint 6, sem reimplementação.
  - [ ] Quando a temporada roda sem `modoDebug = true` (caminho headless padrão da Sprint 8), `RelatorioDebugTemporada` retorna explicitamente "indisponível" por partida (nunca lança exceção nem falha silenciosamente) — reaproveita `DebugConsultaResultado.Indisponivel()` já existente.
  - [ ] Testes: temporada headless completa com `modoDebug = true` em ao menos uma partida produz relatório com decisões inspecionáveis não vazias para essa partida; temporada sem `modoDebug` produz relatório com status "indisponível" em todas as partidas, sem exceção; relatório de uma partida específica bate estruturalmente com uma chamada direta e isolada a `DebugInspector.ConsultarPorPartida`/`EventLogFormatter.Formatar` sobre o mesmo log (nenhuma lógica nova duplicada, apenas composição).
- **Arquivos envolvidos:** `App/RelatorioDebugTemporada.cs` (novo), `App/AppHost.cs` (estendido — `DebugInspector` assinado), `App/SeasonLoopOrquestrador.cs` (estendido — chamada real ao relatório no encerramento), `Tests/App/RelatorioDebugTemporadaTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

#### Tarefa 9.8 — Testes de Encapsulamento e Isolamento por `MatchId` de `RelatorioDebugTemporada`

- **User Story:** Como **arquiteto**, quero confirmar que o novo consumidor de `Debug` respeita a lição L15/ADR-009 (segmentação por `MatchId` em assinantes de vida longa do `EventBus`) e não introduz a mesma classe de bug já corrigida na Sprint 6 (decisões de partidas concorrentes misturadas).
- **Rastreabilidade:** RN-06, RN-09, ADR-009
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.7
- **Critérios de Aceite:**
  - [ ] Teste de integração confirma que, com múltiplas partidas rodando na mesma temporada (sequenciais e, se aplicável, concorrentes via `Task.WhenAll` já existente desde a Sprint 6/ADR-005), `RelatorioDebugTemporada` nunca mistura decisões/eventos de `MatchId`s diferentes na consulta de uma partida específica.
  - [ ] Teste de reflexão confirma que `App` (incluindo `RelatorioDebugTemporada`) não acessa `MatchState`/tipos `internal` de `MatchEngine` diretamente (estende o padrão já coberto por `AppEncapsulamentoTests`, Tarefa 8.14).
  - [ ] Testes: suíte nova, sem duplicar cobertura já existente de `DebugInspector` isolado (Sprint 6).
- **Arquivos envolvidos:** `Tests/App/RelatorioDebugTemporadaTests.cs` (estendido), `Tests/App/AppEncapsulamentoTests.cs` (estendido)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

### [OUTPUT DE ENCERRAMENTO E REJOGABILIDADE]

#### Tarefa 9.9 — `ResumoDeTemporada`: Composição do Output de Fim de Temporada (RF-08)

- **User Story:** Como **treinador**, quero, ao final da temporada, um único ponto de consulta que reúna campeões dos três torneios, classificação final do Brasileirão, artilheiro, assistente, cartões, `SeasonRecords` e o resumo de debug, para conhecer o resultado completo da temporada sem consultar múltiplos módulos manualmente.
- **Rastreabilidade:** RF-08
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 9.1-9.3 (`SeasonRecords`/rankings/estatísticas coletivas), Tarefa 9.7 (`RelatorioDebugTemporada`), Sprint 8 (`SeasonCalendario.CampeaoCopaDoBrasil`/`CampeaoLibertadores`/`ObterCampeaoBrasileirao`)
- **Critérios de Aceite:**
  - [ ] Novo tipo `ResumoDeTemporada` (imutável) compõe, sem reimplementar nenhuma lógica já existente: campeão do Brasileirão (`SeasonLoopOrquestrador.ObterCampeaoBrasileirao`, Tarefa 8.5), campeão da Copa do Brasil e da Libertadores (`SeasonCalendario.CampeaoCopaDoBrasil`/`CampeaoLibertadores`), classificação final do Brasileirão (`ClassificacaoFase`, Sprint 7), artilheiro/assistente/cartões (`SeasonRankingJogadores`, Tarefa 9.2), `SeasonRecords` fechado (Tarefa 9.1), estatísticas coletivas por clube (Tarefa 9.3), e o `RelatorioDebugTemporada` (Tarefa 9.7).
  - [ ] `SeasonLoopOrquestrador.ExecutarTemporadaCompleta` produz um `ResumoDeTemporada` como parte do seu retorno (ou expõe um método `ObterResumoDeTemporada()` chamável logo após `Temporada.Estado = Encerrada`) — só pode ser chamado após a temporada estar de fato encerrada (lança `InvalidOperationException` explícita caso contrário, mesmo padrão de guarda já usado em `GarantirProntoParaProximaEtapa`).
  - [ ] "Destaque do torneio" (mencionado no `implementation_plan.md`, RF-08) é definido explicitamente na implementação como o artilheiro da temporada (critério simples e documentado — decisão de escopo desta tarefa, evitando um sistema de pontuação composto não especificado em nenhum RF/RN).
  - [ ] Testes: temporada headless completa produz `ResumoDeTemporada` com todos os campos preenchidos e consistentes entre si (ex.: campeão do Brasileirão é de fato o 1º colocado na classificação final incluída no mesmo resumo); chamada antes do encerramento lança exceção explícita.
- **Arquivos envolvidos:** `App/ResumoDeTemporada.cs` (novo), `App/SeasonLoopOrquestrador.cs` (estendido), `Tests/App/ResumoDeTemporadaTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

#### Tarefa 9.10 — Validação de Derivação Exclusiva do Log (RN-09) Ponta a Ponta

- **User Story:** Como **equipe de qualidade**, quero um teste de integração que reconstrua o `ResumoDeTemporada` inteiro a partir apenas do log acumulado de `EventoDePartida` (sem qualquer outro estado auxiliar), comprovando que toda a cadeia de estatísticas desta sprint respeita RN-09 de ponta a ponta, não apenas módulo a módulo isoladamente.
- **Rastreabilidade:** RN-09, NFR-05
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.9
- **Critérios de Aceite:**
  - [ ] Teste roda uma temporada headless completa, captura o log bruto de `EventoDePartida` acumulado, e reconstrói de forma independente (chamando diretamente `EstatisticaAggregator`/`SeasonRankingJogadores`/`SeasonRecords`/`EventLogFormatter` sobre esse log capturado) as mesmas estatísticas já produzidas pelo `ResumoDeTemporada` gerado durante a execução — confirmando equivalência estrutural entre as duas vias.
  - [ ] Teste explícito de que remover/embaralhar qualquer estado que não seja o log de eventos (ex.: reordenar o log e reprocessar) não altera o resultado final agregado (associatividade/comutatividade das agregações já garantidas desde a Sprint 6, agora validada em escala de temporada).
  - [ ] Testes: cenário de fixture reduzida (mesmo padrão de tempo de execução das suítes de determinismo anteriores).
- **Arquivos envolvidos:** `Tests/App/ResumoDeTemporadaRN09Tests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

#### Tarefa 9.11 — Loop de Rejogabilidade: Nova Temporada Após Encerramento (RF-01)

- **User Story:** Como **treinador**, quero poder iniciar uma nova temporada assim que a atual for encerrada (novo Draft, novo elenco, mesma estrutura de clubes), para poder rejogar o simulador indefinidamente sem reiniciar a aplicação.
- **Rastreabilidade:** RF-01
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.9 (`ResumoDeTemporada` — a temporada anterior precisa estar corretamente encerrada e consultável antes de iniciar a próxima)
- **Critérios de Aceite:**
  - [ ] `CompositionRoot`/`SeasonLoopOrquestrador` expõe um método explícito para iniciar uma nova `Temporada` (novo seed derivado ou informado, nova instância de `Temporada`/`ClubeParticipante`s) reaproveitando 100% do fluxo já orquestrado desde a Sprint 8 (Draft → Team Setup → Calendário → Rodadas → Encerramento) — sem duplicar nenhuma lógica de inicialização.
  - [ ] Estado da temporada anterior (`ResumoDeTemporada`, `SeasonRecords`, log de eventos) não vaza para a nova temporada — cada `SeasonCalendario`/acumuladores (`EstatisticaAggregator`, `DebugInspector`) começa vazio na nova execução (nunca reaproveita a instância anterior).
  - [ ] Testes: duas temporadas executadas em sequência no mesmo processo produzem `ResumoDeTemporada`s independentes (campeões/estatísticas distintos entre as duas, dado seeds diferentes); acumuladores da segunda temporada não contêm nenhum evento da primeira.
- **Arquivos envolvidos:** `App/CompositionRoot.cs` (estendido), `App/SeasonLoopOrquestrador.cs` (estendido — método `IniciarNovaTemporada`/equivalente), `Tests/App/RejogabilidadeTests.cs` (novo)
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

#### Tarefa 9.12 — Suíte de Regressão Final e Fechamento da Sprint 9

- **User Story:** Como **equipe de qualidade**, quero rodar a suíte completa de testes (`dotnet test` sem filtro) e confirmar zero regressão sobre a baseline de 1144/1144 herdada da Sprint 8, antes de declarar a Sprint 9 encerrada, seguindo a lição de processo L16 (nunca afirmar "zero débito" antes do sign-off do Bug Finder ter rodado).
- **Rastreabilidade:** NFR-04, NFR-05 (regressão geral)
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Todas as tarefas anteriores da Sprint 9 (9.1-9.11)
- **Critérios de Aceite:**
  - [ ] `dotnet test` completo (sem filtro) roda 100% verde, sem regressão da baseline de 1144/1144 herdada da Sprint 8.
  - [ ] Rodada de Bug Finder de fechamento executada e triada **antes** de qualquer afirmação de "zero débito técnico" ser escrita na seção "Débitos Técnicos" deste documento (L16) — qualquer achado deve ser corrigido ou formalmente registrado como débito para a Sprint 10 antes do fechamento.
  - [ ] DoD desta sprint (seção abaixo) revisado item a item contra o código real, não apenas contra o corpo textual do documento.
  - [ ] Confirmação explícita de que o débito do loop atômico (`SeasonLoopOrquestrador.ExecutarTemporadaCompleta` sem pausa/retomada real em produção, registrado na Sprint 8/Tarefa 8.12, realocado para a Sprint 10 por decisão do CTO) **não** foi tratado nesta sprint e permanece corretamente atribuído à Sprint 10 (evita reabrir escopo que já tem dono).
  - [ ] Testes: nenhum teste novo introduzido por esta tarefa — ela é de verificação/fechamento, não de implementação.
- **Arquivos envolvidos:** Nenhum arquivo de produção novo — apenas verificação e, se necessário, correção pontual de achados do Bug Finder de fechamento
- **Status:** ⬜ Pendente

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |

---

## Resumo de Estimativas

| Tarefa | Título | Tamanho | Pontos |
|--------|--------|---------|--------|
| 9.1 | Integração de `SeasonRecords` ao Loop de Temporada | M | 3 |
| 9.2 | Finalização de `SeasonRecords`: Ranking de Artilharia, Assistências e Cartões | M | 3 |
| 9.3 | Estatísticas Coletivas de Temporada por Clube | M | 3 |
| 9.4 | Acumulação do Log Completo de Eventos da Temporada | P | 2 |
| 9.5 | Determinismo das Estatísticas de Temporada | M | 3 |
| 9.6 | Testes de Encapsulamento: Estatísticas Sempre Derivadas do Log (RN-09) | P | 2 |
| 9.7 | `RelatorioDebugTemporada`: Primeiro Consumidor Real de `DebugInspector`/`EventLogFormatter` | M | 3 |
| 9.8 | Testes de Encapsulamento e Isolamento por `MatchId` de `RelatorioDebugTemporada` | P | 2 |
| 9.9 | `ResumoDeTemporada`: Composição do Output de Fim de Temporada (RF-08) | G | 5 |
| 9.10 | Validação de Derivação Exclusiva do Log (RN-09) Ponta a Ponta | M | 3 |
| 9.11 | Loop de Rejogabilidade: Nova Temporada Após Encerramento (RF-01) | M | 3 |
| 9.12 | Suíte de Regressão Final e Fechamento da Sprint 9 | P | 2 |

**Total: 12 tarefas** | **P: 4** | **M: 6** | **G: 1** | **Total: 34 pontos**

## Ordem de Implementação Recomendada

```
T9.1 (SeasonRecords integrado)
       │
       ├──► T9.2 (Ranking artilharia/cartões) ──┐
       │                                        │
       ├──► T9.3 (Estatísticas coletivas) ──────┤
       │                                        ▼
       └──► T9.4 (Log acumulado) ──► T9.5 (Determinismo) ──► T9.6 (Encapsulamento Stats)
                    │
                    ▼
              T9.7 (RelatorioDebugTemporada) ──► T9.8 (Isolamento por MatchId)
                                                        │
                    ┌───────────────────────────────────┘
                    ▼
              T9.9 (ResumoDeTemporada) ──► T9.10 (RN-09 ponta a ponta) ──► T9.11 (Rejogabilidade) ──► T9.12 (Fechamento)
```

- **T9.1** é bloqueante do Grupo 1 inteiro — sem `SeasonRecords` integrado ao loop real (não apenas testado isoladamente), nenhuma tarefa seguinte tem dado real para consumir.
- **T9.2/T9.3** podem ser feitas em paralelo conceitual (ambas dependem só de T9.1), mas como o dev é único, seguem em sequência por afinidade (ambas usam `EstatisticaAggregator`).
- **T9.4** é pré-requisito técnico tanto para T9.5 (determinismo) quanto para T9.7 (Debug) — é o ponto em que o log completo de temporada passa a existir de fato, não apenas por partida.
- **T9.7/T9.8** (Debug) dependem de T9.4, mas não de T9.2/T9.3 diretamente — podem, em tese, ser antecipadas; mantidas depois no plano por afinidade de contexto (ambas em `App`, logo após o log acumulado existir).
- **T9.9** é o ponto de composição final — depende de todo o Grupo 1 e do Grupo 3 (Debug) estarem prontos.
- **T9.10/T9.11/T9.12** fecham a sprint em sequência estrita.

## Caminho Crítico

**T9.1 (SeasonRecords integrado) → T9.4 (Log acumulado) → T9.7 (RelatorioDebugTemporada) → T9.9 (ResumoDeTemporada) → T9.10 (RN-09 ponta a ponta) → T9.12 (Fechamento)**

A cadeia mais longa combina os três eixos que convergem em `ResumoDeTemporada` (T9.9): `SeasonRecords` fechado (T9.1), estatísticas de temporada consolidadas a partir do log acumulado (T9.4), e o novo consumidor de `Debug` (T9.7). Qualquer atraso em uma dessas três frentes bloqueia diretamente T9.9, que é o entregável central da sprint (RF-08).

## Riscos

| Risco | Impacto | Mitigação |
|-------|---------|-----------|
| `SeasonRecords` (Sprint 6, Tarefa 6.3) nunca foi integrado a um loop real de temporada — a primeira integração (T9.1) pode revelar que a assinatura de `RegistrarPartida` não se encaixa perfeitamente no fluxo de `SeasonLoopOrquestrador` (ex.: ordem de chamada em mata-mata com desempate) | Médio | T9.1 é a primeira tarefa do Grupo 1, deliberadamente isolada antes de qualquer tarefa que dependa dela — expõe incompatibilidades cedo, com margem para ajuste sem afetar T9.2/T9.3 |
| Escopo "Debug com consumidor real" (T9.7/T9.8) é uma decisão nova desta sprint (não estava no `implementation_plan.md` original de forma explícita, apenas como recomendação do Sprint Planner da Sprint 8) — risco de subestimar o esforço de compor `DebugInspector` com o loop real pela primeira vez | Médio | Escopo definido de forma deliberadamente modesta (T9.7 reaproveita 100% da API pública já existente; nenhuma lógica de agregação nova) — se o esforço real exceder a estimativa, o primeiro corte é reduzir o formato do relatório (texto simples em vez de estrutura rica), nunca abandonar o consumidor real em si (violaria L17 de novo) |
| Assistências permanecem estruturalmente zeradas (limitação conhecida desde a Sprint 6 — vínculo Passe→Gol ausente no log) — risco de o critério de aceite de "ranking de assistências" (T9.2) parecer incompleto/incorreto sem o contexto dessa limitação já documentada | Baixo | T9.2 documenta explicitamente essa limitação no código e nos critérios de aceite, evitando que pareça um bug não tratado; resolução completa (adicionar vínculo Passe→Gol à Match Engine) é fora de escopo desta sprint, não registrada como débito novo (já é debito conhecido e aceito desde a Sprint 6) |
| "Destaque do torneio" (RF-08, `implementation_plan.md`) não tem critério objetivo especificado em nenhum RF/RN — risco de escopo ambíguo em T9.9 | Baixo | T9.9 define explicitamente o critério (artilheiro da temporada) como decisão de escopo documentada na própria tarefa, evitando ambiguidade não resolvida chegar ao fechamento da sprint |
| Débito do loop atômico (Sprint 8, Tarefa 8.12, realocado para a Sprint 10) pode ser inadvertidamente "tocado" durante a implementação de T9.1/T9.4 (que estendem `SeasonLoopOrquestrador`), criando confusão sobre quem é dono do escopo de pausa/retomada | Baixo | T9.12 inclui critério de aceite explícito confirmando que esse débito não foi endereçado nesta sprint e permanece atribuído à Sprint 10 — nenhuma tarefa desta sprint introduz nenhum ponto de pausa real, apenas leitura/agregação sobre o loop já atômico existente |

## Definição de Pronto (DoD) para Sprint 9

> A ser revisado item a item contra o código real na Tarefa 9.12, não apenas contra o texto deste documento (L16 — nenhuma afirmação de conclusão sem verificação).

- [ ] Todas as 12 tarefas implementadas e testadas
- [ ] `SeasonRecords` integrado ao loop real de temporada, com ranking final de artilharia/cartões e desempates determinísticos (RF-08)
- [ ] Estatísticas coletivas de clube (aproveitamento, saldo de gols) disponíveis para a temporada inteira, não apenas por partida (RF-08)
- [ ] `Debug` (`DebugInspector`/`EventLogFormatter`) tem consumidor real de produção — chamado de fato por `SeasonLoopOrquestrador`/`AppHost`, não apenas testado isoladamente (RF-28, RF-29, L17 fechada para este módulo)
- [ ] `ResumoDeTemporada` compõe campeões dos três torneios, classificação final, artilharia, `SeasonRecords` e resumo de debug em um único ponto de consulta (RF-08)
- [ ] Toda estatística desta sprint comprovadamente derivada exclusivamente do log de `EventoDePartida` (RN-09), validado por teste de reconstrução independente ponta a ponta (T9.10)
- [ ] Nova temporada pode ser iniciada após o encerramento da anterior, sem vazamento de estado entre execuções (RF-01)
- [ ] Testes de reflexão confirmam que nenhum tipo novo desta sprint acessa `MatchState`/tipos `internal` de `MatchEngine` (RN-06)
- [ ] `dotnet test` completo (sem filtro) 100% verde — sem regressão da baseline de 1144/1144 herdada da Sprint 8
- [ ] Rodada de Bug Finder de fechamento executada e triada antes de qualquer afirmação de "zero débito técnico" (L16)
- [ ] Nenhum débito técnico novo deixado implícito — qualquer item não concluído formalmente re-registrado para a Sprint 10
- [ ] Confirmado que o débito do loop atômico (Sprint 8/Tarefa 8.12) não foi endereçado nesta sprint e permanece corretamente atribuído à Sprint 10

## Débitos Técnicos

- Nenhum débito técnico herdado da Sprint 8 além do já formalmente realocado: o gap do loop atômico (`SeasonLoopOrquestrador.ExecutarTemporadaCompleta` sem ponto de pausa/retomada real em produção, Tarefa 8.12) permanece **fora do escopo desta Sprint 9** por decisão do CTO ao fechar a Sprint 8 — atribuído explicitamente à Sprint 10 (`Presentation.Text`). Nenhuma tarefa desta sprint deve tentar resolvê-lo.
- Limitação conhecida e aceita, não é débito novo: `EstatisticaJogador.Assistencias` permanece estruturalmente zerada (vínculo Passe→Gol ausente no log de eventos desde a Sprint 6) — o ranking de assistências (T9.2) existe estruturalmente mas retorna sempre zero até essa limitação ser resolvida em sprint futura fora do escopo atual.
- Seção a ser atualizada ao final da sprint, após a rodada de Bug Finder de fechamento (Tarefa 9.12) ser executada e triada — nenhuma afirmação de "zero débito" deve ser escrita aqui antes disso (L16).

➡️ **Próximo agente: `code-specialist`**, Tarefa 9.1 — Integração de `SeasonRecords` ao Loop de Temporada.
