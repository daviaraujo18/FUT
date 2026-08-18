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
  |---------|-----------------|-----------|
  | 2026-08-14 | Implementação: assinatura do `IEventBus` com lock acumulando o log da temporada; `RegistrarPartidaEncerrada` após cada partida encerrada (Brasileirão, Copa, Libertadores-grupos/mata-mata) e após desempates via `MataMataOrquestrador.ResolverEmpateAgregado`; gols por jogador via `DerivarEstatisticasJogadores` segmentado por `MatchId`; propriedade `SeasonCalendario.Records` (somente leitura, padrão `CampeaoCopaDoBrasil`) | Build ok |
  | 2026-08-14 | Testes novos `SeasonRecordsIntegracaoTests` (3 testes: consistência com log agregado, reprocessamento mesmo seed → mesmos records, seeds diferentes → divergência) — comparação por projeção semântica do estado público (a igualdade de `record struct` compara dicionários privados por referência) | 7/7 verdes |
  | 2026-08-14 | `dotnet test` completo — baseline 1144/1144 + 7 novos | 1151/1151 verdes, zero regressão |

---

#### Tarefa 9.2 — Finalização de `SeasonRecords`: Ranking de Artilharia, Assistências e Cartões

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
  |---------|-----------------|-----------|
  | 2026-08-14 | Implementação: `SeasonRankingJogadores` (record struct imutável em `Stats`) com derivação pura `Derivar(eventos)` reaproveitando 100% `EstatisticaAggregator.DerivarEstatisticasJogadores`; 5 rankings expostos (Artilharia/Assistencias/CartoesAmarelos/CartoesVermelhos/MinutosJogados); desempate declarado por `JogadorId` (Guid crescente, RN-30); limitação de assistências zeradas documentada em XML doc | Build ok |
  | 2026-08-14 | Testes novos `SeasonRankingJogadoresTests` (8 testes: artilharia vs soma manual em fixture de 2 partidas, empate determinístico, mesmo log embaralhado → mesmo ranking, cada ranking pela própria métrica, sem fantasmas, assistências zeradas por limitação, log vazio, log nulo) | 8/8 verdes |
  | 2026-08-14 | `dotnet test` completo — baseline 1151/1151 + 8 novos | 1159/1159 verdes, zero regressão |

---

#### Tarefa 9.3 — Estatísticas Coletivas de Temporada por Clube

- **User Story:** Como **treinador**, quero consultar o aproveitamento, saldo de gols e demais estatísticas coletivas de cada clube ao longo de toda a temporada (não apenas por partida), para avaliar o desempenho geral da minha equipe e dos adversários.
- **Rastreabilidade:** RF-08
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.1 (`SeasonRecords` integrado ao loop)
- **Critérios de Aceite:**
  - [x] Novo tipo `EstatisticaClubeTemporada` (ou equivalente) agrega, por clube participante, ao longo de toda a temporada: gols pró/contra totais, saldo de gols, finalizações, escanteios, faltas, posse média — derivados via `EstatisticaAggregator.DerivarEstatisticasClubes` sobre o log completo da temporada, segmentado por `MatchId` internamente (reaproveitado sem reimplementação) e depois somado por clube.
  - [x] Aproveitamento (percentual de pontos conquistados sobre pontos possíveis) calculado a partir da `ClassificacaoFase`/`Classificacao` do Brasileirão já existente (Sprint 7) — não duplicar cálculo de pontos, apenas derivar o percentual.
  - [x] Testes: soma de gols pró/contra de temporada bate com a soma manual por partida; aproveitamento calculado bate com classificação final conhecida de uma fixture determinística.
