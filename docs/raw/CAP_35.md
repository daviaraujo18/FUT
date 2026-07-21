Perfeito. Agora entramos no último sistema antes da execução contínua da Match Engine.

Até aqui já definimos:

* Como montar o time.
* Como configurar a equipe.
* Como preparar uma partida.

Agora falta definir **quem controla toda a partida**.

Esse será o cérebro da simulação.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 035

**Título:** Match Controller (Controlador da Partida)

---

# 35.1 Objetivo

Este documento define o sistema responsável por controlar o ciclo de vida completo de uma partida.

O Match Controller coordena todos os demais sistemas, determina quando cada um é executado e controla os estados da partida.

Ele não toma decisões de futebol.

Sua função é apenas coordenar a simulação.

---

# 35.2 Filosofia

O Match Controller funciona como um maestro.

Cada sistema possui sua responsabilidade.

O Controller apenas organiza a ordem de execução.

```text id="2rj6jp"
Match Controller

↓

Ball Engine

↓

Utility AI

↓

Movement Engine

↓

Probability Engine

↓

Referee System

↓

Statistics System

↓

Interface
```

---

# 35.3 Responsabilidades

O Match Controller controla:

* início da partida;
* primeiro tempo;
* intervalo;
* segundo tempo;
* acréscimos;
* encerramento.

Também controla:

* cronômetro;
* ticks;
* pausas;
* reinícios.

---

# 35.4 Estados da Partida

A partida sempre estará em apenas um estado.

```text id="bxkgte"
LOADING

↓

READY

↓

FIRST_HALF

↓

HALF_TIME

↓

SECOND_HALF

↓

EXTRA_TIME (opcional)

↓

PENALTIES (opcional)

↓

FINISHED
```

A mudança entre estados acontece apenas pelo Match Controller.

---

# 35.5 Loop Principal

Durante a partida.

O Controller executa continuamente.

```text id="h1h2lh"
Atualizar Tempo

↓

Executar Utility AI

↓

Executar Movement Engine

↓

Executar Ball Engine

↓

Executar Probability Engine

↓

Executar Referee System

↓

Executar Statistics System

↓

Atualizar Interface

↓

Próximo Tick
```

Todos os sistemas são executados na mesma ordem em todos os ticks.

---

# 35.6 Controle do Tempo

O cronômetro é responsabilidade exclusiva do Match Controller.

Ele controla:

* minuto;
* segundo;
* tick;
* acréscimos.

Nenhum outro sistema altera o tempo.

---

# 35.7 Intervalo

Ao final do primeiro tempo.

O Controller:

* pausa a simulação;
* troca os lados do campo;
* reposiciona as equipes;
* inicia o segundo tempo.

---

# 35.8 Reinícios

Após eventos como:

* gol;
* falta;
* lateral;
* escanteio;
* tiro de meta.

O Match Controller aguarda que o Set Pieces System reposicione os jogadores.

Somente depois a simulação continua.

---

# 35.9 Encerramento

A partida termina quando:

* o tempo regulamentar acaba;
* os acréscimos terminam;
* não existe jogada ofensiva pendente.

Em competições eliminatórias.

O Controller inicia:

* prorrogação;
* disputa por pênaltis.

Quando necessário.

---

# 35.10 Comunicação

O Controller envia comandos.

```text id="ifzjhp"
START_MATCH

HALF_TIME

SECOND_HALF

MATCH_FINISHED

MATCH_PAUSED

MATCH_RESUMED
```

Os demais sistemas apenas respondem.

---

# 35.11 Integração

O Match Controller comunica-se com:

* Match Setup System;
* Ball Engine;
* Utility AI;
* Movement Engine;
* Probability Engine;
* Referee System;
* Set Pieces System;
* Statistics System;
* Event Bus;
* Interface.

---

# 35.12 Regras Arquiteturais

* Apenas o Match Controller altera o estado da partida.
* Apenas o Match Controller controla o tempo.
* Nenhum sistema executa fora da ordem definida.
* Todos os sistemas utilizam o mesmo tick.
* O Controller nunca interfere nas decisões da IA.

---

# 35.13 Eventos

```text id="k1t9ee"
MATCH_READY

FIRST_HALF_STARTED

HALF_TIME_STARTED

SECOND_HALF_STARTED

EXTRA_TIME_STARTED

PENALTIES_STARTED

MATCH_FINISHED

MATCH_PAUSED

MATCH_RESUMED
```

---

# 35.14 Checklist de Implementação

## Estrutura

* [ ] Criar classe `MatchController`.
* [ ] Implementar máquina de estados.
* [ ] Implementar loop principal.

## Tempo

* [ ] Controlar cronômetro.
* [ ] Controlar ticks.
* [ ] Controlar acréscimos.

## Estados

* [ ] Primeiro tempo.
* [ ] Intervalo.
* [ ] Segundo tempo.
* [ ] Prorrogação.
* [ ] Pênaltis.

## Integração

* [ ] Inicializar sistemas.
* [ ] Encerrar sistemas.
* [ ] Publicar eventos.

## Debug

* [ ] Mostrar estado atual.
* [ ] Mostrar tick atual.
* [ ] Mostrar tempo da partida.
* [ ] Mostrar sistema em execução.

---

# 35.15 Exemplo Completo

Situação.

Início de uma partida válida.

Fluxo.

```text id="y7gfmr"
Match Setup

↓

MATCH_READY

↓

FIRST_HALF_STARTED

↓

Tick 1

↓

Tick 2

↓

...

↓

45:00

↓

HALF_TIME_STARTED

↓

Troca de lados

↓

SECOND_HALF_STARTED

↓

90:00

↓

Acréscimos

↓

MATCH_FINISHED

↓

Statistics System

↓

Competition System
```

---

# 35.16 Performance

O Match Controller deve manter um ciclo de execução determinístico.

Todos os sistemas recebem exatamente um ciclo por tick.

Isso garante que:

* a simulação seja reproduzível utilizando a mesma seed;
* partidas simuladas em segundo plano produzam os mesmos resultados que partidas assistidas;
* futuras otimizações (como multithreading ou aceleração da IA) possam ser implementadas sem alterar as regras do jogo.

---

# 35.17 Conclusão

O Match Controller é o núcleo operacional da Match Engine. Ele coordena todos os sistemas envolvidos na simulação, controla o fluxo temporal da partida e garante que cada módulo execute sua função na ordem correta, mantendo a partida consistente do primeiro ao último apito.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma pequena melhoria em relação à documentação anterior.

Em vez de o `MatchController` chamar diretamente cada sistema, eu utilizaria um **Pipeline de Simulação**, em que cada sistema implementa uma interface comum.

Exemplo:

```text
Simulation Pipeline

↓

Time System

↓

Utility AI

↓

Movement Engine

↓

Ball Engine

↓

Probability Engine

↓

Referee System

↓

Statistics System

↓

Rendering (2D ou Texto)
```

Cada módulo implementaria algo semelhante a:

```text
ISimulationSystem

update(matchState, deltaTick)
```

Assim, o `MatchController` apenas percorre a lista de sistemas registrados. Isso reduz o acoplamento, facilita adicionar novos módulos (como clima, VAR ou comentários automáticos no futuro) e mantém a arquitetura limpa sem alterar o controlador principal. É um padrão muito utilizado em engines de jogos por ser simples, escalável e fácil de testar.

