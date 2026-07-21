Perfeito. Agora entramos em um sistema que vai definir **como a partida começa de fato**.

Até aqui já temos:

* Banco de dados dos jogadores
* Formações
* Visões táticas
* Funções táticas
* Team Setup

Agora falta transformar isso em uma partida válida.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 034

**Título:** Match Setup System (Sistema de Preparação da Partida)

---

# 34.1 Objetivo

Este documento define todo o processo realizado entre o momento em que o jogador confirma a escalação e o apito inicial.

O Match Setup System prepara todos os sistemas necessários para a Match Engine.

Ele controla:

* carregamento das equipes;
* validação da partida;
* sorteio do lado do campo;
* sorteio da saída de bola;
* estado inicial dos jogadores;
* estado inicial da bola;
* inicialização dos sistemas.

---

# 34.2 Filosofia

A Match Engine nunca "cria" uma partida.

Ela apenas recebe uma partida completamente preparada.

Toda configuração acontece antes do primeiro tick.

---

# 34.3 Fluxo Geral

```text
Selecionar Partida

↓

Carregar Equipe A

↓

Carregar Equipe B

↓

Validar Escalações

↓

Sortear Saída de Bola

↓

Sortear Lados do Campo

↓

Inicializar Jogadores

↓

Inicializar Bola

↓

Inicializar Árbitro

↓

Inicializar Match Engine

↓

Kick-off
```

---

# 34.4 Carregamento das Equipes

Cada equipe fornece:

* titulares;
* reservas;
* formação;
* visão tática;
* funções táticas;
* capitão;
* cobradores.

Essas informações são convertidas em estruturas próprias da Match Engine.

---

# 34.5 Validação

Antes da partida começar, o sistema verifica:

* exatamente 11 titulares;
* exatamente 1 goleiro;
* jogadores válidos;
* posições válidas;
* banco válido;
* formação válida.

Caso alguma validação falhe, a partida é cancelada.

---

# 34.6 Sorteio Inicial

Antes do início são realizados dois sorteios.

### Saída de bola

Equipe A

ou

Equipe B

---

### Lado do campo

Campo invertido ou normal.

Esses sorteios são independentes.

---

# 34.7 Posicionamento Inicial

Após o sorteio.

Todos os jogadores ocupam sua posição inicial de acordo com:

* formação;
* lado do campo;
* posse inicial.

A bola é posicionada exatamente no círculo central.

---

# 34.8 Estado Inicial dos Jogadores

Todos os atletas iniciam com:

```text
Velocidade = 0

Posição = Formação

Posse = Não

Fadiga = 0%

Cartões = 0

Lesionado = Não

Expulso = Não
```

---

# 34.9 Estado Inicial da Bola

A bola inicia com:

```text
Posição = Centro

Velocidade = 0

Rotação = 0

Posse = Equipe da saída
```

---

# 34.10 Inicialização dos Sistemas

Antes do primeiro tick são inicializados.

* Match Controller
* Ball Engine
* Utility AI
* Movement Engine
* Probability Engine
* Referee System
* Statistics System
* Event Bus

Todos entram em estado de espera.

---

# 34.11 Sincronização

Somente quando todos os sistemas estiverem prontos.

O Match Controller libera.

```text
MATCH_STARTED
```

A partir desse momento inicia-se a simulação.

---

# 34.12 Cronômetro

O relógio da partida inicia.

```text
Minuto = 0

Segundo = 0

Tick = 0
```

O tempo passa somente após o primeiro toque na bola.

---

# 34.13 Integração

O Match Setup System comunica-se com:

* Team Setup System;
* Match Controller;
* Ball Engine;
* Utility AI;
* Statistics System;
* Event Bus.

---

# 34.14 Regras Arquiteturais

* Nenhuma partida inicia sem validação.
* Todos os sistemas devem estar inicializados.
* O estado inicial é sempre determinístico.
* Apenas os sorteios utilizam aleatoriedade.
* O primeiro evento da partida é sempre `MATCH_STARTED`.

---

# 34.15 Eventos

```text
MATCH_LOADING

MATCH_VALIDATED

COIN_TOSS

KICKOFF_TEAM_SELECTED

FIELD_SIDE_SELECTED

SYSTEMS_INITIALIZED

MATCH_STARTED
```

---

# 34.16 Checklist de Implementação

## Estrutura

* [ ] Criar classe `MatchSetupSystem`.
* [ ] Criar inicializador da partida.
* [ ] Criar validador.

## Inicialização

* [ ] Carregar equipes.
* [ ] Posicionar jogadores.
* [ ] Posicionar bola.
* [ ] Inicializar sistemas.

## Sorteios

* [ ] Saída de bola.
* [ ] Lado do campo.

## Debug

* [ ] Mostrar validações.
* [ ] Mostrar estado inicial.
* [ ] Mostrar tempo inicial.
* [ ] Mostrar sistemas carregados.

---

# 34.17 Exemplo Completo

Situação.

O jogador inicia uma partida do Campeonato Brasileiro.

Fluxo.

```text
Selecionar partida

↓

Carregar Flamengo

↓

Carregar Palmeiras

↓

Validar escalações

↓

Sortear saída

↓

Palmeiras

↓

Sortear lados

↓

Flamengo ataca para a direita

↓

Posicionar jogadores

↓

Inicializar sistemas

↓

MATCH_STARTED

↓

Primeiro toque na bola

↓

Tick 1
```

---

# 34.18 Conclusão

O Match Setup System garante que toda partida comece em um estado consistente e validado. Ele isola toda a preparação da Match Engine, permitindo que a simulação seja iniciada apenas quando todos os sistemas estiverem sincronizados e prontos para operar.

---

# 📌 Decisão arquitetural importante

Eu faria uma pequena alteração em relação aos jogos tradicionais: **o Match Setup System deve gerar um objeto imutável chamado `MatchContext`**, que será compartilhado por toda a Match Engine.

Exemplo:

```text
MatchContext

├── Competição
├── Estádio (opcional)
├── Equipe A
├── Equipe B
├── Formação
├── Visões Táticas
├── Funções Táticas
├── Árbitro
├── Tempo de jogo
├── Configuração da partida
└── Seed aleatória
```

O `MatchContext` contém todas as informações fixas da partida. Durante os 90 minutos, ele não é alterado; apenas o estado da partida (posição da bola, jogadores, placar, eventos etc.) evolui. Essa separação entre **contexto** e **estado** deixa a arquitetura mais limpa, facilita a reprodução de partidas usando a mesma *seed* aleatória e simplifica testes e depuração da Match Engine.

