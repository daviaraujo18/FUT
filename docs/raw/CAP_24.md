Perfeito. A partir daqui saímos dos motores individuais e entramos no **maestro da partida**.

Todos os sistemas criados até agora funcionam de forma independente. Agora precisamos de um sistema que coordene tudo.

Na minha opinião, este capítulo é a **espinha dorsal da Match Engine**.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 024

**Título:** Match Controller (Controlador da Partida)

---

# 24.1 Objetivo

Este documento define o sistema responsável por controlar toda a execução de uma partida.

O Match Controller coordena:

* início da partida;
* cronômetro;
* estados do jogo;
* execução dos sistemas;
* reposições;
* gols;
* intervalo;
* fim da partida.

Ele não toma decisões táticas nem controla jogadores.

Seu papel é apenas organizar toda a Match Engine.

---

# 24.2 Filosofia

Todos os sistemas do jogo funcionam de maneira independente.

O Match Controller apenas determina:

> **"Quem executa agora?"**

Ele atua como um orquestrador.

---

# 24.3 Arquitetura Geral

```text
                Match Controller
                      │
      ┌───────────────┼────────────────┐
      ▼               ▼                ▼
 Match Clock      Ball Engine     Event System
      │               │                │
      ▼               ▼                ▼
 Perception      Movement Engine   Statistics
      │               │
      ▼               ▼
 Utility AI     Probability Engine
```

Nenhum sistema chama outro diretamente sem passar pelo fluxo definido pelo Match Controller.

---

# 24.4 Estados da Partida

A partida sempre estará em um estado.

```text
PRE_MATCH

↓

KICK_OFF

↓

PLAYING

↓

BALL_OUT

↓

SET_PIECE

↓

HALF_TIME

↓

SECOND_HALF

↓

MATCH_FINISHED
```

Cada estado possui regras específicas.

---

# 24.5 Fluxo Principal

Enquanto a partida estiver em:

```text
PLAYING
```

o controlador executa continuamente.

```text
Atualizar relógio

↓

Atualizar percepção

↓

Executar Utility AI

↓

Executar Movement Engine

↓

Executar Ball Engine

↓

Executar Probability Engine

↓

Gerar eventos

↓

Atualizar estatísticas

↓

Próximo Tick
```

Essa sequência nunca muda.

---

# 24.6 Ordem de Execução

Para evitar inconsistências, existe uma ordem fixa.

1. Match Clock
2. Perception System
3. Utility AI
4. Movement Engine
5. Ball Engine
6. Probability Engine
7. Arbitragem
8. Estatísticas
9. Eventos

Nenhum sistema executa fora dessa ordem.

---

# 24.7 Match Clock

O relógio oficial da partida é controlado exclusivamente pelo Match Controller.

Ele controla:

* primeiro tempo;
* segundo tempo;
* acréscimos;
* pausa;
* intervalo.

Nenhum outro sistema altera o tempo.

---

# 24.8 Tick da Engine

Toda a partida ocorre em pequenos ciclos.

Exemplo.

```text
Tick 1

↓

Tick 2

↓

Tick 3

↓

...

↓

Fim da partida
```

Cada Tick representa uma pequena fração do tempo de jogo.

A duração exata será configurável durante o desenvolvimento para facilitar o balanceamento.

---

# 24.9 Eventos

Sempre que ocorre algo importante.

Exemplo.

* gol;
* falta;
* escanteio;
* impedimento;
* cartão.

O Match Controller pausa o fluxo normal.

↓

Entrega o controle ao sistema responsável.

↓

Após a reposição.

↓

Retorna ao estado PLAYING.

---

# 24.10 Controle da Posse

O controlador registra.

* equipe com posse;
* jogador controlador;
* tempo de posse;
* sequência ofensiva.

Esses dados alimentam as estatísticas da partida.

---

# 24.11 Controle das Substituições

Quando o sistema detectar:

* pedido de substituição;
* lesão (futuro);
* expulsão.

O Match Controller interrompe a partida no momento permitido.

Executa a substituição.

Depois reinicia normalmente.

---

# 24.12 Controle do Tempo

O cronômetro nunca para completamente.

Mesmo durante:

* laterais;
* escanteios;
* faltas.

O tempo continua correndo.

Apenas eventos específicos adicionam acréscimos ao final de cada tempo.

---

# 24.13 Intervalo

Ao atingir o fim do primeiro tempo.

Fluxo.

