# _context.md — Analysis

> Gerado em: 2026-07-23 | Atualizado em: 2026-08-02 | Fontes: full_domain_model.md | Palavras: ~610
> Atualizar quando: nova entidade de domínio, mudança em cadeia de composição, novo bloco do domínio

## O que esta pasta contém

Modelo de domínio conceitual completo do Fut Simulator. Independente de stack. Define 5 blocos (Mundo, Temporada, Competição, Simulação, Resultado), cadeia de composição rigorosa, ciclo de vida completo, e invariantes verificáveis. **Fonte de verdade** para nomes de entidades, relações e estados.

## Pontos-chave para agentes

### 5 Blocos do Domínio

**Bloco 1 — Mundo (estático, dados externos)**: 
- `Clube` (nome, país, sigla, cores, estádio, lista de competições).
- `Jogador` (nome, idade, nacionalidade, posição, atributos técnicos/físicos/mentais).
- `Estádio` (nome, city, capacidade, dimensões lógicas).
- `CompetitionConfig` (declarativa: nome, formato, rodadas, participantes, desempatadores, KnockoutRules).

**Bloco 2 — Temporada** (vivem enquanto a temporada dura):
- `Temporada` (container: ano, seed, estado: draft_pendente/em_andamento/encerrada, data lógica).
- `Draft` (estado, pool disponível, histórico de escolhas para replay).
- `ClubeParticipante` (instância de Clube na Temporada: referência ao Clube permanente, Elenco, Formação, TeamIdentity, Escalação, lista de competições).
- `Elenco` (20 jogadores exatos produzidos pelo Draft; imutável durante temporada).
- `Formação` (estrutura posicional ex. 4-3-3; permanente na temporada).
- `Escalação` (11 titulares + 9 reservas; alterável entre partidas; sempre dentro do Elenco).
- `TeamIdentity` (entrada da Utility AI: Visão Tática, Funções Individuais, Pressão, Linha Defensiva, Amplitude, Ritmo, Construção, Transição).

**Bloco 3 — Competição** (estrutura de disputa dentro da Temporada):
- `Competição` (instância viva de CompetitionConfig; estado, participantes, fases).
- `Fase` (nome: grupos/oitavas/quartas/semi/final/pontos corridos; lista de Rodadas ou Confrontos).
- `Rodada` (conjunto de partidas simultâneas; número, data lógica).
- `Confronto` (mata-mata: agrupa ida+volta; aplica KnockoutRules para desempate).

**Bloco 4 — Simulação** (Match Engine, algumas transientes):
- `Partida` (mandante, visitante, competição, rodada/fase, data lógica, estado: agendada/em_andamento/encerrada, placar, log de EventoDePartida).
- `MatchState` (estado completo em execução — **transiente, não persistido**): BallState, PlayerStates, Score, Clock, Possession, Events buffer.
- `EventoDePartida` (unidade atômica: tipo passe/condução/drible/chute/gol/falta/cartão/escanteio/lateral/tiro de meta/impedimento/substituição/penalti/apito, timestamp, jogadores, coordenadas — **fonte única de estatísticas**).

**Bloco 5 — Resultado** (derivadas do log de eventos):
- `Classificação`, `EstatísticaJogador`, `EstatísticaClube`, `SeasonRecords`.

### Cadeia de Composição (Regra Estrutural)

```
Clube → ClubeParticipante → Elenco → Escalação → TeamIdentity → Match Engine → Log
```

**Invariantes**: Elenco = 20 jogadores; Jogador em ≤1 Elenco; Escalação respeita Formação; Partida tem 22 jogadores; Classificação e Estatísticas reconstruíveis do log.

### Ciclo de Vida da Temporada

1. Criar Temporada (seed, draft_pendente) → 2. Escolher Clube + Formação → 3. Draft global → 4. Escalação + TeamIdentity → 5. Calendário → 6. Loop de rodadas → 7. Fim → 8. Nova temporada.

### Entidades Transientes (Não Persistidas)