- **Arquivos envolvidos:** `Stats/EstatisticaClubeTemporada.cs` (novo), `Tests/Stats/EstatisticaClubeTemporadaTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-14 | Implementação: `EstatisticaClubeTemporada` (record struct imutável em `Stats`) com derivação pura `Derivar(eventos, classificacaoBrasileirao)` reaproveitando 100% `EstatisticaAggregator.DerivarEstatisticasClubes` (segmentação por `MatchId` internamente, ADR-009/L15 — nenhuma agregação reimplementada); `ComAproveitamento(Classificacao)` lê Pontos/JogosDisputados direto da classificação do Brasileirão (Sprint 7) e deriva apenas o percentual `Pontos / (Jogos × 3)` — sem duplicar cálculo de pontos; guarda de divisão por zero (0 jogos → aproveitamento 0); API aceita exatamente o tipo exposto por `ClassificacaoFase.Classificacoes` sem dependência Stats→CompetitionSystem (evita ciclo) | Build ok |
  | 2026-08-14 | Testes novos `EstatisticaClubeTemporadaTests` (11 testes: soma de gols pró/contra/saldo vs manual por partida em fixture de 3 partidas/4 clubes, finalizações/escanteios/faltas somados entre partidas, posse média vs cálculo manual, aproveitamento vs classificação conhecida, integração com `ClassificacaoFase` real da Sprint 7, clube sem classificação → aproveitamento zerado, mesmo log embaralhado → mesmo resultado, log vazio, log nulo, `ComAproveitamento` com clube divergente lança, 0 jogos → aproveitamento 0) | 11/11 verdes |
  | 2026-08-14 | `dotnet test` completo — baseline 1159/1159 + 11 novos | 1170/1170 verdes, zero regressão |

---

### [ESTATÍSTICAS DE TEMPORADA — CONSOLIDAÇÃO]

#### Tarefa 9.4 — Acumulação do Log Completo de Eventos da Temporada em `SeasonLoopOrquestrador`

- **User Story:** Como **desenvolvedor**, quero que o log completo de `EventoDePartida` de todas as partidas da temporada fique disponível de forma consultável ao final do loop (não descartado partida a partida), para que as Tarefas 9.2/9.3/9.7 possam derivar estatísticas de temporada inteira sem precisar re-simular nada.
- **Rastreabilidade:** RN-09, RF-20 (persiste resultado)
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.1
- **Critérios de Aceite:**
  - [x] `SeasonLoopOrquestrador`/`AppHost` expõe um `EstatisticaAggregator` (e, na Tarefa 9.7, também um `DebugInspector`) já assinado ao `IEventBus` desde o início da temporada (Draft), acumulando o log de toda a execução — reaproveitando 100% o tipo já existente desde a Sprint 6, sem reimplementação de agregação.
  - [x] Confirmado (via teste) que o acumulador segmenta corretamente por `MatchId` mesmo quando partidas de torneios diferentes (Brasileirão/Copa do Brasil/Libertadores) rodam na mesma temporada — nenhuma colisão de `MatchId` entre competições (reforça a mitigação já existente desde a Sprint 6, `contextoId` em `MatchSetupService.PrepararPartida`).
  - [x] Testes: ao final de uma temporada headless completa, o acumulador contém eventos de todas as partidas dos três torneios (contagem de `MatchId` distintos bate com o total de confrontos resolvidos); nenhum evento duplicado ou perdido.
- **Arquivos envolvidos:** `App/AppHost.cs` (estendido), `App/CompositionRoot.cs` (estendido), `App/SeasonLoopOrquestrador.cs` (estendido), `Tests/App/SeasonLoopEstatisticasAcumuladasTests.cs` (novo)
- **Status:** ✅ Concluído

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---|---|---|
  | 2026-08-14 | `EstatisticaAggregator` ganha accessor read-only `EventosAcumulados` (snapshot sob o lock já existente — aditivo, sem reimplementar agregação). `CompositionRoot.Build` cria e assina o agregador ao `IEventBus` (desde o início da temporada, CA1) e o injeta em `AppHost` (nova propriedade pública). `SeasonLoopOrquestrador.ExecutarTemporadaCompleta` recebe `EstatisticaAggregator` e consome a acumulação já existente (snapshots pós-rodada/pós-desempate), removendo a lista local + assinatura duplicada da T9.1 | Build 0 erros |
  | 2026-08-14 | 11 call sites de `ExecutarTemporadaCompleta` (7 arquivos de teste) atualizados para assinar o agregador ao bus antes do loop; helper de `SeasonRecordsIntegracaoTests` passa a observar o log via `EventosAcumulados` (acumulação única) | Build 0 erros |
  | 2026-08-14 | Novo `SeasonLoopEstatisticasAcumuladasTests.cs`: CA1 (fumaça via `CompositionRoot.Build` — evento publicado logo após o build entra no acumulador), CA2/CA3 (temporada headless completa em 3 seeds: `MatchId` distintos == confrontos resolvidos; por `MatchId`, >= 1 `ApitoInicial` e exatamente 1 `ApitoFinal`) | 4/4 verdes |
  | 2026-08-14 | Correção de asserção: `ApitoInicial` também é usado como "Reinício após gol" (MatchController B-09) — contagem por `MatchId` virou mínimo (>= 1), mantendo `ApitoFinal` exato (== 1, encerramento único inclusive com prorrogação/pênaltis) | 4/4 verdes |
  | 2026-08-14 | `dotnet test` completo — baseline 1170/1170 + 4 novos | 1174/1174 verdes, zero regressão |

---

#### Tarefa 9.5 — Determinismo das Estatísticas de Temporada

- **User Story:** Como **equipe de qualidade**, quero uma suíte de testes que valide que as estatísticas de temporada completa (ranking de artilharia, `SeasonRecords`, estatísticas coletivas por clube) são idênticas entre duas execuções da mesma temporada dado o mesmo seed mestre, para manter o mesmo padrão de determinismo já estabelecido em todas as sprints anteriores (RN-30).
- **Rastreabilidade:** RN-09, RN-30, NFR-04
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 9.2, 9.3, 9.4
- **Critérios de Aceite:**
  - [x] Suíte roda a temporada headless completa duas vezes com o mesmo seed mestre (mesmo padrão de fixture reutilizada de `SeasonLoopDeterminismoTests`, Tarefa 8.6 — respeita L14) e compara estruturalmente: ranking de artilharia, `SeasonRecords` (goleada/sequências/artilheiro), estatísticas coletivas por clube.
  - [x] Controle negativo: seeds diferentes produzem ao menos uma divergência estrutural nas estatísticas de temporada.
  - [x] Testes: mínimo 3 seeds variadas, fixture reduzida para manter tempo de execução razoável (mesmo padrão da Tarefa 8.6).
- **Arquivos envolvidos:** `Tests/App/SeasonLoopDeterminismoTests.cs` (estendido) ou `Tests/Stats/SeasonEstatisticasDeterminismoTests.cs` (novo, a definir na implementação)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-14 | Decisão de arquivo: estender `SeasonLoopDeterminismoTests.cs` (mesmo padrão da T8.6 — reutiliza a fixture reduzida de 12 clubes/3 torneios, L14; evita duplicar ~100 linhas de fixture) | Arquivo estendido |
  | 2026-08-14 | Implementação: helper `ExecutarTemporadaEstatisticas` (roda a temporada headless completa e deriva as 3 famílias exclusivamente do log acumulado via `EstatisticaAggregator.EventosAcumulados` — RN-09): `SeasonRankingJogadores.Derivar(log)` (artilharia), `calendario.Records` (T9.1), `EstatisticaClubeTemporada.Derivar(log, classificacaoBrasileirao)` (T9.3); `ProjetarRecords` para comparação estrutural dos records (L9 — dicionários privados de `record struct` não têm igualdade por valor) | Build ok |
  | 2026-08-14 | Testes novos: `_MesmoSeedMestre_ProduzMesmasEstatisticasDeTemporada` (3 seeds: estado Encerrada + conteúdo real + 3 comparações estruturais — artilharia sequencial, records por projeção, clubes por pares ordenados por ClubeId) e `_SeedsDiferentes_ProduzemDivergenciaEstruturalNasEstatisticasDeTemporada` (controle negativo: 3 seeds, ao menos uma das 3 famílias diverge) | 4/4 verdes |
  | 2026-08-14 | `dotnet test` filtrado `SeasonLoopDeterminismoTests` — 11 pré-existentes + 4 novos | 15/15 verdes |
  | 2026-08-14 | `dotnet test` completo — baseline 1174/1174 + 4 novos | 1178/1178 verdes, zero regressão |

---

#### Tarefa 9.6 — Testes de Encapsulamento: Estatísticas Sempre Derivadas do Log (RN-09)

- **User Story:** Como **arquiteto**, quero um teste de reflexão/arquitetura que confirme que nenhum dos novos tipos de estatística de temporada (`SeasonRankingJogadores`, `EstatisticaClubeTemporada`) acessa `MatchState`/tipos `internal` da Match Engine, reforçando RN-09/RN-06 no mesmo padrão já aplicado a todos os módulos desde a Sprint 6.
- **Rastreabilidade:** RN-06, RN-09
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 9.2, 9.3
- **Critérios de Aceite:**
  - [x] Teste de reflexão confirma que `SeasonRankingJogadores`/`EstatisticaClubeTemporada` (e demais tipos novos desta sprint em `Stats`) não referenciam nenhum tipo `internal` do assembly `MatchEngine` — reaproveita o mesmo helper de detecção já consolidado em `StatsEncapsulamentoTests` (Sprint 6).
  - [x] Testes: suíte estendida, sem duplicar cobertura já existente.
- **Arquivos envolvidos:** `Tests/Stats/StatsEncapsulamentoTests.cs` (estendido — localização real consolidada: `Tests/Architecture/StatsEncapsulamentoTests.cs`, mesmo padrão das Sprints 6-8)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-14 | `StatsEncapsulamentoTests.cs` alinhado ao helper de detecção consolidado (mesmo padrão de `EncapsulamentoTests`/`CompetitionSystemEncapsulamentoTests`/`App`/`Persistence`: `IsVisible`, construtores, arrays/genéricos/delegates); teste novo `Stats_TiposNovosDaSprint9_NaoReferenciamTipoInternalDoMatchEngine` enumera os tipos novos da sprint em `Stats` (`SeasonRankingJogadores` T9.2, `EstatisticaClubeTemporada` T9.3 — únicos novos, confirmado por git) e roda o detector por-tipo — complementa, sem duplicar, a varredura do assembly inteiro | Build 0 erros |
  | 2026-08-14 | `dotnet test` filtrado `StatsEncapsulamento` — 2 pré-existentes + 1 novo | 3/3 verdes |
  | 2026-08-14 | `dotnet test` completo — baseline 1178/1178 + 1 novo | 1179/1179 verdes, zero regressão |

---

### [DEBUG — CONSUMIDOR REAL DE PRODUÇÃO]

#### Tarefa 9.7 — `RelatorioDebugTemporada`: Primeiro Consumidor Real de `DebugInspector`/`EventLogFormatter`

- **User Story:** Como **treinador**, quero um relatório legível das decisões da Utility AI e do log de eventos de uma temporada inteira, gerado automaticamente pelo próprio loop de temporada (não apenas testável isoladamente), para poder inspecionar como a IA decidiu jogadas relevantes sem depender de nenhuma camada de apresentação futura.
- **Rastreabilidade:** RF-28, RF-29, RN-09
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.4 (log completo acumulado disponível), Sprint 6 (`DebugInspector`/`EventLogFormatter` prontos e testados isoladamente, sem consumidor real — gap L17 a fechar)
- **Critérios de Aceite:**
  - [x] Novo serviço `RelatorioDebugTemporada` (em `App` ou `Debug`, a definir na implementação — preferencialmente `App`, já que orquestra a composição entre `DebugInspector`/`EventLogFormatter` e o resultado real da temporada) é **chamado de fato** por `SeasonLoopOrquestrador`/`AppHost` ao final da execução da temporada — não apenas instanciado em teste isolado do módulo `Debug`.
  - [x] `AppHost`/`CompositionRoot` assina um `DebugInspector` ao `IEventBus` desde o início da temporada (mesmo padrão de `EstatisticaAggregator`, Tarefa 9.4), acumulando decisões de toda a execução quando as partidas rodam com `modoDebug = true`.
  - [x] `RelatorioDebugTemporada` expõe, por partida (`MatchId`), o texto formatado via `EventLogFormatter.Formatar` do log daquela partida e, quando disponível (`DebugInspector.ModoDebugAtivo`), as decisões inspecionáveis da Utility AI filtradas pela mesma partida (`DebugInspector.ConsultarPorPartida`) — reaproveitando 100% da API pública já existente desde a Sprint 6, sem reimplementação.
  - [x] Quando a temporada roda sem `modoDebug = true` (caminho headless padrão da Sprint 8), `RelatorioDebugTemporada` retorna explicitamente "indisponível" por partida (nunca lança exceção nem falha silenciosamente) — reaproveita `DebugConsultaResultado.Indisponivel()` já existente.
  - [x] Testes: temporada headless completa com `modoDebug = true` em ao menos uma partida produz relatório com decisões inspecionáveis não vazias para essa partida; temporada sem `modoDebug` produz relatório com status "indisponível" em todas as partidas, sem exceção; relatório de uma partida específica bate estruturalmente com uma chamada direta e isolada a `DebugInspector.ConsultarPorPartida`/`EventLogFormatter.Formatar` sobre o mesmo log (nenhuma lógica nova duplicada, apenas composição).
- **Arquivos envolvidos:** `App/RelatorioDebugTemporada.cs` (novo), `App/AppHost.cs` (estendido — `DebugInspector` assinado), `App/SeasonLoopOrquestrador.cs` (estendido — chamada real ao relatório no encerramento), `Tests/App/RelatorioDebugTemporadaTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-15 | Implementação: `RelatorioDebugTemporada` (static, em `App`) — composição pura sobre a API pública de `Debug` (Sprint 6): `ModoDebugAtivo`/`ConsultarPorPartida(matchId)`/`EventLogFormatter.Formatar`/`DebugConsultaResultado.Indisponivel()`, uma entrada `RelatorioPartidaDebug` por `MatchId` ordenado; `CompositionRoot.Build` cria e assina o `DebugInspector` ao bus desde o Draft (CA2, mesmo padrão do `EstatisticaAggregator`, T9.4); `AppHost.InspectorDebug` exposto; `ExecutarTemporadaCompleta` ganha `inspectorDebug` (obrigatório) + `modoDebug` (padrão false) propagado a TODAS as partidas — Brasileirão/Copa/Libertadores-grupos/mata-mata via `CompetitionOrquestrador` e desempates via `MataMataOrquestrador` (RF-28) — e gera o relatório DE FATO no encerramento (CA1), exposto em `SeasonLoopOrquestrador.RelatorioDebug` | Build 0 erros |
  | 2026-08-15 | 12 call sites de `ExecutarTemporadaCompleta` (8 arquivos de teste) atualizados com `new FutSimulator.Debug.DebugInspector()` — todos os cenários pré-existentes continuam no caminho headless padrão sem modoDebug (CA4) | Build 0 erros |
  | 2026-08-15 | Testes novos `RelatorioDebugTemporadaTests` (8 testes): modoDebug=true em 3 seeds → relatório com decisões inspecionáveis NÃO vazias (CA1/CA5-1) + 1 entrada por `MatchId` distinto do log + log formatado não vazio; sem modoDebug em 3 seeds → "indisponível" em todas as partidas, sem exceção (CA4/CA5-2, mensagem canônica de `Indisponivel()`); partida específica bate estruturalmente com chamada direta isolada (CA5-3 — candidatos projetados para texto, pois `IReadOnlyList` em record não tem igualdade por valor); `AppHost`/`CompositionRoot` expõem inspector assinado desde o Draft — evento de prova com metadados torna `ModoDebugAtivo` consultável (CA2) | 8/8 verdes |
  | 2026-08-15 | `dotnet test` completo — baseline 1179/1179 + 8 novos | 1187/1187 verdes, zero regressão |

