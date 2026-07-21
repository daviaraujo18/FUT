Perfeito. Agora chegamos ao sistema que transforma todas as decisões em **resultados probabilísticos**.

Até aqui:

* a **Utility AI** decide **o que fazer**;
* agora precisamos definir **como o jogo calcula o resultado daquela ação**.

Na minha opinião, este é o segundo sistema mais importante da Match Engine, perdendo apenas para a Utility AI.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 021

**Título:** Probability Engine (Motor de Probabilidades)

---

# 21.1 Objetivo

Este documento define como todas as ações da Match Engine são resolvidas.

O Probability Engine é responsável por calcular o resultado de:

* passes;
* finalizações;
* dribles;
* interceptações;
* desarmes;
* disputas físicas;
* cruzamentos;
* lançamentos;
* cabeceios;
* defesas do goleiro.

Ele não decide qual ação será feita.

Ele apenas responde:

> **"Essa ação foi bem-sucedida?"**

---

# 21.2 Filosofia

O Fut Simulator nunca utiliza porcentagens fixas.

Não existe:

```text
Passe = 85%
```

Existe:

```text
Jogador

+

Contexto

+

Pressão

+

Atributos

+

Adversário

↓

Chance Final
```

Ou seja, a mesma ação pode ter probabilidades completamente diferentes dependendo do momento.

---

# 21.3 Fluxo Geral

```text
Utility AI

↓

Escolhe ação

↓

Probability Engine

↓

Coleta modificadores

↓

Calcula Chance Efetiva

↓

Realiza sorteio ponderado

↓

Resultado
```

---

# 21.4 Estrutura

Toda ação segue exatamente a mesma arquitetura.

```text
Ação

↓

Base Difficulty

↓

Attribute Resolver

↓

Context Modifiers

↓

Opponent Modifiers

↓

Random Variation

↓

Resultado
```

Isso faz com que toda a Match Engine seja consistente.

---

# 21.5 Base Difficulty

Cada ação possui uma dificuldade inicial.

Exemplo:

| Ação          | Dificuldade |
| ------------- | ----------: |
| Passe curto   | Muito baixa |
| Passe longo   |       Média |
| Cruzamento    |       Média |
| Drible        |       Média |
| Chute de fora |        Alta |
| Bicicleta     |  Muito alta |

Esses valores são totalmente configuráveis.

---

# 21.6 Attribute Resolver

O capítulo 16 fornece um Rating Efetivo.

Exemplo.

Passe.

↓

Short Passing

*

Vision

*

Balance

*

Composure

↓

Overall Effective Rating

Esse valor entra no cálculo.

---

# 21.7 Modificadores do Contexto

O contexto altera todas as probabilidades.

Exemplos.

Pressão adversária.

↓

Chance diminui.

---

Jogador cansado.

↓

Precisão reduz.

---

Campo molhado (futuro).

↓

Controle piora.

---

Minuto 90.

↓

Composure torna-se mais importante.

---

# 21.8 Modificadores do Adversário

A qualidade do oponente também influencia.

Exemplo.

Passe entre linhas.

↓

Volante com Interceptions 93.

↓

Chance reduzida.

---

Finalização.

↓

Goleiro excelente.

↓

Chance de defesa aumenta.

---

# 21.9 Aleatoriedade Controlada

Toda ação possui uma pequena variação.

Ela existe para impedir partidas repetitivas.

Nunca será suficiente para fazer:

Jogador 40

↓

Superar constantemente

↓

Jogador 95.

A qualidade continua predominando.

---

# 21.10 Distribuição

O sorteio não utiliza distribuição uniforme.

Utiliza uma distribuição ponderada, favorecendo resultados próximos ao desempenho esperado.

Isso reduz eventos absurdos.

---

# 21.11 Falha Parcial

Nem toda ação é:

* sucesso;
* fracasso.

Existem estados intermediários.

Exemplo.

Passe.

Pode resultar em:

* perfeito;
* bom;
* impreciso;
* interceptável;
* completamente errado.

---

Drible.

Pode resultar em:

* sucesso limpo;
* sucesso parcial;
* bola dividida;
* perda da posse.

---

Finalização.

Pode resultar em:

* gol;
* defesa;
* trave;
* bloqueio;
* para fora.

---

# 21.12 Cadeia de Eventos

Uma ação pode gerar outra automaticamente.

Exemplo.

