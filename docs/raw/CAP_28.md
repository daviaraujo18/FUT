Perfeito. Agora chegamos ao último grande sistema de regras do futebol.

Depois de documentar:

* Arbitragem;
* Disciplina;
* Impedimento;

agora falta definir **como todas as reposições acontecem**.

Esse capítulo engloba praticamente todas as bolas paradas do jogo.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 028

**Título:** Sistema de Bolas Paradas (Set Pieces System)

---

# 28.1 Objetivo

Este documento define o funcionamento de todas as reposições de jogo.

O Set Pieces System controla:

* laterais;
* tiros de meta;
* escanteios;
* faltas;
* pênaltis;
* saída de bola;
* reposições do goleiro.

O objetivo é organizar os jogadores antes da cobrança e reiniciar a partida de forma consistente.

---

# 28.2 Filosofia

Uma bola parada não é apenas uma cobrança.

Ela possui três fases distintas:

```text
Interrupção

↓

Reposicionamento

↓

Execução
```

Cada fase possui regras próprias.

---

# 28.3 Fluxo Geral

```text
Evento

↓

Match Controller

↓

Set Pieces System

↓

Reposicionar equipes

↓

Utility AI escolhe cobrador

↓

Executar cobrança

↓

PLAYING
```

---

# 28.4 Tipos de Bola Parada

O sistema suporta:

```text
Kick-Off

↓

Throw-In

↓

Goal Kick

↓

Corner Kick

↓

Free Kick

↓

Penalty Kick

↓

Goalkeeper Distribution
```

Cada tipo possui regras específicas.

---

# 28.5 Saída de Bola

Após:

* início da partida;
* início do segundo tempo;
* gol.

Fluxo:

```text
Centro do campo

↓

Reposicionar equipes

↓

Apito

↓

Passe inicial

↓

PLAYING
```

---

# 28.6 Laterais

Ao detectar saída pela linha lateral.

Fluxo:

```text
BALL_OUT

↓

Referee System

↓

Throw-In

↓

Reposicionar jogadores

↓

Escolher cobrador

↓

Cobrança
```

Jogadores próximos oferecem opções de passe conforme suas funções táticas.

---

# 28.7 Tiro de Meta

Após a bola sair pela linha de fundo tocada pelo ataque.

O goleiro poderá escolher entre:

* passe curto;
* passe médio;
* lançamento longo.

A decisão será tomada pela Utility AI considerando:

* visão tática;
* pressão adversária;
* atributos de passe do goleiro.

---

# 28.8 Escanteios

Durante um escanteio.

O sistema organiza automaticamente:

* cobrador;
* atacantes;
* defensores;
* goleiro.

Cada jogador recebe uma função temporária.

Exemplo:

```text
Primeira trave

Segunda trave

Marca do pênalti

Rebote

Cobertura

Contra-ataque
```

---

# 28.9 Faltas

Existem três categorias.

### Curta

Passe rápido.

---

### Média distância

Cruzamento ou chute.

---

### Longa distância

Lançamento para a área.

A Utility AI escolhe a melhor alternativa.

---

# 28.10 Pênaltis

Fluxo:

```text
Pênalti marcado

↓

Escolher cobrador

↓

Posicionar goleiro

↓

Probability Engine

↓

Finalização

↓

Defesa ou Gol

↓

Rebote (quando permitido)
```

O rebote permanece em jogo.

---

# 28.11 Reposição do Goleiro

Após defesa ou tiro de meta.

O goleiro avalia:

* distribuição curta;
* lançamento;
* reposição rápida;
* esperar organização.

Essa decisão depende da visão tática.

---

# 28.12 Organização dos Jogadores

Antes da cobrança.

O Set Pieces System substitui temporariamente as funções normais.

Exemplo.

Um zagueiro.

Normalmente:

```text
Ball Playing Defender
```

Durante um escanteio ofensivo.

↓

Função temporária:

```text
Atacar segunda trave
```

Após a cobrança.

↓

Retorna à função original.

---

# 28.13 Funções Temporárias

Exemplos.

Escanteio ofensivo.

* primeira trave;
* segunda trave;
* rebote;
* bloquear goleiro;
* cobertura.

---

Escanteio defensivo.

* marcação individual;
* marcação por zona;
* poste;
* saída para contra-ataque.

---

Falta lateral.

* barreira;
* linha defensiva;
* infiltração;
* rebote.

---

# 28.14 Visões Táticas

A visão tática influencia as cobranças.

### Tiki-Taka

* reposições curtas;
* jogadas ensaiadas rápidas.

---

### Wing Play

* cruzamentos frequentes.

---

### Counter Attack

* reposições rápidas.

---

### Long Ball

