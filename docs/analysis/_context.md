# _context.md — Analysis

> Gerado em: 2026-07-21 | Fontes: full_domain_model.md | Palavras: ~650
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
- `MatchState` (estado completo em execução — **transiente, não persistido**): BallState (posição, velocidade, altura, posse), PlayerStates (22 jogadores: posição, velocidade, orientação, fadiga, ação, disponibilidade), Score, Clock (tempo lógico, período, acréscimos), Possession, Events buffer.
- `EventoDePartida` (unidade atômica: tipo passe/condução/drible/chute/gol/falta/cartão/escanteio/lateral/tiro de meta/impedimento/substituição/penalti/apito, timestamp, jogadores, coordenadas, dados específicos — **fonte única de estatísticas**).

**Bloco 5 — Resultado** (derivadas do log de eventos, apresentadas ao user):
- `Classificação` (posição, pontos, jogos, vitórias, empates, derrotas, gols pró/contra, saldo — por fase).
- `EstatísticaJogador` (jogos, minutos, gols, assistências, passes, chutes, defesas, desarmes, cartões — por temporada/competição; derivada exclusivamente de log).
- `EstatísticaClube` (aproveitamento, gols, sequências, disciplina).
- `SeasonRecords` (marcos: maior goleada, sequência vitórias, melhor ataque, melhor defesa, artilheiro, garçom, mais cartões).

### Cadeia de Composição (Regra Estrutural)

```
Clube (permanente, mundo)
   ├─► ClubeParticipante (na Temporada)
         ├─► Elenco (20 jogadores fixos, Draft)
         ├─► Formação (permanente na temporada)
         ├─► Escalação (11+9, alterável entre partidas)
         └─► TeamIdentity (entrada Utility AI)
                  │
                  ▼
              Match Engine → MatchState → Log de Eventos

Jogador (mundo) —[Draft]—► exatamente um Elenco por Temporada
```

**Invariantes**:
- Todo Elenco tem exatamente 20 Jogadores.
- Todo Jogador pertence a no máximo 1 Elenco por Temporada.
- Toda Escalação tem 11 titulares respeitando Formação.
- Toda Partida tem 22 Jogadores em campo no apito inicial.
- Toda Classificação reconstruível das Partidas encerradas.
- Toda EstatísticaJogador reconstruível do log de EventoDePartida.

### Ciclo de Vida da Temporada

1. **Criar Temporada** — seed RandomEngine, estado = draft_pendente.
2. **User escolhe Clube + Formação** — formação trava.
3. **Draft global simultâneo** — para cada clube, para cada slot posicional: sorteia 5 → escolhe 1 (user ou IA aleatória). Produz 20 Elencos exatos.
4. **User define Escalação + TeamIdentity iniciais** — IA define para demais clubes.
5. **Sistema gera calendário** — Brasileirão 38 rodadas + Copa do Brasil + Libertadores (grupos + mata-mata). Estado = em_andamento.
6. **Loop de rodadas** — antes: user ajusta Escalação/TeamIdentity. Simula todas partidas (mesma engine). Log → Estatísticas, Classificação. Save entre partidas permitido.
7. **Fim de temporada** — campeões definidos, SeasonRecords calculados. Estado = encerrada.
8. **Nova temporada** — volta ao passo 1 com nova seed.

### Entidades Transientes (Não Persistidas)

- `MatchState`, `BallState`, `PlayerStates` — existem só em memória durante execução. Save/load respeita fronteira entre partidas.
- Log de `EventoDePartida` **é** persistido — registro histórico da narrativa.

## Estado atual

- 5 blocos de domínio definidos e estruturados.
- Cadeia de composição clara: Clube → ClubeParticipante → Elenco → Escalação → TeamIdentity → Match Engine.
- Ciclo de vida completo da temporada mapeado.
- Invariantes verificáveis estabelecidas.
- Transientes vs. persistidos claramente definidos.
- Nomes de entidades e relações finalizados.

## Referências para aprofundamento

- Para **modelo de domínio completo** → `docs/analysis/full_domain_model.md`
- Para **especificação de requisitos (RF/RN/NFR)** → `docs/inception/specification.md`
- Para **roadmap MVP** → `docs/inception/vision.md` seção 7
