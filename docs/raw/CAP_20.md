Perfeito. A partir daqui entramos no **cérebro da Match Engine**.

Na minha opinião, este é **o capítulo mais importante de toda a documentação**.

Tudo o que documentamos até agora (passes, chutes, dribles, marcação, pressão, percepção...) serve apenas para responder uma pergunta:

> **"O que o jogador vai fazer agora?"**

A resposta está neste capítulo.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 020

**Título:** Utility AI - Sistema de Tomada de Decisão

---

# 20.1 Objetivo

Este documento define como cada jogador escolhe sua próxima ação durante a partida.

O sistema de Utility AI é responsável por:

* analisar o contexto da jogada;
* calcular todas as ações possíveis;
* atribuir uma pontuação para cada ação;
* selecionar a ação mais vantajosa naquele instante.

Nenhuma ação da Match Engine será escolhida por scripts fixos.

---

# 20.2 Filosofia

No Fut Simulator, jogadores **não seguem roteiros**.

Eles avaliam continuamente:

* situação da partida;
* posição da bola;
* companheiros;
* adversários;
* atributos;
* função tática;
* visão tática;
* fadiga;
* percepção.

Cada decisão emerge desses fatores.

---

# 20.3 Fluxo Geral

```text
Tick da Match Engine

↓

Atualizar World State

↓

Atualizar Perception

↓

Gerar ações possíveis

↓

Calcular Utility Score

↓

Escolher melhor ação

↓

Executar ação

↓

Atualizar estado do jogo
```

---

# 20.4 Geração das Ações

Nem todas as ações estão disponíveis.

Exemplo:

Centroavante com a bola.

Ações possíveis:

```text
Passe

↓

Drible

↓

Condução

↓

Finalização

↓

Proteção da bola
```

Ele nunca avaliará ações impossíveis, como um cruzamento se estiver no centro da área.

---

# 20.5 Utility Score

Cada ação recebe uma pontuação.

Exemplo:

| Ação        | Score |
| ----------- | ----: |
| Passe       |    87 |
| Finalização |    81 |
| Drible      |    69 |
| Condução    |    55 |

A maior pontuação tende a vencer.

---

# 20.6 Estrutura do Score

Cada ação calcula:

```text
Base Score

+

Atributos

+

Função Tática

+

Visão Tática

+

Contexto

+

Percepção

+

Fadiga

=

Utility Score Final
```

Todos os modificadores são configuráveis.

---

# 20.7 Contexto

O contexto influencia fortemente a decisão.

Exemplo:

Minuto 12.

Empate.

↓

Menor urgência.

---

Minuto 89.

Perdendo.

↓

Aumenta ações ofensivas.

---

Últimos minutos vencendo.

↓

Aumenta retenção da posse.

---

# 20.8 Influência da Função Tática

Exemplo.

Inside Forward

```text
Drible +20%

Condução +15%

Finalização +10%

Passe -5%
```

---

Wide Playmaker

```text
Passe +20%

Cruzamento +20%

Drible +5%

Finalização -10%
```

A função nunca obriga uma ação.

Ela apenas altera prioridades.

---

# 20.9 Influência da Visão Tática

Exemplo.

Tiki-Taka

```text
Passe Curto +20%

Condução -10%

Finalização Longa -15%
```

---

Counter Attack

```text
Passe em Profundidade +25%

Condução Vertical +15%

Drible +10%
```

---

Wing Play

```text
Cruzamentos +25%

Mudança de corredor +20%
```

---

# 20.10 Influência dos Atributos

Os atributos modificam tanto:

* a chance de sucesso;
* quanto a vontade de executar.

Exemplo:

Dribbling 95.

↓

Drible Score aumenta.

---

Vision 95.

↓

Passe Score aumenta.

---

Finishing 94.

↓

Finalização recebe prioridade em boas posições.

---

# 20.11 Influência da Percepção

A IA só avalia o que o jogador conhece.

Exemplo.

Existe um companheiro livre.

↓

Se não foi percebido,

↓

o Passe Score sequer é calculado para essa opção.

---

# 20.12 Influência da Fadiga

Jogadores cansados reduzem naturalmente ações de alto risco.

Exemplo:

Sprint.

↓

Score reduzido.

---

Drible.

↓

Score reduzido.

---

Passe curto.

↓

Score elevado.

---

# 20.13 Aleatoriedade Controlada

Para evitar partidas repetitivas.

Exemplo:

```text
Passe = 88

Drible = 86
```

A IA pode escolher o drible ocasionalmente.

Essa variação é pequena e respeita a diferença entre os scores.

---

# 20.14 Frequência de Decisão

A Utility AI recalcula continuamente.

Exemplo:

```text
Percepção

↓

Utility AI

↓

Movimento

↓

Novo Tick

↓

Nova decisão
```

Isso permite mudanças de ideia durante uma jogada.

---

# 20.15 Cancelamento de Ações

Uma ação pode ser interrompida.

Exemplo.

Jogador prepara um passe.

↓

Um adversário fecha a linha.

↓

Utility AI recalcula.

↓

Escolhe condução.

Isso evita comportamentos "travados".

---

# 20.16 Hierarquia das Decisões

```text
World State

↓

Perception

↓

Gerador de Ações

↓

Utility Score

↓

Escolha

↓

Execução

↓

Novo Estado
```

Essa hierarquia será utilizada por toda a Match Engine.

---

# 20.17 Integração

A Utility AI conversa com:

* Perception System;
* Attribute Resolver;
* Movement Engine;
* Ball Engine;
* Passing System;
* Shooting System;
* Dribbling System;
* Marking System;
* Pressing System;
* Fatigue System;
* Tactical System.

É o principal orquestrador da inteligência dos jogadores.

---

# 20.18 Regras Arquiteturais

* Nenhuma ação é escolhida por scripts fixos.
* Toda decisão utiliza Utility Score.
* O maior score não vence obrigatoriamente, mas possui maior probabilidade de ser escolhido.
* A IA pode cancelar ações antes da execução.
* Todas as fórmulas devem ser parametrizáveis.

---

# 20.19 Eventos

```text
DECISION_START

ACTION_GENERATED

UTILITY_SCORE_CALCULATED

ACTION_SELECTED

ACTION_CANCELLED

ACTION_EXECUTED

DECISION_FINISHED
```

---

# 20.20 Checklist de Implementação

## Estrutura

* [ ] Criar classe `UtilityAI`.
* [ ] Criar interface `IAction`.
* [ ] Criar sistema de pontuação configurável.

## IA

* [ ] Gerar ações válidas.
* [ ] Calcular Utility Score.
* [ ] Selecionar ação.

## Integração

* [ ] Conectar ao Perception System.
* [ ] Conectar ao Attribute Resolver.
* [ ] Conectar ao Movement Engine.

## Balanceamento

* [ ] Parametrizar pesos por ação.
* [ ] Ajustar influência da função tática.
* [ ] Ajustar influência da visão tática.

## Debug

* [ ] Exibir todas as ações avaliadas.
* [ ] Mostrar Utility Score de cada ação.
* [ ] Destacar a ação escolhida.
* [ ] Registrar motivos da decisão.

---

# 20.21 Exemplo completo

Situação:

* Minuto 82.
* Placar: 1 x 1.
* Ponta esquerdo recebe a bola.
* Função: **Inside Forward**.
* Visão tática: **Counter Attack**.
* Dribbling: **91**.
* Vision: **75**.
* Finishing: **86**.
* Há um lateral adversário à frente e um companheiro infiltrando.

A Utility AI calcula:

| Ação                  | Utility Score |
| --------------------- | ------------: |
| Drible para dentro    |            91 |
| Passe em profundidade |            85 |
| Condução pela lateral |            73 |
| Cruzamento            |            58 |
| Finalização de longe  |            41 |

O jogador escolhe **driblar para dentro**, pois essa ação combina seus atributos, sua função tática, o estilo coletivo da equipe e o contexto da jogada.

---

# 20.22 Conclusão

A Utility AI é o núcleo da inteligência do Fut Simulator. Todos os sistemas documentados anteriormente existem para fornecer informações que alimentam suas decisões. Em vez de scripts rígidos, cada jogador avalia continuamente o ambiente, calcula alternativas e escolhe a ação mais vantajosa de acordo com seus atributos, função tática, visão de jogo e momento da partida. Isso cria partidas variadas, escaláveis e com comportamentos emergentes.

---

# 📌 Decisão arquitetural mais importante do projeto

Eu faria uma separação rigorosa entre **decidir** e **executar**.

```text
Utility AI
        │
        ▼
"Quero fazer um passe"

        │
        ▼

Passing System
        │
        ▼
"Consigo executar esse passe?"

        │
        ▼

Probability Engine
        │
        ▼

Resultado
```

Essa separação é fundamental porque evita que a IA "trapaceie". Um jogador pode tomar a decisão correta (tentar um passe em profundidade), mas ainda assim errar a execução por causa dos seus atributos, da pressão adversária ou do contexto.

Essa arquitetura torna a Match Engine muito mais modular, facilita testes unitários e permite evoluir cada sistema independentemente, sem criar dependências complexas entre decisão e execução. Na minha visão, essa é a base que permitirá ao Fut Simulator crescer de forma consistente ao longo dos anos.