* lançamentos longos.

---

# 28.15 Escolha do Cobrador

O sistema calcula um Score para cada jogador.

Exemplo:

Escanteio.

```text
Crossing

+

Curve

+

Long Passing

+

Composure
```

Falta direta.

```text
Free Kick Accuracy

+

Shot Power

+

Curve

+

Composure
```

Pênalti.

```text
Penalties

+

Composure

+

Finishing
```

O jogador com maior score será o cobrador padrão.

---

# 28.16 Integração

O Set Pieces System comunica-se com:

* Match Controller;
* Utility AI;
* Ball Engine;
* Probability Engine;
* Referee System;
* Movement Engine.

---

# 28.17 Regras Arquiteturais

* Toda bola parada pausa o estado PLAYING.
* Todos os jogadores são reposicionados antes da cobrança.
* Funções temporárias substituem momentaneamente as funções táticas.
* Após a cobrança, todos retornam às funções normais.
* Toda reposição gera evento.

---

# 28.18 Eventos

```text
SET_PIECE_STARTED

KICK_OFF

THROW_IN

GOAL_KICK

CORNER_KICK

FREE_KICK

PENALTY_KICK

GOALKEEPER_DISTRIBUTION

SET_PIECE_FINISHED
```

---

# 28.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `SetPieceSystem`.
* [ ] Criar organizador de posicionamento.
* [ ] Criar seletor de cobradores.

## Cobranças

* [ ] Implementar laterais.
* [ ] Implementar escanteios.
* [ ] Implementar tiros de meta.
* [ ] Implementar faltas.
* [ ] Implementar pênaltis.

## IA

* [ ] Criar funções temporárias.
* [ ] Integrar Utility AI.
* [ ] Integrar visões táticas.

## Debug

* [ ] Mostrar posições temporárias.
* [ ] Mostrar cobrador escolhido.
* [ ] Mostrar estratégia utilizada.

---

# 28.20 Exemplo Completo

Situação:

Minuto **82**.

A bola sai pela linha de fundo após um desvio do zagueiro.

Fluxo:

```text
Ball Engine

↓

BALL_OUT

↓

Referee System

↓

CORNER_KICK

↓

Set Pieces System

↓

Reposicionar jogadores

↓

Escolher cobrador

↓

Distribuir funções temporárias

↓

Cobrança

↓

Ball Engine

↓

PLAYING
```

Caso a bola seja afastada pela defesa, todos os jogadores abandonam automaticamente suas funções temporárias e retornam às funções definidas pela visão tática da equipe.

---

# 28.21 Jogadas Ensaiadas (Playbooks)

O Fut Simulator terá suporte a **jogadas ensaiadas**.

Cada equipe poderá possuir diferentes rotinas para bolas paradas, escolhidas automaticamente pela Utility AI conforme o contexto da partida.

Exemplos de escanteios ofensivos:

* Cruzamento na primeira trave.
* Cruzamento na segunda trave.
* Bola rasteira para entrada da área.
* Escanteio curto.
* Jogada ensaiada com três passes antes do cruzamento.

Exemplos de faltas laterais:

* Cruzamento direto.
* Passe curto seguido de cruzamento.
* Inversão de jogo.
* Finalização surpresa de média distância.

Cada jogada ensaiada define **funções temporárias** para os jogadores, mas não determina o resultado da jogada. A execução continua dependendo da Utility AI, do Probability Engine e dos atributos dos atletas.

---

# 28.22 Conclusão

O Sistema de Bolas Paradas garante que todas as reposições ocorram de forma organizada, respeitando as regras do futebol e as escolhas táticas do treinador. Ao utilizar funções temporárias e jogadas ensaiadas, ele adiciona variedade e profundidade estratégica sem recorrer a scripts rígidos.

---

# 📌 Decisão arquitetural importante

Este é um ponto onde acredito que o **Fut Simulator** pode superar muitos simuladores atuais.

Em vez de criar scripts fixos para escanteios e faltas, eu faria cada bola parada funcionar como um **miniestado tático**.

```text
Escanteio

↓

SetPieceState

↓

Jogadores recebem funções temporárias

↓

Utility AI continua tomando decisões

↓

Movement Engine executa movimentos

↓

Probability Engine resolve ações

↓

Fim da bola parada

↓

Retorno ao estado PLAYING
```

Ou seja, durante uma bola parada, a Match Engine **não muda**. Apenas o contexto muda. Os jogadores continuam raciocinando, se movimentando e tomando decisões normalmente, agora orientados por funções específicas da jogada ensaiada. Isso evita cobranças repetitivas, cria variações naturais e torna cada escanteio, falta ou lateral potencialmente único, exatamente como acontece no futebol real.