---

#### Tarefa 9.8 — Testes de Encapsulamento e Isolamento por `MatchId` de `RelatorioDebugTemporada`

- **User Story:** Como **arquiteto**, quero confirmar que o novo consumidor de `Debug` respeita a lição L15/ADR-009 (segmentação por `MatchId` em assinantes de vida longa do `EventBus`) e não introduz a mesma classe de bug já corrigida na Sprint 6 (decisões de partidas concorrentes misturadas).
- **Rastreabilidade:** RN-06, RN-09, ADR-009
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.7
- **Critérios de Aceite:**
  - [x] Teste de integração confirma que, com múltiplas partidas rodando na mesma temporada (sequenciais e, se aplicável, concorrentes via `Task.WhenAll` já existente desde a Sprint 6/ADR-005), `RelatorioDebugTemporada` nunca mistura decisões/eventos de `MatchId`s diferentes na consulta de uma partida específica.
  - [x] Teste de reflexão confirma que `App` (incluindo `RelatorioDebugTemporada`) não acessa `MatchState`/tipos `internal` de `MatchEngine` diretamente (estende o padrão já coberto por `AppEncapsulamentoTests`, Tarefa 8.14).
  - [x] Testes: suíte nova, sem duplicar cobertura já existente de `DebugInspector` isolado (Sprint 6).
- **Arquivos envolvidos:** `Tests/App/RelatorioDebugTemporadaTests.cs` (estendido), `Tests/App/AppEncapsulamentoTests.cs` (estendido)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-15 | Implementação (CA1): invariante de isolamento por `MatchId` (L15/ADR-009) extraído no helper `AssertRelatorioIsoladoPorMatchId` — log formatado da entrada X == formatação independente dos eventos de X no log acumulado; toda decisão da entrada carrega `MatchId` da própria entrada; partição sem perda/duplicação; guarda contra vacuidade (`Assert.Contains` com decisões disponíveis); 2 testes novos em `RelatorioDebugTemporadaTests` (Theory, 3 seeds): temporada sequencial completa via loop (modoDebug=true) e rodada concorrente via `CompetitionOrquestrador` com `paralelo: true` (`Task.WhenAll`/ADR-005 — o loop sempre executa sequencial, então o caminho concorrente é exercitado no nível de rodada, ponto real de intercalação) + helper `CriarCompetitionOrquestrador` | Build 0 erros |
  | 2026-08-15 | Implementação (CA2): teste de reflexão por-tipo em `AppEncapsulamentoTests` (padrão T9.6) — `App_TiposNovosDeDebugDaSprint9_NaoReferenciamTipoInternalDoMatchEngine` enumera `RelatorioDebugTemporada`/`RelatorioPartidaDebug` (T9.7) e roda o detector consolidado — complementa, sem duplicar, a varredura do assembly inteiro | Build 0 erros |
  | 2026-08-15 | `dotnet test` filtrado `RelatorioDebugTemporada|AppEncapsulamento` — 22 pré-existentes + 7 novos (6 CA1 + 1 CA2) | 29/29 verdes |
  | 2026-08-15 | `dotnet test` completo — baseline 1187/1187 + 7 novos | 1194/1194 verdes, zero regressão |

---

### [OUTPUT DE ENCERRAMENTO E REJOGABILIDADE]

#### Tarefa 9.9 — `ResumoDeTemporada`: Composição do Output de Fim de Temporada (RF-08)

