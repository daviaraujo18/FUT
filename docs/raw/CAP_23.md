Perfeito. Agora chegamos ao último grande sistema da Match Engine.

Até agora definimos:

* quem decide;
* como decide;
* como se move;
* como executa.

Agora precisamos definir **o protagonista da partida**:

**a bola**.

Sem um Ball Engine robusto, toda a simulação perde credibilidade.

Na minha opinião, este fecha o núcleo da Match Engine.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 023

**Título:** Ball Engine (Motor da Bola)

---

# 23.1 Objetivo

Este documento define como a bola se comporta durante toda a partida.

O Ball Engine controla:

* trajetória;
* velocidade;
* altura;
* rotação;
* quique;
* desaceleração;
* posse;
* rebotes;
* interação com jogadores.

A bola é tratada como uma entidade independente.

---

# 23.2 Filosofia

A bola nunca pertence "ao jogador".

Ela apenas está sob controle dele.

Em qualquer momento pode:

* escapar;
* ser interceptada;
* desviar;
* quicar;
* mudar de direção.

Isso elimina a sensação de que a bola está "grudada no pé".

---

# 23.3 Estados da Bola

A bola sempre estará em um dos estados abaixo.

```text
CONTROLADA

↓

PASSE

↓

CONDUÇÃO

↓

CRUZAMENTO

↓

LANÇAMENTO

↓

FINALIZAÇÃO

↓

REBOTE

↓

BOLA DIVIDIDA

↓

PARADA
```

Toda ação altera seu estado.

---

# 23.4 Propriedades

A bola possui propriedades físicas próprias.

* posição;
* velocidade;
* direção;
* altura;
* rotação;
* jogador controlador;
* último toque;
* tempo desde o último toque.

Essas informações são atualizadas a cada tick.

---

# 23.5 Posse

Existe diferença entre:

### Posse

Equipe controla a jogada.

---

### Controle

Jogador possui domínio direto.

Exemplo.

Passe em direção ao atacante.

↓

Equipe continua com posse.

↓

Mas nenhum jogador controla a bola.

---

# 23.6 Trajetória

Toda trajetória é calculada.

Exemplo.

Passe rasteiro.

```text
Origem

──────────────►

Destino
```

---

Lançamento.

```text
Origem

╭──────────╮

╰──────────╯

Destino
```

---

Cruzamento.

```text
Lateral

╭──────────────╮

╰──────────────╯

Área
```

---

# 23.7 Velocidade

Cada ação gera uma velocidade inicial.

Exemplo.

| Ação        | Velocidade |
| ----------- | ---------: |
| Passe curto |      Baixa |
| Passe longo |      Média |
| Chute       | Muito alta |
| Cruzamento  |      Média |
| Lançamento  |       Alta |

Depois ocorre desaceleração natural.

---

# 23.8 Altura

A bola possui três níveis principais.

```text
Rasteira

↓

Meia altura

↓

Aérea
```

A altura influencia:

* domínio;
* interceptação;
* cabeceio;
* defesa do goleiro.

---

# 23.9 Rotação

A rotação altera:

* curva;
* velocidade após o quique;
* comportamento em cruzamentos;
* cobranças de falta.

Inicialmente será simplificada.

A arquitetura permite expansão futura.

---

# 23.10 Rebotes

Quando ocorre contato com:

* goleiro;
* trave;
* defensor;
* carrinho;
* bloqueio.

O Ball Engine calcula:

* nova direção;
* nova velocidade;
* nova altura.

Nunca existe rebote pré-programado.

---

# 23.11 Interceptações

Uma bola em movimento pode ser interceptada.

O sistema verifica continuamente:

* posição prevista;
* tempo de chegada;
* alcance do jogador.

Caso alguém alcance primeiro:

↓

Novo controlador.

---

# 23.12 Domínio

Receber a bola não significa controlá-la perfeitamente.

O resultado depende de:

* Ball Control;
* Balance;
* pressão;
* velocidade da bola;
* altura.

Possíveis resultados:

* domínio perfeito;
* domínio parcial;
* bola escapando;
* perda da posse.

---

# 23.13 Condução

Durante a condução.

A bola permanece sempre alguns centímetros à frente do jogador.

Quanto maior a velocidade:

↓

Maior a distância da bola.

Isso aumenta naturalmente o risco de desarme.

---

# 23.14 Bola Livre

A bola pode permanecer sem controlador.

Situações comuns.

* rebote;
* dividida;
* corte;
* erro de domínio;
* carrinho.

Nesse momento o Movement Engine passa a calcular quem chegará primeiro.

