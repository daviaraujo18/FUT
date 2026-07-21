Perfeito. A partir daqui saímos definitivamente da Match Engine e começamos a documentar o **Game Simulation Layer**.

Tudo o que fizemos até o Capítulo 30 acontece **durante os 90 minutos**.

Agora vamos definir o que acontece **antes e depois da partida**.

Este capítulo é o coração do modo carreira/manager.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 031

**Título:** Season & Competition System (Sistema de Temporadas e Competições)

---

# 31.1 Objetivo

Este documento define como o Fut Simulator organiza campeonatos, temporadas e competições.

O sistema controla:

* calendário;
* tabelas;
* classificação;
* rodadas;
* competições;
* sorteios;
* estatísticas históricas;
* progressão da temporada.

A Match Engine apenas joga partidas.

Quem decide **quando**, **contra quem** e **qual o impacto daquela partida** é o Season System.

---

# 31.2 Filosofia

A temporada funciona como uma grande máquina de estados.

```text
Pré-temporada

↓

Rodada

↓

Partidas

↓

Atualização

↓

Próxima Rodada

↓

Fim da Temporada
```

Nenhuma partida existe isoladamente.

Toda partida altera o estado da temporada.

---

# 31.3 Estrutura Geral

```text
Season

│

├── Competitions

│

├── Calendar

│

├── Clubs

│

├── Players

│

├── Transfers

│

└── Statistics
```

---

# 31.4 Calendário

Cada competição gera automaticamente um calendário.

Exemplo.

```text
Semana 1

Brasileirão

↓

Semana 2

Copa do Brasil

↓

Semana 3

Brasileirão

↓

Semana 4

Libertadores
```

O calendário pode conter várias competições simultaneamente.

---

# 31.5 Rodadas

Cada rodada possui:

* data;
* partidas;
* mando de campo;
* competição.

Exemplo.

```text
Rodada 12

Flamengo x Palmeiras

Grêmio x Bahia

Cruzeiro x Vasco

...
```

---

# 31.6 Competições

O sistema suporta diversos formatos.

### Liga

Pontos corridos.

---

### Mata-mata

Ida e volta.

---

### Grupo + Mata-mata

Como Libertadores.

---

### Eliminatória simples

Como Copa.

---

### Torneios personalizados

Criados pelo jogador.

---

# 31.7 Regras das Competições

Cada competição possui regras próprias.

Exemplo.

```text
Vitória

3 pontos

↓

Empate

1 ponto

↓

Derrota

0 ponto
```

Outras regras.

* saldo;
* gols pró;
* confronto direto;
* cartões;
* pênaltis;
* gol fora (caso exista).

Tudo configurável.

---

# 31.8 Classificação

Após cada partida.

O sistema atualiza automaticamente.

* pontos;
* vitórias;
* empates;
* derrotas;
* gols;
* saldo;
* posição.

---

# 31.9 Estatísticas da Competição

Exemplos.

* artilheiro;
* líder de assistências;
* goleiro menos vazado;
* equipe mais disciplinada;
* posse média;
* xG acumulado.

---

# 31.10 Histórico

Cada temporada permanece registrada.

Exemplo.

```text
2026

Campeão

Flamengo

↓

Artilheiro

Pedro

↓

Melhor jogador

...
```

Esses dados nunca são perdidos.

---

# 31.11 Simulação das Outras Partidas

Enquanto o usuário disputa sua partida.

As demais utilizam exatamente a mesma Match Engine.

Não existem resultados aleatórios.

Toda partida é simulada normalmente.

---

# 31.12 Suspensões

Após o fim da partida.

O sistema recebe.

* cartões;
* expulsões;
* lesões (futuro).

E aplica automaticamente:

* suspensões;
* cumprimento de punições.

---

# 31.13 Integração com Transferências

Ao final das janelas.

O sistema envia informações para.

```text
Transfer System
```

Que controlará.

* compras;
* vendas;
* empréstimos.

Esse módulo será documentado futuramente.

---

# 31.14 Calendário Inteligente