- `MatchState`, `BallState`, `PlayerStates` — só em memória. Save/load entre partidas.
- Log de `EventoDePartida` **é** persistido.

## Estado atual

- 5 blocos de domínio definidos e estruturados.
- Cadeia de composição clara: Clube → ClubeParticipante → Elenco → Escalação → TeamIdentity → Match Engine.
- Ciclo de vida completo da temporada mapeado.
- Invariantes verificáveis estabelecidas.
- Transientes vs. persistidos claramente definidos.
- Nomes de entidades e relações finalizados, sem alterações estruturais desde a criação (apenas enriquecimento de detalhe de implementação confirmado por sprint).
- ✅ Sprint 2 implementou e validou as entidades do Bloco 2 (Temporada/Draft): Season, ClubeParticipante, Elenco, Formação, DraftPool, DraftSorter, DraftLog — todas fiéis ao modelo de domínio.
- ✅ Sprint 7 implementou e validou as entidades do Bloco 3 (Competição): `Fase`/`Rodada`/`Confronto` (seção 4.2-4.4, `CompetitionSystem/`) e introduziu `ConfrontoMataMata` (nova seção 4.5) como agregador de ida/volta sobre `KnockoutRules` — todas fiéis ao modelo de domínio, sem exigir nenhuma alteração estrutural nele. Padrão confirmado: fases de mata-mata subsequentes à primeira nascem estruturalmente (nome/índice/referência a `CompetitionConfig`) mas só recebem `Rodada`s quando os classificados reais da fase anterior existem (Tarefas 7.3/7.4/7.14) — avaliado pelo CTO e mantido como detalhe de modelagem local, não promovido a ADR.
- ✅ Sprint 8 (Full Season Loop + Persistence) **não** alterou o modelo de domínio conceitual — `App`/`SeasonLoopOrquestrador`/`SeasonCalendario` são orquestração pura sobre as entidades já existentes (Blocos 2-4), e os tipos de `Persistence` (`SeasonSnapshot` e afins, `schemaVersion` 2 desde a correção da Tarefa 8.15, depois 3 na Sprint 9) são DTOs de serialização, deliberadamente **não** promovidos a novas entidades de domínio (ver nota na seção 10 de `full_domain_model.md`) — são projeções da fronteira ADR-003, não conceitos de negócio novos.
- ✅ Sprint 9 (Estatísticas Finais + Encerramento de Temporada, 2026-08-15) **também não** alterou o modelo de domínio conceitual — `SeasonRecords`/estatísticas de temporada (Bloco 5 — Resultado) já estavam documentadas desde a Sprint 6/7; a Sprint 9 fechou integração/implementação (`SeasonRankingJogadores`, `EstatisticaClubeTemporada`, `ResumoDeTemporada`, `RelatorioDebugTemporada`) sobre entidades conceituais já existentes, sem introduzir conceito de negócio novo. `full_domain_model.md` avaliado pelo CTO e mantido sem alteração.
- ✅ Sprint 10 (Presentation.Text, 2026-08-19/20) também **não** alterou o modelo de domínio conceitual — `Presentation.Text` é camada de apresentação read-only sobre entidades já existentes (Blocos 2-5), e `IMatchCommand`/`SubstituicaoCommand`/`AjusteTaticoCommand` (contrato estrutural, sem wiring real) são intenções de comando validadas contra `Escalacao`/`TeamIdentity` já modelados, não entidades novas. A extração `App`/`AppCore` (correção do bug crítico de alcançabilidade, ADR-010) é reorganização de projeto/composition root — não introduz nem move nenhum conceito de domínio. `full_domain_model.md` avaliado pelo CTO e mantido sem alteração.

## Referências para aprofundamento

- Para **modelo de domínio completo** → `docs/analysis/full_domain_model.md`
- Para **especificação de requisitos (RF/RN/NFR)** → `docs/inception/specification.md`
- Para **roadmap MVP** → `docs/inception/vision.md` seção 7