```text
Fim do tempo

↓

Apito

↓

Atualizar estatísticas

↓

Recuperação parcial da stamina

↓

Troca de lados

↓

Segundo tempo
```

---

# 24.14 Fim da Partida

Fluxo.

```text
Tempo encerrado

↓

Última posse respeitada

↓

Apito Final

↓

Gerar estatísticas

↓

Atualizar temporada

↓

Encerrar Match Engine
```

---

# 24.15 Modos de Simulação

O Match Controller será compatível com dois modos.

### Simulação 2D

Executa todos os ticks normalmente.

Renderiza jogadores e bola.

---

### Simulação por Eventos

Executa exatamente os mesmos ticks.

Apenas não renderiza.

Os eventos importantes são enviados para a interface.

Assim, ambos os modos utilizam a mesma Match Engine.

---

# 24.16 Integração

O Match Controller coordena:

* Match Clock;
* Ball Engine;
* Movement Engine;
* Utility AI;
* Probability Engine;
* Arbitragem;
* Estatísticas;
* Temporada.

Nenhum sistema controla diretamente o fluxo da partida.

---

# 24.17 Regras Arquiteturais

* Existe apenas um Match Controller por partida.
* Todos os sistemas executam na mesma ordem.
* Nenhum sistema modifica diretamente o relógio.
* O controlador gerencia todos os estados da partida.
* Todo evento relevante passa pelo Match Controller.

---

# 24.18 Eventos

```text
MATCH_STARTED

FIRST_HALF_STARTED

HALF_TIME

SECOND_HALF_STARTED

MATCH_PAUSED

MATCH_RESUMED

MATCH_FINISHED

STATE_CHANGED

TICK_STARTED

TICK_FINISHED
```

---

# 24.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `MatchController`.
* [ ] Criar máquina de estados da partida.
* [ ] Criar `MatchClock`.

## Execução

* [ ] Implementar loop principal.
* [ ] Definir ordem fixa dos sistemas.
* [ ] Gerenciar transições de estado.

## Partida

* [ ] Implementar início da partida.
* [ ] Implementar intervalo.
* [ ] Implementar fim da partida.

## Interface

* [ ] Integrar modo 2D.
* [ ] Integrar modo por eventos.

## Debug

* [ ] Mostrar estado atual da partida.
* [ ] Mostrar Tick atual.
* [ ] Mostrar sistema em execução.
* [ ] Registrar tempo de execução de cada sistema.

---

# 24.20 Exemplo Completo

Situação:

Minuto **63:41**.

A bola sai pela linha de fundo após um desvio do zagueiro.

Fluxo:

```text
Ball Engine

↓

Detecta BALL_OUT

↓

Match Controller

↓

Altera estado para SET_PIECE

↓

Arbitragem confirma escanteio

↓

Reposiciona jogadores

↓

Executa cobrança

↓

Estado volta para PLAYING

↓

Loop principal continua
```

Nenhum outro sistema precisa saber como o escanteio foi organizado; todos apenas reagem ao novo estado da partida.

---

# 24.21 Conclusão

O Match Controller é o sistema responsável por sincronizar toda a Match Engine. Ele garante que cada módulo execute sua função na ordem correta, controla os estados da partida e mantém o fluxo consistente do início ao fim, independentemente de a partida estar sendo exibida em 2D ou apenas por eventos.

---

# 📌 Decisão arquitetural mais importante

Aqui está uma decisão que considero essencial para a longevidade do projeto.

**Toda a Match Engine será orientada a eventos (Event-Driven Architecture).**

Em vez de sistemas chamarem diretamente uns aos outros, eles publicarão eventos.

Exemplo:

```text
Passing System

↓

PASS_COMPLETED

↓

Event Bus

      ├──────── Statistics System
      ├──────── Commentary System
      ├──────── Match Controller
      ├──────── Achievements
      ├──────── Replay System (futuro)
      └──────── Highlights System (futuro)
```

Isso traz enormes vantagens:

* sistemas ficam desacoplados;
* adicionar novas funcionalidades não exige alterar os sistemas existentes;
* o modo 2D, o modo por eventos e futuras transmissões/replays utilizam exatamente os mesmos eventos;
* facilita testes, manutenção e expansão da engine.

Na minha visão, essa arquitetura será um dos maiores diferenciais técnicos do Fut Simulator, permitindo que o projeto cresça por muitos anos sem que a base precise ser reescrita.

