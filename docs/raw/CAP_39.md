Perfeito. Agora chegamos ao último grande capítulo funcional do projeto.

Depois dele, praticamente toda a documentação do **Fut Simulator** estará concluída.

Este capítulo define como o jogo será organizado internamente em termos de código.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 039

**Título:** Project Architecture (Arquitetura Geral do Projeto)

---

# 39.1 Objetivo

Este documento define a arquitetura geral do Fut Simulator.

Seu objetivo é estabelecer como todos os sistemas do jogo se relacionam, mantendo o projeto organizado, modular e escalável.

Cada sistema possui uma responsabilidade única e comunica-se apenas através de interfaces bem definidas.

---

# 39.2 Filosofia

O Fut Simulator segue uma arquitetura modular.

Cada sistema resolve apenas um problema.

Exemplo.

```text id="v7rw0v"
Draft System

↓

gera equipes

↓

Team Setup

↓

configura equipes

↓

Match Setup

↓

prepara partida

↓

Match Controller

↓

executa partida
```

Nenhum sistema invade a responsabilidade do outro.

---

# 39.3 Estrutura Geral

```text id="jlwm18"
Core

│

├── Database

├── Competition

├── Draft

├── Team Setup

├── Match

├── Statistics

├── Save

├── UI
```

Cada módulo pode evoluir independentemente.

---

# 39.4 Camadas

O projeto será dividido em quatro camadas.

```text id="56d6ud"
Interface

↓

Game Systems

↓

Simulation

↓

Core
```

---

## Interface

Responsável por:

* menus;
* telas;
* HUD;
* visualização 2D;
* modo texto.

Nunca executa lógica de jogo.

---

## Game Systems

Responsável por:

* competições;
* Draft;
* Team Setup;
* Save;
* configurações.

---

## Simulation

Responsável por:

* Match Controller;
* Utility AI;
* Ball Engine;
* Probability Engine;
* Movement Engine;
* Referee System;
* Goalkeeper System.

Toda a inteligência da partida está aqui.

---

## Core

Responsável por:

* estruturas de dados;
* utilidades;
* eventos;
* matemática;
* randomização;
* configurações globais.

---

# 39.5 Organização de Pastas

Estrutura sugerida.

```text id="ynjqbz"
src/

core/

database/

competition/

draft/

match/

ui/

save/

assets/

tests/
```

Cada módulo possui independência.

---

# 39.6 Comunicação

Todos os módulos comunicam-se através de eventos ou chamadas públicas.

Exemplo.

```text id="jzwsle"
Draft

↓

Competition

↓

Match Setup

↓

Match Controller
```

Não existem dependências circulares.

---

# 39.7 Banco de Dados

O banco de jogadores será carregado apenas uma vez.

Durante a partida.

Todos os sistemas utilizam referências.

Nunca cópias.

---

# 39.8 Estado da Partida

O estado atual da partida é armazenado em um único objeto.

```text id="92myec"
MatchState

├── Bola

├── Jogadores

├── Tempo

├── Placar

├── Eventos

├── Estatísticas
```

Todos os sistemas trabalham sobre esse estado compartilhado.

---

# 39.9 Fluxo Completo

```text id="j4d8de"
Menu

↓

Competição

↓

Team Setup

↓

Match Setup

↓

Match Controller

↓

Match Engine

↓

Statistics

↓

Competition

↓

Save

↓

Menu
```

---

# 39.10 Responsabilidades

## Database

Fornece dados.

---

## Draft

Monta equipes.

---

## Competition

Organiza campeonatos.

---

## Team Setup

Configura equipes.

---

## Match Setup

Inicializa partidas.

---

## Match Controller

Controla a simulação.

---

## Match Engine

Executa o futebol.

---

## Statistics

Registra tudo.

---

## Save

Persiste dados.

---

## UI

Exibe tudo ao jogador.

---

# 39.11 Dependências

Fluxo permitido.

```text id="kwvfbc"
UI

↓

Competition

↓

Draft

↓

Team Setup

↓

Match

↓

Core
```

Fluxos proibidos.

```text id="ktg2sv"
Match

↓

UI
```

```text id="qkn64k"
Statistics

↓

Draft
```

A arquitetura deve permanecer desacoplada.

---

# 39.12 Escalabilidade

A arquitetura permite adicionar futuramente.

* novos campeonatos;
* novos modos de jogo;
* novos tipos de Draft;
* novos sistemas de visualização;
* novas estatísticas.

Sem alterar a Match Engine.

---

# 39.13 Eventos Globais

```text id="i2y9dn"
GAME_STARTED

COMPETITION_CREATED

MATCH_STARTED

MATCH_FINISHED

SAVE_CREATED

SAVE_LOADED

GAME_EXITED
```

---

# 39.14 Checklist de Implementação

## Estrutura

* [ ] Criar estrutura de pastas.
* [ ] Criar módulos principais.
* [ ] Criar interfaces públicas.

## Core

* [ ] Event Bus.
* [ ] Configurações globais.
* [ ] Utilidades matemáticas.
* [ ] Gerador de números aleatórios.

## Integração

* [ ] Conectar módulos.
* [ ] Eliminar dependências circulares.
* [ ] Validar fluxo completo.

## Debug

* [ ] Mostrar módulos carregados.
* [ ] Mostrar tempo de inicialização.
* [ ] Registrar eventos globais.

---

# 39.15 Fluxo Completo do Jogo

Exemplo.

```text id="sr2hwd"
Menu Principal

↓

Campeonato Brasileiro

↓

Selecionar Equipe

↓

Team Setup

↓

Match Setup

↓

Match Controller

↓

Match Engine

↓

Visualização

↓

Fim da Partida

↓

Atualizar Competição

↓

Salvar

↓

Próxima Rodada
```

O mesmo fluxo é utilizado no modo Draft, alterando apenas a etapa inicial de montagem da equipe.

---

# 39.16 Conclusão

A arquitetura do Fut Simulator foi projetada para priorizar simplicidade, separação de responsabilidades e reutilização. Cada sistema possui uma função clara e comunica-se com os demais por interfaces bem definidas, permitindo que o projeto cresça sem comprometer a estabilidade da Match Engine.

---

# 📌 Decisão arquitetural final

Se eu pudesse escolher apenas **uma decisão** para guiar todo o desenvolvimento do Fut Simulator, seria esta:

> **A Match Engine é o produto. Todo o resto existe para alimentá-la ou apresentar seus resultados.**

Isso significa que:

* A **Database** fornece os jogadores.
* O **Competition System** define quem joga contra quem.
* O **Draft System** monta os elencos.
* O **Team Setup** configura as equipes.
* O **Match Setup** prepara a partida.
* O **Match Controller** coordena a execução.
* A **Match Engine** simula o futebol.
* O **Statistics System** registra o que aconteceu.
* O **Visualization System** mostra ao usuário.
* O **Save System** preserva o progresso.

Essa filosofia mantém o foco do projeto exatamente onde ele deve estar: criar uma simulação de futebol inteligente, consistente e divertida. Todo o restante da arquitetura existe para dar suporte a esse objetivo, sem competir com ele.

