# Full Domain Model — Fut Simulator

Modelo conceitual completo do domínio. Independente de stack. Fonte de verdade para nomes de entidades, relações e ciclo de vida.

---

## 1. Blocos do domínio

O domínio é organizado em cinco blocos:

1. **Mundo (dados estáticos)** — carregados de arquivos externos, existem antes da temporada.
2. **Temporada** — criadas ao iniciar uma nova temporada, vivem enquanto a temporada dura.
3. **Competição** — estrutura de disputa dentro da temporada.
4. **Simulação** — entidades da Match Engine, algumas transientes.
5. **Resultado** — derivadas do log de eventos, apresentadas ao usuário.

---

## 2. Bloco Mundo (estático, dados externos)

### 2.1 `Clube`
Entidade permanente. Existe independente da temporada.
- Nome, país, sigla, cores, escudo, estádio de origem.
- Lista de competições em que participa (Série A, Libertadores, ambas).

### 2.2 `Jogador`
Entidade permanente. Existe independente da temporada.
- Nome, idade, nacionalidade.
- Posição principal (e secundárias, se houver).
- Atributos técnicos, físicos e mentais.
- Clube de origem (referência, apenas para exibição — não determina Draft).

### 2.3 `Estádio`
- Nome, cidade, capacidade.
- Dimensões lógicas do campo (referência ao Capítulo 002 dos GDS brutos).

### 2.4 `CompetitionConfig`
Configuração declarativa de cada competição.
- Nome (Brasileirão, Copa do Brasil, Libertadores).
- Formato (pontos corridos, mata-mata puro, grupos + mata-mata).
- Número de rodadas, número de participantes.
- Critérios de desempate na classificação.
- `KnockoutRules`: se há prorrogação, quantidade, se vai a pênaltis, se conta gol fora (proibido pelo RN-22 — sempre `false` no MVP).
- Número de classificados por fase.

---

## 3. Bloco Temporada

### 3.1 `Temporada`
Container de tudo que acontece em um ciclo anual.
- Ano, seed do RandomEngine, estado (`draft_pendente` / `em_andamento` / `encerrada`).
- Data lógica atual.

### 3.2 `Draft`
- Vinculado 1—1 à `Temporada`.
- Estado (`pendente` / `em_andamento` / `concluído`).
- Pool de jogadores disponíveis.
- Histórico de escolhas (para debug/replay).

### 3.3 `ClubeParticipante`
Instância de um `Clube` naquela `Temporada`.
- Referência ao `Clube` permanente.
- `Elenco` daquela temporada.
- `Formação` (permanente na temporada — RN-18).
- `TeamIdentity` atual.
- `Escalação` atual.
- Lista de competições em que participa (derivada do `Clube` e do `CompetitionConfig`).

### 3.4 `Elenco`
- 20 jogadores exatos (RN-17), produzidos pelo Draft.
- Imutável durante a temporada (RN-11).
- Zero duplicação entre elencos (RN-19).

### 3.5 `Formação`
- Estrutura posicional (ex.: 4-3-3, 4-4-2, 3-5-2).
- Define os 11 slots posicionais e quais posições podem ser reservas.
- Permanente na temporada (RN-18).

### 3.6 `Escalação`
- 11 titulares selecionados do `Elenco` de acordo com a `Formação`.
- 9 reservas.
- Capitão.
- Cobradores (pênaltis, faltas, escanteios).
- Alterável entre partidas, sempre dentro do `Elenco`.

### 3.7 `TeamIdentity`
Como a equipe joga. Entrada da Utility AI antes de cada partida.
- Visão Tática.
- Funções Táticas Individuais (por posição/jogador).
- Pressão.
- Linha Defensiva.
- Amplitude.
- Ritmo.
- Construção.
- Transição.

---

## 4. Bloco Competição

### 4.1 `Competição`
Instância viva de um `CompetitionConfig` na `Temporada`.
- Referência ao `CompetitionConfig`.
- Estado, participantes, fases.

### 4.2 `Fase`
- Nome (grupos, oitavas, quartas, semi, final, ou simplesmente "pontos corridos").
- Ordem, regras específicas (herdadas ou sobrescritas do `CompetitionConfig`).
- Lista de `Rodada` ou `Confronto`.

### 4.3 `Rodada`
- Conjunto de partidas simultâneas dentro de uma fase de pontos corridos ou fase de grupos.
- Número da rodada, data lógica.

### 4.4 `Confronto`
Usado em mata-mata.
- Agrega partida de ida + volta (ou jogo único, dependendo da fase).
- Aplica `KnockoutRules` do `CompetitionConfig` para desempate.
- Produz um classificado.

---

## 5. Bloco Simulação

### 5.1 `Partida`
- Mandante, visitante, competição, rodada/fase, data lógica.
- Estado (`agendada` / `em_andamento` / `encerrada`).
- Placar final.
- Log de eventos (lista de `EventoDePartida`).
- Referência ao `MatchState` durante a execução (transiente).