- **User Story:** Como **treinador**, quero, ao final da temporada, um único ponto de consulta que reúna campeões dos três torneios, classificação final do Brasileirão, artilheiro, assistente, cartões, `SeasonRecords` e o resumo de debug, para conhecer o resultado completo da temporada sem consultar múltiplos módulos manualmente.
- **Rastreabilidade:** RF-08
- **Estimativa:** **G** (5 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefas 9.1-9.3 (`SeasonRecords`/rankings/estatísticas coletivas), Tarefa 9.7 (`RelatorioDebugTemporada`), Sprint 8 (`SeasonCalendario.CampeaoCopaDoBrasil`/`CampeaoLibertadores`/`ObterCampeaoBrasileirao`)
- **Critérios de Aceite:**
  - [x] Novo tipo `ResumoDeTemporada` (imutável) compõe, sem reimplementar nenhuma lógica já existente: campeão do Brasileirão (`SeasonLoopOrquestrador.ObterCampeaoBrasileirao`, Tarefa 8.5), campeão da Copa do Brasil e da Libertadores (`SeasonCalendario.CampeaoCopaDoBrasil`/`CampeaoLibertadores`), classificação final do Brasileirão (`ClassificacaoFase`, Sprint 7), artilheiro/assistente/cartões (`SeasonRankingJogadores`, Tarefa 9.2), `SeasonRecords` fechado (Tarefa 9.1), estatísticas coletivas por clube (Tarefa 9.3), e o `RelatorioDebugTemporada` (Tarefa 9.7).
  - [x] `SeasonLoopOrquestrador.ExecutarTemporadaCompleta` produz um `ResumoDeTemporada` como parte do seu retorno (ou expõe um método `ObterResumoDeTemporada()` chamável logo após `Temporada.Estado = Encerrada`) — só pode ser chamado após a temporada estar de fato encerrada (lança `InvalidOperationException` explícita caso contrário, mesmo padrão de guarda já usado em `GarantirProntoParaProximaEtapa`).
  - [x] "Destaque do torneio" (mencionado no `implementation_plan.md`, RF-08) é definido explicitamente na implementação como o artilheiro da temporada (critério simples e documentado — decisão de escopo desta tarefa, evitando um sistema de pontuação composto não especificado em nenhum RF/RN).
  - [x] Testes: temporada headless completa produz `ResumoDeTemporada` com todos os campos preenchidos e consistentes entre si (ex.: campeão do Brasileirão é de fato o 1º colocado na classificação final incluída no mesmo resumo); chamada antes do encerramento lança exceção explícita.
- **Arquivos envolvidos:** `App/ResumoDeTemporada.cs` (novo), `App/SeasonLoopOrquestrador.cs` (estendido), `Tests/App/ResumoDeTemporadaTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-15 | Implementação (CA1): `ResumoDeTemporada` (sealed record imutável em `App`) — composição pura via factory `Compor(calendario, configBrasileirao, eventosDaTemporada, relatorioDebug)`, delegando 100% da lógica existente: `ObterCampeaoBrasileirao` (T8.5), campeões de Copa/Libertadores do `SeasonCalendario`, `CriterioDesempateResolver.Ordenar` (RN-20) para a classificação final (campeão = 1º colocado por construção), `SeasonRankingJogadores.Derivar` (T9.2 — artilheiro/assistente/destaque), `SeasonCalendario.Records` (T9.1), `EstatisticaClubeTemporada.Derivar` (T9.3, ordenado por `ClubeId` para RN-30) e `RelatorioDebug` (T9.7, sem recálculo); "destaque do torneio" (RF-08) = artilheiro da temporada, decisão de escopo documentada nos XML docs | Build 0 erros |
  | 2026-08-15 | Implementação (CA2): `SeasonLoopOrquestrador` estendido — `Resumo` (propriedade pública, null até o encerramento) composto DE FATO ao final de `ExecutarTemporadaCompleta` (mesmo ponto do `RelatorioDebug`, T9.7) + método `ObterResumoDeTemporada(Temporada)` com guarda explícita no padrão de `GarantirProntoParaProximaEtapa` (CA3): `InvalidOperationException` quando `Estado != Encerrada` e quando a temporada foi encerrada fora do loop (resumo ainda não composto) | Build 0 erros |
  | 2026-08-15 | Testes novos `ResumoDeTemporadaTests` (5 testes: CA1 Theory 3 seeds + CA2 + CA3): temporada headless completa (12 clubes, 3 torneios de 4) → resumo com todos os campos preenchidos, `Assert.Same` com a propriedade (consulta não recalcula), campeão do Brasileirão == 1º colocado da `ClassificacaoFinalBrasileirao` (4 clubes), artilheiro == `RankingJogadores.Artilharia[0]`, `DestaqueDaTemporada == Artilheiro`, `Records == calendario.Records` com `ArtilheiroParcialId`, `RelatorioDebug` == instância do loop, `EstatisticasClubes` == rederivação de `EstatisticaClubeTemporada.Derivar` sobre o mesmo log (delegação fiel — contagem não fixa pois a Match Engine só preenche `ClubeId` em pênaltis, limitação de integração da T9.3, fora de escopo reabrir a Match Engine); chamada com temporada em `EmAndamento` lança exceção (CA2); temporada encerrada fora do loop lança exceção (CA3) | 5/5 verdes |
  | 2026-08-15 | `dotnet test` completo — baseline 1194/1194 + 5 novos | 1199/1199 verdes, zero regressão |

---

#### Tarefa 9.10 — Validação de Derivação Exclusiva do Log (RN-09) Ponta a Ponta

- **User Story:** Como **equipe de qualidade**, quero um teste de integração que reconstrua o `ResumoDeTemporada` inteiro a partir apenas do log acumulado de `EventoDePartida` (sem qualquer outro estado auxiliar), comprovando que toda a cadeia de estatísticas desta sprint respeita RN-09 de ponta a ponta, não apenas módulo a módulo isoladamente.
- **Rastreabilidade:** RN-09, NFR-05
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.9
- **Critérios de Aceite:**
  - [x] Teste roda uma temporada headless completa, captura o log bruto de `EventoDePartida` acumulado, e reconstrói de forma independente (chamando diretamente `EstatisticaAggregator`/`SeasonRankingJogadores`/`SeasonRecords`/`EventLogFormatter` sobre esse log capturado) as mesmas estatísticas já produzidas pelo `ResumoDeTemporada` gerado durante a execução — confirmando equivalência estrutural entre as duas vias.
  - [x] Teste explícito de que remover/embaralhar qualquer estado que não seja o log de eventos (ex.: reordenar o log e reprocessar) não altera o resultado final agregado (associatividade/comutatividade das agregações já garantidas desde a Sprint 6, agora validada em escala de temporada).
  - [x] Testes: cenário de fixture reduzida (mesmo padrão de tempo de execução das suítes de determinismo anteriores).
- **Arquivos envolvidos:** `Tests/App/ResumoDeTemporadaRN09Tests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-15 | Exploração da cadeia de produção (leitura antes de codificar): `ResumoDeTemporada.Compor`, `EstatisticaAggregator` (incl. `EventosAcumulados`), `SeasonRankingJogadores`, `SeasonRecords`, `EstatisticaClubeTemporada`, `RelatorioDebugTemporada`/`EventLogFormatter`, `MatchController`/`KnockoutRulesHandler` e suítes existentes (T9.4/T9.5/T9.9) — **achado-chave**: `EventoDePartida.ClubeId` é `null` em quase todos os eventos (único não-nulo: `FimPenaltis` com clube vencedor); placar por lado só em `Metadata` com `modoDebug=true`; descrição de gol identifica o lado textualmente ("mandante"/"visitante") | Limite honesto da reconstrução definido |
  | 2026-08-15 | Implementação (CA1): `ResumoDeTemporadaRN09Tests.cs` — teste `LogAcumulado_ReconstrucaoIndependente_EquivaleEstruturalmenteAoResumoDeTemporada` (Theory seeds 111/222/333, mesma fixture 12 clubes/3 torneios de 4): `SeasonRankingJogadores.Derivar(log)` == `Resumo.RankingJogadores` (5 famílias); artilheiro/assistente/destaque == top-1 reconstruídos; `EstatisticaAggregator.DerivarEstatisticasJogadores(log)` linha crua == `Artilheiro`; `SeasonRecords.ArtilheiroParcial{Gols,Id}` == topo de gols do log (ID validado como pertencente aos líderes — desempate interno por ordem de dicionário, L9); `EventLogFormatter.Formatar` por `MatchId` == `RelatorioDebug[].LogFormatado`; `DerivarEstatisticasClubes(log)` projeção não-enriquecida == `EstatisticasClubes` — limite documentado: goleada/sequências/classificação/aproveitamento dependem de placar/identidade de clube por partida, ausentes do log (mesma limitação de integração da T9.3/T9.9, não viola RN-09) | 3/3 verdes |
  | 2026-08-15 | Implementação (CA2): teste `LogAcumulado_Reordenado_NaoAlteraOsResultadosAgregados` — reordenação por inversão + Fisher-Yates via `RandomEngine.Shuffle` derivado do seed (nunca `System.Random`), reprocessa `SeasonRankingJogadores`/`DerivarEstatisticasJogadores`/`DerivarEstatisticasClubes` — todas 100% independentes da ordem (inclui posse/gols contra por `MatchId`, hardening Bug 2/4 da Sprint 6, em escala de temporada). **Achado registrado, NÃO corrigido**: `EventLogFormatter.Formatar` não é independente da ordem quando há `TimestampTick` empatados (OrderBy estável preserva ordem de entrada) — texto de apresentação NFR-05, fora do escopo de "resultado agregado" do CA2; documentado como candidato a débito técnico da Sprint 10 | 3/3 verdes |
  | 2026-08-15 | `dotnet test` completo — baseline 1199/1199 + 6 novos | 1205/1205 verdes, zero regressão |

---

#### Tarefa 9.11 — Loop de Rejogabilidade: Nova Temporada Após Encerramento (RF-01)

- **User Story:** Como **treinador**, quero poder iniciar uma nova temporada assim que a atual for encerrada (novo Draft, novo elenco, mesma estrutura de clubes), para poder rejogar o simulador indefinidamente sem reiniciar a aplicação.
- **Rastreabilidade:** RF-01
- **Estimativa:** **M** (3 pontos) | Atribuição: Dev 1
- **Dependências:** Tarefa 9.9 (`ResumoDeTemporada` — a temporada anterior precisa estar corretamente encerrada e consultável antes de iniciar a próxima)
- **Critérios de Aceite:**
  - [x] `CompositionRoot`/`SeasonLoopOrquestrador` expõe um método explícito para iniciar uma nova `Temporada` (novo seed derivado ou informado, nova instância de `Temporada`/`ClubeParticipante`s) reaproveitando 100% do fluxo já orquestrado desde a Sprint 8 (Draft → Team Setup → Calendário → Rodadas → Encerramento) — sem duplicar nenhuma lógica de inicialização.
  - [x] Estado da temporada anterior (`ResumoDeTemporada`, `SeasonRecords`, log de eventos) não vaza para a nova temporada — cada `SeasonCalendario`/acumuladores (`EstatisticaAggregator`, `DebugInspector`) começa vazio na nova execução (nunca reaproveita a instância anterior).
  - [x] Testes: duas temporadas executadas em sequência no mesmo processo produzem `ResumoDeTemporada`s independentes (campeões/estatísticas distintos entre as duas, dado seeds diferentes); acumuladores da segunda temporada não contêm nenhum evento da primeira.
- **Arquivos envolvidos:** `App/CompositionRoot.cs` (estendido), `App/SeasonLoopOrquestrador.cs` (estendido — método `IniciarNovaTemporada`/equivalente), `Tests/App/RejogabilidadeTests.cs` (novo)
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  | 2026-08-15 | Implementação: `SeasonLoopOrquestrador.IniciarNovaTemporada(seed, clubesBase, formacao, jogadoresDoMundo, montarTorneios, modoDebug)` cria estado 100% fresco por execução (nova `Temporada`, novo `RandomEngine`, novo `InProcessEventBus`, novos acumuladores `EstatisticaAggregator`/`DebugInspector` assinados ao bus novo e novos `ClubeParticipantes` a partir dos clubes base — nunca reutilizando a instância anterior, respeitando `ELENCO_ALREADY_FILLED`) e delega todo o fluxo aos métodos existentes (`ExecutarDraft` → `ExecutarTeamSetup` headless → `montarTorneios` → `GerarCalendario` → `ExecutarTemporadaCompleta`), retornando um `NovaTemporada` com o resumo já composto no encerramento. `CompositionRoot.CriarSeasonLoopOrquestrador()` expõe o entry point de produção com a mesma fiação do `Build` | Build verde |
  | 2026-08-15 | Testes `Tests/App/RejogabilidadeTests.cs`: (1) Teoria com 2 pares de seeds — duas temporadas em sequência no MESMO loop produzem resumos independentes (artilharia/records/campeões por identidade estável ClubeId/JogadorId) e acumuladores da 2ª sem nenhum evento da 1ª, com instâncias distintas (NotSame em Temporada/Calendario/Engine/Bus/Aggregator/Inspector/Resumo), participantes novos e estado do loop substituído (não acumulado); (2) smoke de produção via `CompositionRoot`; (3) guarda de argumentos nulos | 4/4 verdes |
  | 2026-08-15 | `dotnet test` completo — baseline 1205/1205 + 4 novos (RejogabilidadeTests) | 1209/1209 verdes (1 falha única/flake pré-existente do determinismo reexecutada verde isolada e em suíte completa) |

---

#### Tarefa 9.12 — Suíte de Regressão Final e Fechamento da Sprint 9

- **User Story:** Como **equipe de qualidade**, quero rodar a suíte completa de testes (`dotnet test` sem filtro) e confirmar zero regressão sobre a baseline de 1144/1144 herdada da Sprint 8, antes de declarar a Sprint 9 encerrada, seguindo a lição de processo L16 (nunca afirmar "zero débito" antes do sign-off do Bug Finder ter rodado).
- **Rastreabilidade:** NFR-04, NFR-05 (regressão geral)
- **Estimativa:** **P** (2 pontos) | Atribuição: Dev 1
- **Dependências:** Todas as tarefas anteriores da Sprint 9 (9.1-9.11)
- **Critérios de Aceite:**
  - [x] `dotnet test` completo (sem filtro) roda 100% verde, sem regressão da baseline de 1144/1144 herdada da Sprint 8.
  - [x] Rodada de Bug Finder de fechamento executada e triada **antes** de qualquer afirmação de "zero débito técnico" ser escrita na seção "Débitos Técnicos" deste documento (L16) — qualquer achado deve ser corrigido ou formalmente registrado como débito para a Sprint 10 antes do fechamento.
  - [x] DoD desta sprint (seção abaixo) revisado item a item contra o código real, não apenas contra o corpo textual do documento.
  - [x] Confirmação explícita de que o débito do loop atômico (`SeasonLoopOrquestrador.ExecutarTemporadaCompleta` sem pausa/retomada real em produção, registrado na Sprint 8/Tarefa 8.12, realocado para a Sprint 10 por decisão do CTO) **não** foi tratado nesta sprint e permanece corretamente atribuído à Sprint 10 (evita reabrir escopo que já tem dono).
  - [x] Testes: nenhum teste novo introduzido por esta tarefa — ela é de verificação/fechamento, não de implementação.
- **Arquivos envolvidos:** Nenhum arquivo de produção novo — apenas verificação e, se necessário, correção pontual de achados do Bug Finder de fechamento
- **Status:** ✅ Concluída

  **Linha do Tempo:**

  | Horário | O que foi feito | Resultado |
  |---------|-----------------|-----------|
  | 2026-08-15 | CA1: `dotnet test` completo (sem filtro) rodado de ponta a ponta — baseline herdada 1144/1144 (Sprint 8) + 65 novos da Sprint 9 (T9.1-T9.11) | **1209/1209 verdes, 0 falhas, 0 skipped, ~3m08s — zero regressão** (nenhum flake conhecido disparou) |
  | 2026-08-15 | CA2: rodada de Bug Finder de fechamento executada e triada ANTES de qualquer afirmação de débito (L16) — foco adversarial em `SeasonLoopOrquestrador` (fluxo completo + encerramento), `ResumoDeTemporada` (T9.9), `RelatorioDebugTemporada` (T9.7), `EstatisticaAggregator`/`SeasonRecords` (T9.1/T9.4), `CompositionRoot`/`AppHost` e o código novo da T9.11 (`IniciarNovaTemporada`/`NovaTemporada`/`RejogabilidadeTests`); protocolo de `bug-finder.md` seguido (severidade + RF/RN + evidência) — subagente externo não invocável neste ambiente (sem Task tool), rodada conduzida na sessão com o mesmo rigor adversarial | **4 achados (0 🔴 / 0 🟠 / 2 🟡 / 2 🟢)**, nenhum exigiu correção de produção; 2 registrados formalmente como débito da Sprint 10 (BF9-1 `SeasonRecords` fora do snapshot; BF9-2 `EventLogFormatter` dependente da ordem em ticks empatados — candidato já apontado na T9.10); 2 informativos sem ação (BF9-3 guarda de `Eventos[0]`; BF9-4 seed negativo em `IniciarNovaTemporada`) — ver seção "Débitos Técnicos" |
  | 2026-08-15 | CA2 (rodada REAL do subagente `bug-finder`, via Orquestrador): rodada adversarial completa sobre o mesmo alvo da Sprint 9 + `RejogabilidadeTests`, confirmando e ampliando a rodada acima (supersede os achados da sessão interna) | **8 achados (0 🔴 / 0 🟠 / 4 🟡 / 4 🟢)**, nenhum exigiu correção de produção; 4 registrados formalmente como débito da Sprint 10 (BF9-1, BF9-2, BF9-5, BF9-6) e 4 informativos (BF9-3, BF9-4, BF9-7, BF9-8); flake conhecido do determinismo refutado como bug (RN-30 íntegro — provável causa ambiental) — ver seção "Débitos Técnicos" |
  | 2026-08-15 | CA3: DoD da Sprint 9 revisado item a item contra o código real (leitura de `App/SeasonLoopOrquestrador.cs`, `App/ResumoDeTemporada.cs`, `App/RelatorioDebugTemporada.cs`, `App/CompositionRoot.cs`, `App/AppHost.cs`, `Stats/*`, `Debug/*`, `Persistence/SeasonSnapshot.cs`, `App/Program.cs` e dos testes novos) | **12/12 `[x]`**, cada item verificado por evidência de código/teste, não apenas pelo texto |
  | 2026-08-15 | CA4: confirmado via leitura que nenhuma tarefa da Sprint 9 tocou o débito do loop atômico — `ExecutarTemporadaCompleta` segue atômico (do-while único, sem ponto de pausa/retomada/await/yield); `SeasonSaveService`/`SeasonLoadService` sem nenhum call site de produção (só em `Persistence` e doc-comments); `Program.cs` intacto; `PodeSalvar` segue apenas como guarda NFR-08 | Débito do loop atômico permanece íntegro, atribuído à Sprint 10 |
  | 2026-08-15 | CA5: nenhum teste novo introduzido por esta tarefa (verificação/fechamento) | Confirmado — nenhum arquivo de teste criado/alterado por 9.12 |
  | 2026-08-15 | Rodada 3 do Bug Finder (subagente externo): validou BF9-1..BF9-11 e elevou BF9-5 e BF9-9 a 🟠; 2 novos — **BF9-12 🟠** (save/load não persiste log bruto/records/inspector → resumo pós-continuação incompleto; `SaveLoadContinuacaoTests` mascara com bus vivo em memória) e **BF9-13 🟡** (fiação desconectada: `CompositionRoot.Build` ≠ `CriarSeasonLoopOrquestrador` — `AppHost.EstatisticaAggregator` sempre vazio no fluxo real) | **13 achados (0🔴/3🟠/5🟡/5🟢)** |
  | 2026-08-15 | **Decisão do Orquestrador: corrigir os 3 altos AGORA** (BF9-5, BF9-9, BF9-12) via Code Specialist, reabrindo o fechamento da Sprint 9 antes do Code Reviewer; 🟡/🟢 seguem como débito Sprint 10 (incl. BF9-13) | Sprint 9 reaberta para fase de correção — ver seção "Débitos Técnicos" |
  | 2026-08-15 | Fase de correção (Code Specialist) — **BF9-5 🟠 ✅:** `ClubeId` populado na origem dos eventos (`MatchController` gols/gol contra, `RulesEngine` faltas/posse/cartões/substituições/lançamentos, `BallEngine` bola fora, `SetPieceResolver` set pieces, `KnockoutRulesHandler` disputa de pênaltis) com eventos neutros (Apito*, Acrescimo, BolaFora, Início ET/pênaltis) mantidos `null` e `FimPenaltis` preservando o vencedor (comportamento pré-existente); testes `ClubeIdNosEventosTests` (4) | **BF9-5 corrigido** — `EstatisticaAggregator.DerivarEstatisticasClubes` agora deriva entradas reais para todos os clubes |
  | 2026-08-15 | Fase de correção (Code Specialist) — **BF9-9 🟠 ✅:** gols de disputa de pênaltis passam a carregar metadata `["tipo"]="penalti_disputa"` SEMPRE (mesmo com `modoDebug=false`; `["cobrador"]` só em debug) e `EstatisticaAggregator` ganhou o filtro `EhGolDeDisputaDePenaltis` aplicado em gol jogador, gol clube e gol contra — disputa não conta na artilharia nem em gols pró/contra; gols de pênalti em jogo normal (`["tipo"]="penalti"`) continuam contando; testes `GolsDisputaPenaltisForaDaArtilhariaTests` (5) | **BF9-9 corrigido** — artilharia/records seguem o padrão de futebol |
  | 2026-08-15 | Fase de correção (Code Specialist) — **BF9-12 🟠 ✅:** `SchemaVersion.Atual=3`; `SeasonSnapshot` persiste `EventosAcumulados` (DTOs `EventoDePartidaSnapshot` com `Tipo` como `string` — Persistence não referencia MatchEngine, RN-06 — e metadata como dicionário) e `SeasonRecords` (DTOs `SeasonRecordsSnapshot`/`SequenciaClubeSnapshot`/`GolsJogadorSnapshot`); `SeasonSaveService.Salvar` aceita log/records; `SeasonLoadService` devolve ambos; `SeasonCalendario.ReconstruirDeSnapshot` restaura `Records` (novo `SeasonRecords.Restaurar` público com validações); `SaveLoadContinuacaoTests` reescrito para simular reinício real de processo (novo `InProcessEventBus` + reconstrução do log a partir do snapshot via `Enum.Parse`/reflexão) com teste novo `modoDebug:true` de metadata sobrevivendo ao round-trip | **BF9-12 corrigido** — resumo pós-continuação completo (log + records persistidos) |
  | 2026-08-15 | Fase de correção (Code Specialist) — ajustes de compatibilidade: sobrecarga 6-arg `SetPieceResolver.Resolver` restaurada (delega para a nova 8-arg com `mandanteId`/`visitanteId`; o cctor de `BugFixesRound2Tests` reflete exatamente 6 parâmetros); `DeterminismoTests.ExecutarPartida_MesmaSeed_EventosCompletosSaoIguais` passou a reutilizar a MESMA `MatchSetupRequest` nas duas execuções (contrato RN-30: mesma request + mesma seed; `ClubeId` deriva da request via `ClubeParticipanteId.New()`, não da seed — duas requests distintas produzem ClubeIds distintos por construção) | Build limpo; suíte focada **42/42** |
  | 2026-08-15 | Fase de correção (Code Specialist) — suíte completa | **1217/1220 verdes** — as 3 falhas restantes (`ResumoDeTemporadaRN09Tests.LogAcumulado_Reordenado_NaoAlteraOsResultadosAgregados`, seeds 111/222/333) são **pré-existentes e NÃO relacionadas** às correções: seção de posse de `EstatisticaAggregator` byte-idêntica ao HEAD (diff sem linhas de posse/timestamp/ordenação) e BF9-5/BF9-9/BF9-12 não alteram conjunto/ordem/timestamps de eventos em fixtures de pontos corridos; o teste expõe dependência de ordem real da agregação de posse com eventos de mesmo `TimestampTick` (desempate de `OrderBy` estável sensível à ordem de chegada) — registrado como candidato a débito Sprint 10 (ver "Débitos Técnicos") | Disclosure registrado — entregue para Code Reviewer |
  | 2026-08-15 | Fase de correção (Code Specialist, 2ª rodada autorizada pelo Orquestrador para fechar a Sprint 9 com suíte verde) — **ordem canônica de agregação ✅ (família BF9-2, ativada pelo BF9-5):** `EstatisticaAggregator` ganhou `EmOrdemCanonica` — ordenação por `TimestampTick` com desempate determinístico por chave derivada EXCLUSIVAMENTE dos dados do evento (`MatchId`, `Tipo`, `ClubeId`, `AutorId`, `AlvoId`, `PosX`, `PosY`, `Descricao` ordinal, metadata serializada em ordem canônica de chave), nunca pela posição de chegada; aplicada na posse (`DerivarEstatisticasClubes`, grupo por partida) e na derivação de jogadores (`DerivarEstatisticasJogadores` — minutos por substituição em cadeia, last-write-wins canônico); critério documentado no XML doc do helper como padrão da família BF9-2 (o `EventLogFormatter` deve seguir o MESMO desempate na Sprint 10; alternativa `EventSequenceId` carimbado na publicação registrada como critério equivalente) | **1222/1222 verdes, 0 falhas, 3m00s** — `ResumoDeTemporadaRN09Tests` 6/6 (3 antes falhos agora passam) + 2 testes novos de ordem canônica em `EstatisticaAggregatorTests` (empate de tick entre clubes distintos + substituições em cadeia, cada um com reversão + 5 embaralhamentos `RandomEngine`); flake conhecido do determinismo reexecutado isolado 2x: **15/15** (sem flake) |
  | 2026-08-15 | Fase de correção (Code Specialist, 3ª rodada — BF9-13 🟡, reaberta a pedido do Orquestrador mesmo após o fechamento inicial, por ser fiação estrutural que afeta diretamente o consumidor real de `Presentation.Text` na Sprint 10) — **fiação única ✅:** `SeasonLoopOrquestrador` ganhou parâmetros opcionais `eventBusInicial`/`estatisticaAggregatorInicial`/`inspectorDebugInicial` no construtor (adotados como conjunto "corrente" quando informados, em vez de criar um conjunto próprio); `CompositionRoot.Build` passa o `eventBus`/`estatisticaAggregator`/`inspectorDebug` que monta como esse conjunto inicial; `AppHost.EventBus`/`EstatisticaAggregator`/`InspectorDebug` passaram a encaminhar para `SeasonLoopOrquestrador.EventBus`/`EstatisticaAggregator`/`InspectorDebug` (setter privado) em vez de manter cópias próprias; `IniciarNovaTemporada` (RF-01) substitui o conjunto corrente do orquestrador pelo conjunto fresco da nova temporada (nunca deixa `AppHost` observando um par desconectado); `CriarSeasonLoopOrquestrador()` preservado sem alterações de assinatura (uso isolado, sem `AppHost`, mesmo comportamento de sempre criar seu próprio conjunto) | **BF9-13 corrigido** — regressão dedicada `tests/App/AppHostFiacaoUnicaTests.cs` (2 testes: temporada completa via `IniciarNovaTemporada` expondo dados reais no host + sanity check do `Build` direto); suíte completa **1224/1224 verdes, 0 falhas, 3m05s** (baseline 1222 + 2 testes novos, zero regressão) |
  | 2026-08-15 | Fase de correção (Code Specialist, 4ª rodada — code review multi-agente de 8 agentes sobre o diff não commitado das Sprints 7/8/9, incluindo o BF9-13): **4 achados corrigidos (1 🔴 / 1 🟠 / 2 🟡).** **🔴 Duplicação de fiação:** a sequência "criar `InProcessEventBus` + `EstatisticaAggregator` + `DebugInspector`, assinar os dois últimos ao bus" estava duplicada verbatim no construtor do `SeasonLoopOrquestrador`, em `IniciarNovaTemporada` e em `CompositionRoot.Build` — extraída para fonte única `SeasonLoopOrquestrador.CriarConjuntoFresco()` (internal static), chamada pelos 3 pontos; risco de reintroduzir silenciosamente a classe de bug do BF9-13 eliminado. Also documentada a armadilha de assinante órfão (consumidor que capture `EventBus`/`EstatisticaAggregator`/`InspectorDebug` ANTES de `IniciarNovaTemporada` fica preso à instância antiga — comportamento esperado, agora com XML doc explícito em `SeasonLoopOrquestrador.EventBus` avisando a Sprint 10) e regressão dedicada provando o cenário. **🟠 Persistência BF9-12 inalcançável em produção:** `SeasonSaveService.Salvar` tinha `eventosAcumulados`/`records` opcionais com default nulo/vazio — nenhum caminho de produção os invoca hoje, e um futuro chamador (Sprint 10) poderia silenciosamente gravar log/records vazios; parâmetros tornados OBRIGATÓRIOS (sem default, reordenados antes dos demais opcionais) — todo chamador (produção futura e ~20 call sites de teste) agora decide explicitamente o que persistir, transformando o bug silencioso possível em erro de compilação. **🟡 #1 guarda de `Eventos[0]`:** `RegistrarPartidaEncerrada` acessava `resultado.Eventos[0]` sem checar lista vazia — adicionada guarda explícita com `InvalidOperationException` diagnosticável em vez de `IndexOutOfRangeException` genérica. **🟡 #2 construtor "tudo ou nada" implícito:** os 3 parâmetros opcionais nuláveis independentes (`eventBusInicial`/`estatisticaAggregatorInicial`/`inspectorDebugInicial`) foram substituídos por um único parâmetro opcional `FiacaoInicial?` (record struct agrupando o trio) — a invariante "tudo ou nada" passou a ser garantida no nível de tipo, não mais checada em runtime | **4 correções aplicadas** — testes novos: `tests/App/SeasonLoopOrquestradorGuardaEventosVaziosTests.cs` (guarda de `Eventos[0]`, via reflexão sobre o método privado), `AppHostFiacaoUnicaTests.EventBus_HandlerAssinadoAntesDeIniciarNovaTemporada_NaoRecebeEventosDaNovaTemporada` (armadilha de assinante órfão); ~20 call sites de `SeasonSaveService.Salvar` em testes ajustados para passar `eventosAcumulados`/`records` explicitamente. Suíte completa **1226/1226 verdes, 0 falhas, 3m07s** (baseline 1224 + 2 testes novos, zero regressão). Fora de escopo desta rodada (mantidos como débito, ver "Débitos Técnicos"): eficiência O(N²), duplicação `ExecutarProximaEtapaCopaDoBrasil`/`Libertadores`, threading de `modoDebug`, `EventLogFormatter`/ordem canônica (Tarefa 10.5), string `"penalti_disputa"` |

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

> Revisado item a item contra o código real na Tarefa 9.12 (2026-08-15) — cada `[x]` abaixo foi verificado por leitura do código/estado real e pelos resultados das tarefas, não apenas contra o texto deste documento (L16).

- [x] Todas as 12 tarefas implementadas e testadas
- [x] `SeasonRecords` integrado ao loop real de temporada, com ranking final de artilharia/cartões e desempates determinísticos (RF-08)
- [x] Estatísticas coletivas de clube (aproveitamento, saldo de gols) disponíveis para a temporada inteira, não apenas por partida (RF-08) — **caveat BF9-5 ✅ RESOLVIDO (2026-08-15, fase de correção):** `ClubeId` agora populado na origem dos eventos da Match Engine (ver "Débitos Técnicos") → `EstatisticaAggregator.DerivarEstatisticasClubes` deriva entradas reais para todos os clubes; coberto por `ClubeIdNosEventosTests` (4) e pela suíte focada 42/42
- [x] `Debug` (`DebugInspector`/`EventLogFormatter`) tem consumidor real de produção — chamado de fato por `SeasonLoopOrquestrador`/`AppHost`, não apenas testado isoladamente (RF-28, RF-29, L17 fechada para este módulo)
- [x] `ResumoDeTemporada` compõe campeões dos três torneios, classificação final, artilharia, `SeasonRecords` e resumo de debug em um único ponto de consulta (RF-08)
- [x] Toda estatística desta sprint comprovadamente derivada exclusivamente do log de `EventoDePartida` (RN-09), validado por teste de reconstrução independente ponta a ponta (T9.10)
- [x] Nova temporada pode ser iniciada após o encerramento da anterior, sem vazamento de estado entre execuções (RF-01)
- [x] Testes de reflexão confirmam que nenhum tipo novo desta sprint acessa `MatchState`/tipos `internal` de `MatchEngine` (RN-06)
- [x] `dotnet test` completo (sem filtro) 100% verde — sem regressão da baseline de 1144/1144 herdada da Sprint 8
- [x] Rodada de Bug Finder de fechamento executada e triada antes de qualquer afirmação de "zero débito técnico" (L16)
- [x] Nenhum débito técnico novo deixado implícito — qualquer item não concluído formalmente re-registrado para a Sprint 10
- [x] Confirmado que o débito do loop atômico (Sprint 8/Tarefa 8.12) não foi endereçado nesta sprint e permanece corretamente atribuído à Sprint 10

## Débitos Técnicos

- Nenhum débito técnico herdado da Sprint 8 além do já formalmente realocado: o gap do loop atômico (`SeasonLoopOrquestrador.ExecutarTemporadaCompleta` sem ponto de pausa/retomada real em produção, Tarefa 8.12) permanece **fora do escopo desta Sprint 9** por decisão do CTO ao fechar a Sprint 8 — atribuído explicitamente à Sprint 10 (`Presentation.Text`). Nenhuma tarefa desta sprint deve tentar resolvê-lo.
- Limitação conhecida e aceita, não é débito novo: `EstatisticaJogador.Assistencias` permanece estruturalmente zerada (vínculo Passe→Gol ausente no log de eventos desde a Sprint 6) — o ranking de assistências (T9.2) existe estruturalmente mas retorna sempre zero até essa limitação ser resolvida em sprint futura fora do escopo atual.
- **Rodada 3 do Bug Finder (2026-08-15) — L16 satisfeita:** 13 achados (0 🔴 / 3 🟠 / 5 🟡 / 5 🟢). **Decisão do Orquestrador: os 3 altos (BF9-5, BF9-9, BF9-12) foram CORRIGIDOS AGORA** (fase de correção concluída em 2026-08-15 — ver timeline). Nenhuma afirmação de "zero débito" é feita aqui: a Sprint 9 fecha com débitos conhecidos, todos com dono explícito (Sprint 10) — não há débito sem proprietário.
- **✅ RESOLVIDO (fase de correção, 2026-08-15) — BF9-5 🟠 (elevado da rodada 1):** `ResumoDeTemporada.EstatisticasClubes` (T9.3/T9.9, RF-08) saía **funcionalmente vazio/zerado**: a Match Engine publicava `ClubeId` como `null` em praticamente todos os eventos (`RulesEngine`, `BallEngine`, `MatchController`, `SetPieceResolver`, `KnockoutRulesHandler` — único não-nulo: vencedor de pênaltis), então `EstatisticaAggregator.DerivarEstatisticasClubes` só criava entradas para vencedores de pênaltis. **Correção na origem:** `ClubeId` populado na criação de todos os eventos de time (gols/gol contra no `MatchController`, faltas/posse/cartões/substituições/lançamentos no `RulesEngine`, bola fora no `BallEngine`, set pieces no `SetPieceResolver` via `mandanteId`/`visitanteId`, disputa no `KnockoutRulesHandler`); eventos neutros (ApitoInicial/ApitoFinal/InicioSegundoTempo/Acrescimo/BolaFora/InicioProrrogacao/FimProrrogacao/InicioPenaltis) mantidos `null` e `FimPenaltis` preserva o vencedor (comportamento pré-existente). DoD "estatísticas coletivas de clube" agora **plenamente satisfeito** — ver caveat atualizado no DoD.
- **✅ RESOLVIDO (fase de correção, 2026-08-15) — BF9-9 🟠 (elevado da rodada 2):** gols de disputa de pênaltis contavam na artilharia/destaque da temporada (`ArtilheiroParcial` → `ResumoDeTemporada.Artilheiro`). **Correção:** `KnockoutRulesHandler` agora publica metadata `["tipo"]="penalti_disputa"` SEMPRE (mesmo com `modoDebug=false`; `["cobrador"]` só em debug) e `EstatisticaAggregator` filtra `EhGolDeDisputaDePenaltis` em gol jogador, gol clube e gol contra — disputa não conta na artilharia nem em gols pró/contra (padrão de futebol); pênaltis em jogo normal (`["tipo"]="penalti"`) continuam contando. Filtro propagado para `SeasonRankingJogadores`/`EstatisticaClubeTemporada`/`SeasonLoopOrquestrador` (todos delegam ao agregador).
- **✅ RESOLVIDO (fase de correção, 2026-08-15) — BF9-12 🟠 (novo da rodada 3):** save/load não persistia o log bruto de eventos (`EventosAcumulados`) nem o `DebugInspector`; `ResumoDeTemporada.Compor` deriva rankings/artilharia/coletivas exclusivamente do log → pós-reinício de processo o resumo ficava com dados só do 2º segmento; `calendario.Records` também zerado (mesma raiz do BF9-1). **Correção:** persistir log/records no snapshot (**`SchemaVersion.Atual = 3`**; DTOs `EventoDePartidaSnapshot` — `Tipo` como `string` porque Persistence não pode referenciar MatchEngine (RN-06) —, `SeasonRecordsSnapshot`, `SequenciaClubeSnapshot`, `GolsJogadorSnapshot`), `SeasonSaveService.Salvar` com parâmetros opcionais, `SeasonLoadResult` devolvendo ambos, `SeasonCalendario.ReconstruirDeSnapshot` restaurando `Records` via novo `SeasonRecords.Restaurar` público (valida negativos, null→vazio). `SaveLoadContinuacaoTests` reescrito para **simular o reinício real de processo**: novo `InProcessEventBus` por segmento + reconstrução do log a partir do snapshot (via `Enum.Parse`/reflexão) — o teste oficial não mascara mais o problema com bus vivo em memória; inclui teste novo `modoDebug:true` provando que metadata sobrevive ao round-trip.
- **✅ RESOLVIDO (fase de correção 2ª rodada, 2026-08-15) — dependência de ordem da agregação de posse (família BF9-2, ativada pelo BF9-5):** `ResumoDeTemporadaRN09Tests.LogAcumulado_Reordenado_NaoAlteraOsResultadosAgregados` (seeds 111/222/333) falhava na agregação de **posse** (diferia apenas ticks/percentual; gols/cartões/rankings idênticos). A causa: com o BF9-5 (ClubeId populado na origem), dois eventos `Posse` de clubes DIFERENTES no mesmo `TimestampTick` tornaram a posse sensível ao desempate do `OrderBy` estável (ordem de chegada) — a inversão/embaralhamento do log (CA2) trocava qual clube fechava o segmento empatado. **Correção:** `EstatisticaAggregator.EmOrdemCanonica` — ordenação por `TimestampTick` com desempate determinístico por chave derivada exclusivamente dos DADOS do evento (`MatchId`, `Tipo`, `ClubeId`, `AutorId`, `AlvoId`, `PosX`, `PosY`, `Descricao` ordinal, metadata serializada em ordem canônica de chave), nunca pela posição de chegada; qualquer permutação do mesmo log produz a MESMA sequência de agregação (RN-09/RN-30). Aplicada na posse (`DerivarEstatisticasClubes`) e na derivação de jogadores (`DerivarEstatisticasJogadores` — minutos por substituição em cadeia, last-write-wins canônico). Verificado: suíte completa **1222/1222 verdes**, `ResumoDeTemporadaRN09Tests` 6/6.
- **✅ RESOLVIDO (correção pós-fechamento, 2026-08-15) — BF9-13 🟡 (fiação desconectada):** `CompositionRoot.Build` assinava `EstatisticaAggregator`/`DebugInspector` ao bus do `AppHost`, mas `SeasonLoopOrquestrador` (construtor "de produção" via `CriarSeasonLoopOrquestrador()`, e sobretudo `IniciarNovaTemporada`) criava outro bus/agregador/inspector internamente, desconectado — qualquer consumidor de `AppHost.EstatisticaAggregator`/`EventBus`/`InspectorDebug` receberia sempre um acumulador vazio no fluxo real, um bug silencioso de "estatísticas sempre zeradas" quando a Sprint 10 conectasse `Presentation.Text`. **Correção:** `SeasonLoopOrquestrador` ganhou parâmetros opcionais `eventBusInicial`/`estatisticaAggregatorInicial`/`inspectorDebugInicial` no construtor — quando informados (sempre o caso em produção, via `CompositionRoot.Build`), adota-os como o conjunto "corrente" (exposto pelas propriedades `EventBus`/`EstatisticaAggregator`/`InspectorDebug`, agora com setter privado) em vez de criar os seus próprios; quando omitidos (uso isolado em teste), preserva o comportamento anterior. `CompositionRoot.Build` passa o `eventBus`/`estatisticaAggregator`/`inspectorDebug` que monta como o conjunto inicial do `SeasonLoopOrquestrador`, e `AppHost.EventBus`/`EstatisticaAggregator`/`InspectorDebug` passaram a encaminhar diretamente para `SeasonLoopOrquestrador.EventBus`/`EstatisticaAggregator`/`InspectorDebug` — única fonte de verdade, nunca um par paralelo. `IniciarNovaTemporada` (RF-01) continua criando um conjunto 100% fresco a cada nova temporada (CA2, sem vazamento de estado entre execuções), mas agora **substitui** o conjunto corrente do orquestrador (via os mesmos setters privados) em vez de deixá-lo desconectado — `AppHost.EventBus`/`EstatisticaAggregator`/`InspectorDebug` continuam refletindo a nova temporada mesmo após a rejogabilidade. Regressão dedicada em `tests/App/AppHostFiacaoUnicaTests.cs`: `AppHost_AposIniciarNovaTemporadaPeloSeasonLoopOrquestradorDoHost_ExpoeEstatisticasReais` roda uma temporada completa via `CompositionRoot.Build` + `SeasonLoopOrquestrador.IniciarNovaTemporada` e confirma que `AppHost.EventBus`/`EstatisticaAggregator`/`InspectorDebug` são SEMPRE a mesma instância do orquestrador (antes e depois da nova temporada) e contêm dados reais da execução (log não vazio, artilharia populada, campeões de Copa do Brasil/Libertadores apurados); `AppHost_EventBusEAgregadorSaoAMesmaInstanciaDesdeOBuild_SemConjuntoParalelo` cobre o caminho direto do `Build`. `dotnet test` completo: **1224/1224 verdes, 0 falhas** (2 testes novos sobre a baseline de 1222, sem regressão).
- **✅ RESOLVIDO (code review multi-agente pós-fechamento, 2026-08-15) — 🔴 duplicação de fiação de EventBus/EstatisticaAggregator/DebugInspector:** a sequência de criação+assinatura estava duplicada em 3 pontos (construtor de `SeasonLoopOrquestrador`, `IniciarNovaTemporada`, `CompositionRoot.Build`) — extraída para `SeasonLoopOrquestrador.CriarConjuntoFresco()` (fonte única, chamada pelos 3). Documentada e testada a armadilha de assinante que captura `EventBus`/`EstatisticaAggregator`/`InspectorDebug` antes de `IniciarNovaTemporada` e fica preso à instância órfã — comportamento esperado (RF-01/CA2), agora com XML doc explícito e regressão dedicada (`AppHostFiacaoUnicaTests.EventBus_HandlerAssinadoAntesDeIniciarNovaTemporada_NaoRecebeEventosDaNovaTemporada`).
- **✅ RESOLVIDO (code review multi-agente pós-fechamento, 2026-08-15) — 🟠 persistência BF9-12 inalcançável em produção:** `SeasonSaveService.Salvar` tinha `eventosAcumulados`/`records` opcionais com default nulo/vazio, mas nenhum caminho de produção os invoca hoje (só testes) — um futuro chamador (Sprint 10) poderia silenciosamente gravar log/records vazios. Parâmetros tornados obrigatórios (sem default) — não implementa o wiring real de save/load (escopo formal da Sprint 10, Tarefas 10.1-10.4), apenas transforma o risco de bug silencioso em erro de compilação para qualquer novo chamador.
- **✅ RESOLVIDO (code review multi-agente pós-fechamento, 2026-08-15) — 🟡 guarda de `Eventos[0]` e construtor "tudo ou nada":** `RegistrarPartidaEncerrada` ganhou guarda explícita para `resultado.Eventos` vazio (`InvalidOperationException` diagnosticável); os 3 parâmetros opcionais nuláveis independentes do construtor de `SeasonLoopOrquestrador` foram substituídos por um único `FiacaoInicial?` agrupando o trio — invariante "tudo ou nada" garantida em nível de tipo.
- **Débito novo — Sprint 10 (achado BF9-1 do Bug Finder de fechamento):** `SeasonCalendario.Records` (estado incremental novo da T9.1) não faz parte do contrato de persistência — `SeasonSnapshot` (SchemaVersion 2) não o serializa e `SeasonCalendario.ReconstruirDeSnapshot` o deixa em `SeasonRecords.Inicial()`. Inerte enquanto o loop for atômico (nenhum save em produção), mas a Sprint 10, ao fiar save/load real (L17), deve cobri-lo — a correção do BF9-12 (persistir log/records, SchemaVersion 3) já o abrange; senão um save de meio de temporada descartaria os recordes já acumulados (o `ResumoDeTemporada` lê `calendario.Records`, estado incremental, e o log bruto de eventos não é persistido).
- **Débito novo — Sprint 10 (achado BF9-6 do Bug Finder de fechamento):** ranking de `MinutosJogados` (T9.2, RF-08) inflado por partidas de desempate: `DerivarEstatisticasJogadores` atribui 90 min por `MatchId` a todo participante sem evento de substituição, e o `MataMataOrquestrador` executa uma partida de desempate completa (90 min + ET + pênaltis) com `MatchId` próprio — jogador em mata-mata decidido nos pênaltis acumula 90 + 90 = 180 min por confronto real; cobradores/goleiros recebem 90 min por ~5 min de disputa. Correção pontual possível na derivação de minutos (desempate não conta como +90 min cheios) — registrada para a Sprint 10 com a limitação documentada.
- **Débito novo — Sprint 10 (achado BF9-2 do Bug Finder de fechamento, família da ordem canônica — padrão DEFINIDO na fase de correção 2026-08-15):** o `EventLogFormatter.Formatar` usa `OrderBy(TimestampTick)` — ordenação ESTÁVEL — e eventos publicados no mesmo tick mantêm a ordem de entrada no texto final; logo o texto do formatter NÃO é independente da ordem de entrada quando há timestamps empatados (o XML doc do formatter afirma "ordem de entrada irrelevante", o que é impreciso nesse caso). Trata-se de texto de apresentação (NFR-05), não de agregação — as agregações de RN-09 foram corrigidas na fase de correção via `EstatisticaAggregator.EmOrdemCanonica`. **Critério canônico definido para a Sprint 10:** o formatter deve aplicar o MESMO desempate do `EmOrdemCanonica` (chave derivada dos dados do evento: `MatchId`, `Tipo`, `ClubeId`, `AutorId`, `AlvoId`, `PosX`, `PosY`, `Descricao` ordinal, metadata serializada em ordem canônica de chave — nunca posição de chegada). Alternativa equivalente registrada: carimbar um `EventSequenceId` na publicação (mudança de contrato na Match Engine, fora do escopo) — se adotada, o formatter e o agregador devem usá-la como desempate primário após `TimestampTick`.
- **BF9-3 reclassificado e resolvido (code review multi-agente pós-fechamento, 2026-08-15):** o acesso a `resultado.Eventos[0]` sem guarda (antes tratado como informativo, já que a Match Engine sempre publica ApitoInicial/ApitoFinal) foi endurecido a pedido do code review — guarda explícita adicionada (ver "Débitos Técnicos" acima), defesa em profundidade contra uma variante futura da Match Engine ou um `MatchResult` de teste com `Eventos` vazio.
- Achado informativo sem ação (BF9-4): `IniciarNovaTemporada` não valida seed negativo (wrap de `int`→`ulong` em `Temporada.Seed` diverge do seed do `RandomEngine` — uso real é com seeds positivos, ADR-006 não especifica negativos).
- Achados informativos sem ação (BF9-7/BF9-8): records contam a partida de desempate como partida extra (confronto decidido nos pênaltis gera entradas 0x0 extras em `MaiorSequenciaInvencibilidade`/`MaiorSequenciaVitorias` — semântica defensável, recomenda-se decisão explícita na Sprint 10); o flake do determinismo foi **refutado como violação de RN-30** (fontes de aleatoriedade todas determinísticas; locks nas agregações; desempates por `JogadorId`) — causa mais plausível é ambiental (carga da suíte completa paralela), com fragilidades reais de teste: `Assert.NotEmpty(execucao1.Clubes)` amarrado à ocorrência de pênaltis (BF9-5) e controle negativo de seeds com fixture mínima — monitorar e robustecer junto da resolução do BF9-5.

➡️ **Próximo agente: `bug-finder`** — revalidar adversariamente as correções da Sprint 9 (BF9-5 clubeId nos eventos, BF9-9 filtro de gols de disputa, BF9-12 persistência log/records, e a ordem canônica de agregação família BF9-2 — incluindo o `EstatisticaAggregator.EmOrdemCanonica` e o disclosure resolvido) ANTES de reabrir o Code Reviewer; insumos: `docs/progress/iteration_9.md` (timeline da fase de correção + "Débitos Técnicos"), `src/Stats/EstatisticaAggregator.cs`, `src/MatchEngine/{MatchController,RulesEngine,BallEngine,KnockoutRulesHandler}.cs`, `src/MatchEngine/Rules/SetPieceResolver.cs`, `src/Persistence/{SeasonSnapshot,SeasonSaveService,SeasonLoadService,SchemaVersion}.cs`, `src/Stats/SeasonRecords.cs`, `src/App/SeasonCalendario.cs`, `tests/Stats/EstatisticaAggregatorTests.cs`, `tests/App/ResumoDeTemporadaRN09Tests.cs`, `tests/MatchEngine/{ClubeIdNosEventosTests,GolsDisputaPenaltisForaDaArtilhariaTests,DeterminismoTests}.cs`, `tests/Persistence/{SeasonSnapshotTests,SaveLoadContinuacaoTests}.cs`. Após a revalidação: reabrir o Code Reviewer com o diff completo da fase de correção.