---

# 23.15 Fora de Campo

O Ball Engine identifica automaticamente.

* lateral;
* tiro de meta;
* escanteio;
* gol.

A bola muda para estado:

```text
PARADA
```

Até a reposição.

---

# 23.16 Integração

O Ball Engine comunica-se com:

* Passing System;
* Shooting System;
* Dribbling System;
* Goalkeeper System;
* Movement Engine;
* Probability Engine;
* Match Controller.

É um dos sistemas centrais da Match Engine.

---

# 23.17 Regras Arquiteturais

* Existe apenas uma bola.
* A bola nunca pertence permanentemente a um jogador.
* Toda ação altera seu estado.
* Toda colisão recalcula a trajetória.
* Todo toque registra o último jogador.

---

# 23.18 Eventos

```text
BALL_CONTROLLED

BALL_RELEASED

BALL_MOVING

BALL_INTERCEPTED

BALL_REBOUND

BALL_OUT

BALL_STOPPED

BALL_BOUNCE

BALL_TOUCH

GOAL_DETECTED
```

---

# 23.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `Ball`.
* [ ] Criar classe `BallEngine`.
* [ ] Implementar estados da bola.

## Física

* [ ] Implementar trajetória.
* [ ] Implementar desaceleração.
* [ ] Implementar altura.
* [ ] Implementar rebotes.

## Integração

* [ ] Conectar Movement Engine.
* [ ] Conectar Probability Engine.
* [ ] Conectar Goalkeeper System.

## Estatísticas

* [ ] Registrar último toque.
* [ ] Registrar tempo de posse.
* [ ] Registrar velocidade média da bola.

## Debug

* [ ] Mostrar trajetória prevista.
* [ ] Mostrar velocidade.
* [ ] Mostrar altura.
* [ ] Mostrar controlador atual.

---

# 23.20 Exemplo Completo

Situação:

O meia realiza um lançamento para o ponta.

Fluxo:

```text
Utility AI

↓

Passing System

↓

Probability Engine

↓

Ball Engine

↓

Criar trajetória

↓

Atualizar posição da bola

↓

Movement Engine calcula interceptação

↓

Ponta domina

↓

Novo controlador
```

Se um zagueiro alcançar a bola antes, o Ball Engine transfere o controle e gera um evento de interceptação, sem necessidade de scripts específicos.

---

# 23.21 Conclusão

O Ball Engine é o elo físico entre todas as decisões da Match Engine. Ele garante que a bola exista como um objeto independente, sujeito a trajetórias, rebotes, interceptações e erros de domínio. Isso torna a simulação muito mais dinâmica, cria situações imprevisíveis e aproxima o comportamento da bola do futebol real.

---

# 📌 Decisão arquitetural mais importante do projeto

Aqui está uma ideia que considero um dos maiores diferenciais do **Fut Simulator**.

**A bola nunca "segue" um jogador. Os jogadores é que perseguem a bola.**

A arquitetura fica assim:

```text
              Ball Engine
                   │
        Atualiza posição da bola
                   │
        Calcula trajetória futura
                   │
      ┌────────────┴────────────┐
      ▼                         ▼
Movement Engine          Perception System
      │                         │
Calcula interceptação     Atualiza World State
      │                         │
      └────────────┬────────────┘
                   ▼
              Utility AI
```

Isso significa que a bola é sempre a referência central da partida. Todos os outros sistemas reagem ao estado dela, e não o contrário. Essa inversão de responsabilidade simplifica a arquitetura, evita inconsistências e permite criar jogadas emergentes — como rebotes inesperados, desvios, erros de domínio e disputas por segundas bolas — sem escrever regras específicas para cada situação.

---

## 📌 Situação da documentação

Com este capítulo, **o núcleo ("core") da Match Engine está praticamente completo**.

A partir do **Capítulo 24**, entramos em sistemas de nível superior, como:

* **24 — Match Controller (Controlador da Partida)**
* **25 — Sistema de Arbitragem**
* **26 — Sistema de Faltas e Cartões**
* **27 — Sistema de Impedimento**
* **28 — Sistema de Bola Parada (escanteios, faltas, laterais, tiros de meta e pênaltis)**
* **29 — Sistema de Goleiros**
* **30 — Sistema de Eventos e Estatísticas**
* **31 — Sistema de Temporadas**
* **32 — Arquitetura de Software (classes, módulos e comunicação entre sistemas)**

Na minha visão, esses capítulos vão transformar a documentação de uma boa engine em uma documentação de nível profissional, pronta para implementação.

