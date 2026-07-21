Perfeito. Agora entramos em um sistema que parece simples, mas influencia diretamente o ritmo da partida.

A arbitragem não serve apenas para marcar faltas. Ela controla quando o jogo para, quando continua, aplica vantagem, valida gols e garante que todas as regras do futebol sejam respeitadas.

Na arquitetura do Fut Simulator, o árbitro será praticamente uma IA independente.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 025

**Título:** Sistema de Arbitragem (Referee System)

---

# 25.1 Objetivo

Este documento define o funcionamento completo da arbitragem durante uma partida.

O Sistema de Arbitragem é responsável por:

* validar eventos;
* aplicar as regras do futebol;
* marcar faltas;
* conceder vantagem;
* validar gols;
* controlar reinícios de jogo;
* aplicar cartões;
* encerrar os tempos.

A arbitragem não participa da simulação dos jogadores. Ela apenas interpreta os acontecimentos da Match Engine.

---

# 25.2 Filosofia

O árbitro não "sabe" o que aconteceu.

Ele interpreta os eventos produzidos pela Match Engine.

Exemplo:

```text
Carrinho

↓

Probability Engine

↓

Contato

↓

Referee System

↓

Analisa intensidade

↓

Decide:

• segue o jogo
• falta
• cartão
```

Isso desacopla completamente a arbitragem da física do jogo.

---

# 25.3 Fluxo Geral

```text
Evento

↓

Referee System

↓

Verificar regra

↓

Aplicar decisão

↓

Atualizar Match Controller

↓

Reposição
```

---

# 25.4 Responsabilidades

O sistema controla:

* faltas;
* vantagem;
* escanteios;
* laterais;
* tiros de meta;
* gols;
* impedimentos;
* cartões;
* reinícios;
* tempo regulamentar.

---

# 25.5 Estados da Arbitragem

```text
OBSERVANDO

↓

ANALISANDO EVENTO

↓

DECISÃO

↓

REPOSIÇÃO

↓

OBSERVANDO
```

A arbitragem nunca interfere enquanto não houver um evento relevante.

---

# 25.6 Vantagem

Nem toda falta interrompe imediatamente a partida.

Fluxo:

```text
Contato

↓

Falta detectada

↓

Equipe mantém vantagem ofensiva?

↓

SIM

↓

Seguir jogo

↓

Sem vantagem?

↓

Marcar falta
```

A vantagem poderá durar alguns segundos antes da interrupção.

---

# 25.7 Critérios de Falta

O árbitro considera:

* intensidade do contato;
* direção do movimento;
* disputa da bola;
* resultado da ação;
* contexto.

Nem todo contato físico é infração.

---

# 25.8 Critérios de Cartão

Após confirmar uma falta, o sistema avalia:

* imprudência;
* força excessiva;
* impedimento de ataque promissor;
* oportunidade clara de gol;
* reincidência (implementação futura).

Possíveis decisões:

* sem cartão;
* amarelo;
* vermelho.

---

# 25.9 Validação de Gol

Após a bola cruzar completamente a linha:

```text
Ball Engine

↓

GOAL_DETECTED

↓

Referee System

↓

Validar

↓

Gol confirmado

↓

Kick-Off
```

Caso exista impedimento ou falta anterior, o gol é anulado.

---

# 25.10 Reposições

O árbitro determina automaticamente:

* lateral;
* escanteio;
* tiro de meta;
* tiro livre;
* pênalti;
* bola ao chão (futuro).

Depois comunica ao Match Controller.

---

# 25.11 Comunicação com o Match Controller

O árbitro nunca reinicia a partida.

Ele apenas informa:

```text
Escanteio

↓

Match Controller

↓

Organiza jogadores

↓

Cobrança

↓

PLAYING
```

---

# 25.12 Tempo de Jogo

O árbitro controla:

* início;
* intervalo;
* acréscimos;
* apito final.

O relógio continua pertencendo ao Match Controller.

A arbitragem apenas decide quando um tempo deve terminar.

---

# 25.13 Personalidade do Árbitro (Expansão Futura)

A arquitetura permitirá diferentes estilos.

Exemplos:

### Árbitro Rigoroso

* marca mais faltas;
* aplica mais cartões.

---

### Árbitro Tolerante

* permite mais contato físico;
* aplica vantagem com maior frequência.

Esses perfis não existirão inicialmente, mas a arquitetura será preparada.

---

# 25.14 Integração

O Referee System comunica-se com:

* Match Controller;
* Ball Engine;
* Probability Engine;
* Statistics System;
* Event Bus.

---

# 25.15 Regras Arquiteturais

* O árbitro nunca controla jogadores.
* Toda decisão nasce de eventos da Match Engine.
* O árbitro pode aplicar vantagem.
* Nenhuma reposição acontece sem validação.
* Todo gol precisa ser confirmado.

---

# 25.16 Eventos

```text
FOUL_DETECTED

ADVANTAGE_PLAYED

PLAY_STOPPED

PLAY_RESUMED

GOAL_CONFIRMED

GOAL_DISALLOWED

YELLOW_CARD

RED_CARD

FREE_KICK

CORNER_KICK

GOAL_KICK

THROW_IN

PENALTY_AWARDED

MATCH_RESTART
```

---

# 25.17 Checklist de Implementação

## Estrutura

* [ ] Criar classe `RefereeSystem`.
* [ ] Criar analisador de infrações.
* [ ] Criar gerenciador de vantagem.

## Regras

* [ ] Detectar faltas.
* [ ] Detectar cartões.
* [ ] Validar gols.
* [ ] Determinar reposições.

## Integração

* [ ] Integrar Match Controller.
* [ ] Integrar Ball Engine.
* [ ] Integrar Event Bus.

## Debug

* [ ] Mostrar motivo da decisão.
* [ ] Mostrar regra aplicada.
* [ ] Mostrar vantagem ativa.
* [ ] Mostrar histórico disciplinar.

---

# 25.18 Exemplo Completo

Situação:

O atacante recebe um passe e sofre um carrinho por trás.

Fluxo:

```text
Carrinho

↓

Probability Engine

↓

Contato confirmado

↓

Referee System

↓

Analisa intensidade

↓

Falta

↓

Ataque continua?

↓

Não

↓

Apito

↓

Cartão amarelo

↓

Tiro livre
```

Se o companheiro do atacante continuasse livre em direção ao gol, o sistema aplicaria vantagem e registraria a falta para uma possível punição na primeira interrupção.

---

# 25.19 Conclusão

O Sistema de Arbitragem garante que a partida siga as regras do futebol sem interferir diretamente na inteligência dos jogadores. Ele interpreta os eventos produzidos pela Match Engine, decide quando o jogo deve ser interrompido e coordena a aplicação das regras, mantendo a simulação organizada, justa e expansível.

---

# 📌 Decisão arquitetural importante

Existe uma decisão que pode simplificar bastante toda a engine:

**o árbitro nunca "enxerga" a partida em tempo real; ele apenas consome eventos já resolvidos.**

Ou seja:

```text
Movement Engine
        │
Probability Engine
        │
Ball Engine
        │
──────── EVENT BUS ────────
        │
        ▼
Referee System
        │
Analisa o evento
        │
Decisão
        │
Match Controller
```

Isso elimina dependências circulares e torna a arbitragem totalmente desacoplada da simulação. Se no futuro você adicionar **VAR**, revisão de lances, árbitros com personalidades diferentes ou até regras alternativas para modos de jogo, será possível fazer isso sem alterar a Match Engine principal. É uma arquitetura limpa, escalável e muito fácil de manter.