### 5.2 `MatchState`
Estado completo da partida em execução. **Única fonte de verdade** durante a partida (RN-06). Não é persistido em save (RN-24 / NFR-08).
- `BallState` — posição, velocidade, altura, posse.
- `PlayerStates` — para cada um dos 22 jogadores: posição, velocidade, orientação, fadiga, ação atual, disponibilidade (em campo / expulso / substituído).
- `Score` — placar corrente.
- `Clock` — tempo lógico corrente, período (1º/2º/prorrogação), acréscimos.
- `Possession` — clube com posse, jogador com bola (se houver).
- `Events` — buffer de eventos gerados no tick corrente.

### 5.3 `EventoDePartida`
Unidade atômica registrada pela Match Engine.
- Tipo (passe, condução, drible, chute, gol, falta, cartão, escanteio, lateral, tiro de meta, impedimento, substituição, penalti, início de tempo, fim de tempo, apito final).
- Timestamp lógico.
- Jogador(es) envolvidos.
- Coordenadas.
- Dados específicos do tipo.
- Fonte única de todas as estatísticas (RN-09).

---

## 6. Bloco Resultado

### 6.1 `Classificação`
Derivada das partidas encerradas de uma `Competição`.
- Posição, pontos, jogos, vitórias, empates, derrotas, gols pró/contra, saldo.
- Aplicada por fase (grupo, pontos corridos).

### 6.2 `EstatísticaJogador`
Agregado por temporada e por competição.
- Jogos, minutos, gols, assistências, passes certos/errados, chutes, defesas, desarmes, cartões.
- Derivada exclusivamente do log de `EventoDePartida` (RN-09).

### 6.3 `EstatísticaClube`
Agregado por temporada e por competição.
- Aproveitamento, gols pró/contra, sequências, disciplina.

### 6.4 `SeasonRecords`
Marcos derivados ao fim da temporada.
- Maior goleada, maior sequência de vitórias/invencibilidade, melhor ataque, melhor defesa, artilheiro, garçom, líder de assistências, mais cartões, etc.

---

## 7. Cadeia de composição (regra estrutural)

```
Clube (permanente, mundo)
   │
   └─► ClubeParticipante (na Temporada)
          │
          ├─► Elenco (20 jogadores fixos, produzido pelo Draft)
          │
          ├─► Formação (permanente na temporada)
          │
          ├─► Escalação (11 + 9, alterável entre partidas, dentro do Elenco)
          │
          └─► TeamIdentity (como joga; entrada da Utility AI)
                    │
                    ▼
                Match Engine → MatchState → Log de Eventos
```

`Jogador` (mundo) é alocado pelo `Draft` em exatamente um `Elenco` por `Temporada`.

---

## 8. Ciclo de vida da temporada

```
[1] Criar Temporada
      │  seed do RandomEngine gerada; estado = draft_pendente
      ▼
[2] Usuário escolhe clube + formação
      │  formação trava (RN-18)
      ▼
[3] Draft global e simultâneo
      │  para cada clube, para cada slot posicional:
      │     sorteia 5 → escolhe 1 (usuário para o clube dele; IA aleatória para os demais)
      │  produz 20 Elencos exatos
      ▼
[4] Usuário define Escalação + TeamIdentity iniciais
      │  IA define para os demais clubes
      ▼
[5] Sistema gera calendário
      │  Brasileirão 38 rodadas + Copa do Brasil + Libertadores (grupos + mata-mata)
      │  estado = em_andamento
      ▼
[6] Loop de rodadas
      ├─ Antes da rodada: usuário pode ajustar Escalação/TeamIdentity
      ├─ Simulação de todas as partidas (mesma Match Engine)
      ├─ Log de eventos → EstatísticaJogador, EstatísticaClube, Classificação
      ├─ Save entre partidas permitido
      └─ Repete até fim do calendário
      ▼
[7] Fim de temporada
      │  campeões definidos, SeasonRecords calculados
      │  estado = encerrada
      ▼
[8] Nova temporada → volta ao [1] com nova seed e novo Draft
```

---

## 9. Invariantes de domínio (checáveis)

- Todo `Elenco` tem exatamente 20 `Jogador`.
- Todo `Jogador` pertence a no máximo 1 `Elenco` por `Temporada`.
- Toda `Escalação` tem 11 titulares que respeitam a `Formação` do `ClubeParticipante`.
- Toda `Partida` tem 22 `Jogador` em campo no apito inicial, provenientes das `Escalação` dos dois clubes.
- Todo `EventoDePartida` referencia jogadores que estão em campo ou saindo/entrando naquele momento lógico.
- Toda `Classificação` é reconstruível a partir das `Partida` encerradas da `Competição`.
- Toda `EstatísticaJogador` é reconstruível a partir dos `EventoDePartida` das `Partida` em que o jogador participou.

---

## 10. Notas sobre entidades transientes

- `MatchState`, `BallState`, `PlayerStates` **não** são persistidos. Existem apenas em memória durante a execução da partida. Save/load respeita fronteira entre partidas (NFR-08).
- Log de `EventoDePartida` **é** persistido junto com a `Partida` — é o registro histórico da narrativa.