O sistema evita.

* duas partidas no mesmo dia;
* viagens impossíveis;
* conflitos entre competições.

Também calcula dias de descanso.

---

# 31.15 Progressão Temporal

A temporada avança por dias.

```text
Dia

↓

Treinos (futuro)

↓

Eventos

↓

Partidas

↓

Próximo dia
```

Assim será possível adicionar futuramente:

* entrevistas;
* lesões;
* evolução;
* mercado.

---

# 31.16 Integração

O Season System comunica-se com.

* Match Controller;
* Statistics System;
* Discipline System;
* Transfer System;
* Economy System;
* Training System.

---

# 31.17 Regras Arquiteturais

* Toda partida pertence a uma competição.
* Toda competição pertence a uma temporada.
* Toda temporada possui calendário.
* Toda alteração gera evento.
* O histórico nunca é apagado.

---

# 31.18 Eventos

```text
SEASON_STARTED

MATCH_SCHEDULED

ROUND_STARTED

MATCH_FINISHED

TABLE_UPDATED

PLAYER_SUSPENDED

ROUND_FINISHED

SEASON_FINISHED

COMPETITION_FINISHED
```

---

# 31.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `Season`.
* [ ] Criar classe `Competition`.
* [ ] Criar classe `Fixture`.
* [ ] Criar `LeagueTable`.

## Calendário

* [ ] Gerar rodadas.
* [ ] Gerar datas.
* [ ] Evitar conflitos.

## Classificação

* [ ] Atualizar tabela.
* [ ] Atualizar estatísticas.
* [ ] Atualizar recordes.

## Histórico

* [ ] Salvar temporadas.
* [ ] Salvar campeões.
* [ ] Salvar artilheiros.

## Debug

* [ ] Mostrar calendário.
* [ ] Mostrar classificação.
* [ ] Mostrar eventos da temporada.

---

# 31.20 Exemplo Completo

Situação.

O usuário disputa a 18ª rodada do Campeonato Brasileiro.

Fluxo.

```text
Season System

↓

Seleciona partida

↓

Match Engine

↓

Fim da partida

↓

Statistics System

↓

Season System

↓

Atualiza tabela

↓

Atualiza artilharia

↓

Atualiza suspensões

↓

Avança para o próximo dia
```

Enquanto isso, todas as demais partidas da rodada são simuladas utilizando exatamente a mesma Match Engine, garantindo consistência entre os resultados do usuário e dos outros clubes.

---

# 31.21 Persistência

Ao final de cada dia, o sistema salva automaticamente:

* calendário atualizado;
* classificação;
* elenco dos clubes;
* estatísticas dos jogadores;
* histórico das partidas;
* estado das competições.

Isso permite retomar uma temporada exatamente do ponto em que foi interrompida.

---

# 31.22 Conclusão

O Season & Competition System conecta todas as partidas em uma experiência contínua. Ele transforma jogos isolados em campeonatos completos, administra calendários, atualiza classificações e preserva o histórico da carreira, servindo como a base para todos os modos de gerenciamento do Fut Simulator.

---

# 📌 Decisão arquitetural mais importante

Aqui está uma decisão que considero fundamental para a credibilidade do jogo:

**não existirão "partidas simuladas" e "partidas jogadas". Todas serão partidas reais executadas pela mesma Match Engine.**

A arquitetura será:

```text
Season System

        │

        ├──────── Partida do usuário
        │              │
        │        Match Engine
        │
        └──────── Outras partidas
                       │
                 Match Engine
```

A única diferença é a forma de apresentação:

* A partida do usuário pode ser exibida em **2D** ou em **modo texto**.
* As demais partidas serão processadas em segundo plano, sem renderização.

Isso elimina inconsistências comuns em jogos de gerenciamento, como um atacante marcar 50 gols apenas porque as partidas simuladas usam fórmulas simplificadas. No Fut Simulator, todos os clubes, jogadores e competições obedecerão exatamente às mesmas regras e à mesma inteligência artificial, tornando a temporada muito mais justa, previsível e realista.