```text
Finalização

↓

Defesa

↓

Rebote

↓

Bola dividida

↓

Novo duelo
```

Toda a Match Engine funciona dessa forma.

---

# 21.13 Consistência

O motor busca evitar extremos.

Exemplo.

Um atacante elite não ficará:

* cinco jogos sem acertar um passe simples.

Um zagueiro fraco não ganhará:

* todos os duelos contra Haaland.

Os resultados convergem naturalmente para a qualidade dos jogadores.

---

# 21.14 Integração

O Probability Engine recebe informações de:

* Attribute Resolver;
* Utility AI;
* Fatigue System;
* Perception System;
* Ball Engine;
* Tactical System.

---

# 21.15 Interface

Toda Action implementa algo semelhante.

```text
Action

↓

CalculateProbability()

↓

Resolve()
```

Assim, novas ações podem ser adicionadas facilmente.

---

# 21.16 Estatísticas

O sistema registra:

* probabilidade calculada;
* resultado obtido;
* modificadores utilizados;
* diferença entre expectativa e resultado;
* taxa real de sucesso.

Esses dados serão fundamentais para balanceamento.

---

# 21.17 Regras Arquiteturais

* Toda ação passa pelo Probability Engine.
* Nenhuma ação calcula probabilidades por conta própria.
* Toda probabilidade utiliza o Attribute Resolver.
* Toda resolução gera um evento.
* Todos os pesos são configuráveis.

---

# 21.18 Eventos

```text
PROBABILITY_START

ATTRIBUTES_RESOLVED

MODIFIERS_APPLIED

ROLL_EXECUTED

ACTION_SUCCESS

ACTION_PARTIAL

ACTION_FAILED

PROBABILITY_FINISHED
```

---

# 21.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `ProbabilityEngine`.
* [ ] Criar interface `IResolvableAction`.
* [ ] Implementar pipeline de resolução.

## Resolver

* [ ] Integrar Attribute Resolver.
* [ ] Aplicar modificadores de contexto.
* [ ] Aplicar modificadores do adversário.

## Aleatoriedade

* [ ] Implementar distribuição ponderada.
* [ ] Parametrizar nível de variabilidade.

## Estatísticas

* [ ] Registrar probabilidades.
* [ ] Registrar resultados.
* [ ] Exportar dados para debug.

## Debug

* [ ] Mostrar cálculo completo.
* [ ] Exibir modificadores.
* [ ] Exibir resultado do sorteio.

---

# 21.20 Exemplo Completo

Situação:

* Passe em profundidade.
* Vision: **91**
* Long Passing: **89**
* Composure: **87**
* Pressão moderada.
* Zagueiro adversário com **Interceptions 85**.

O Probability Engine calcula:

```text
Dificuldade Base

↓

Attribute Resolver

↓

Rating Efetivo = 88.6

↓

Pressão = -6%

↓

Interceptions adversário = -4%

↓

Chance Final = 78%

↓

Distribuição Ponderada

↓

Resultado:
Passe preciso nas costas da defesa
```

---

# 21.21 Conclusão

O Probability Engine é o responsável por transformar decisões em acontecimentos dentro da partida. Ele garante que o sucesso de cada ação dependa da qualidade dos jogadores, da situação do jogo e da oposição enfrentada, mantendo a imprevisibilidade do futebol sem comprometer a consistência da simulação.

---

# 📌 Decisão arquitetural importante

Eu faria uma mudança em relação à maioria dos simuladores: **o Probability Engine nunca retorna apenas "sucesso" ou "falha"**.

Em vez disso, ele retorna um **Outcome** (resultado) com diferentes níveis de qualidade.

Exemplo para um passe:

```text
PERFECT_PASS

↓

GOOD_PASS

↓

IMPERFECT_PASS

↓

INTERCEPTABLE_PASS

↓

FAILED_PASS
```

E para um chute:

```text
PERFECT_SHOT

↓

GOOD_SHOT

↓

BLOCKED_SHOT

↓

SAVED_SHOT

↓

OFF_TARGET
```

Isso torna a Match Engine muito mais rica, porque as ações deixam de ser binárias. Um passe imperfeito ainda pode chegar ao companheiro, mas obrigá-lo a dominar mal. Um chute bloqueado pode gerar um escanteio. Um desarme parcial pode resultar em uma bola dividida. Essa arquitetura cria sequências de jogo muito mais naturais e reduz a sensação de eventos "8 ou 80", aproximando a simulação do futebol real.

