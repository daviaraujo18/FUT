Perfeito. Agora chegamos ao sistema mais complexo de um simulador de futebol depois da Utility AI.

Até aqui tratamos todos os jogadores praticamente da mesma forma. O goleiro, porém, é completamente diferente: ele possui regras, atributos e tomadas de decisão exclusivas.

Na minha opinião, este capítulo é o que mais separa um simulador mediano de um simulador excelente.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 029

**Título:** Goalkeeper System (Sistema de Goleiros)

---

# 29.1 Objetivo

Este documento define todo o comportamento dos goleiros durante uma partida.

O Goalkeeper System controla:

* posicionamento;
* defesas;
* saídas do gol;
* interceptações;
* reposições;
* decisões com os pés;
* bolas aéreas;
* pênaltis;
* um contra um.

O goleiro utiliza a mesma Match Engine dos demais jogadores, porém possui regras específicas.

---

# 29.2 Filosofia

O goleiro não espera o chute acontecer.

Ele está constantemente:

* ajustando posicionamento;
* antecipando jogadas;
* lendo possibilidades;
* avaliando riscos.

A maior parte do trabalho do goleiro acontece **antes da finalização**.

---

# 29.3 Fluxo Geral

```text
Perception System

↓

Utility AI

↓

Escolha da ação

↓

Movement Engine

↓

Probability Engine

↓

Resultado
```

O goleiro não possui scripts.

Ele toma decisões exatamente como qualquer outro jogador.

---

# 29.4 Estados do Goleiro

```text
POSICIONANDO

↓

MARCANDO ESPAÇO

↓

PREPARADO

↓

SAINDO DO GOL

↓

DEFENDENDO

↓

SEGURANDO A BOLA

↓

REPONDO

↓

RETORNANDO
```

---

# 29.5 Posicionamento

O goleiro calcula continuamente:

* posição da bola;
* ângulo de chute;
* distância ao atacante;
* posição dos defensores.

Seu objetivo é reduzir o maior ângulo possível do gol.

---

# 29.6 Linha do Goleiro

Dependendo da situação, o goleiro define uma profundidade.

Exemplos:

Contra ataque.

↓

Sai mais da meta.

---

Cruzamento.

↓

Avança alguns metros.

---

Posse defensiva.

↓

Pode atuar como líbero.

---

# 29.7 Saídas do Gol

Antes de sair, o goleiro calcula um Score.

Exemplo.

```text
Interceptação

+

Distância

+

Velocidade da bola

+

Chance de chegar primeiro

+

Risco da jogada
```

Se o Score ultrapassar determinado limite:

↓

Sai do gol.

Caso contrário:

↓

Permanece posicionado.

---

# 29.8 Defesas

Uma finalização gera diversas possibilidades.

O goleiro decide entre:

* encaixar;
* espalmar;
* defender com os pés;
* bloquear o ângulo;
* permanecer.

A decisão depende do contexto.

---

# 29.9 Bolas Aéreas

Durante cruzamentos.

O goleiro avalia:

* altura da bola;
* velocidade;
* distância;
* quantidade de jogadores;
* chance de interceptação.

Possíveis ações.

* sair para segurar;
* sair para socar;
* permanecer na linha.

---

# 29.10 Um Contra Um

Em situações cara a cara.

A Utility AI calcula.

```text
Fechar ângulo

↓

Esperar

↓

Abafar

↓

Mergulhar
```

Cada decisão possui probabilidades diferentes.

---

# 29.11 Jogo com os Pés

O goleiro participa da construção.

Pode realizar:

* passe curto;
* passe médio;
* lançamento;
* inversão.

Tudo depende da visão tática.

---

# 29.12 Goleiro Líbero

Quando configurado.

O goleiro pode sair da área para:

* interceptar lançamentos;
* oferecer linha de passe;
* iniciar construção.

Essa característica depende da função tática atribuída.

---

# 29.13 Pênaltis

Antes da cobrança.

O goleiro escolhe:

* permanecer;
* cair à esquerda;
* cair à direita;
* esperar o chute.

A decisão considera:

* atributos;
* contexto;
* pequena aleatoriedade.

Não existe conhecimento prévio do cobrador.

---

# 29.14 Rebotes

Após defender.

O Goalkeeper System decide:

* segurar;
* espalmar;
* rebater.

A direção do rebote depende da força do chute, da técnica do goleiro e do Probability Engine.

---

# 29.15 Atributos Mais Importantes

Entre os atributos copiados do EA FC, destacam-se:

* GK Diving
* GK Handling
* GK Kicking
* GK Positioning
* GK Reflexes

Além disso, o goleiro utiliza atributos comuns como:

* Reactions
* Composure
* Vision
* Short Passing
* Long Passing

Isso permite goleiros modernos participando da construção.

---

# 29.16 Funções Táticas

Exemplos.

### Goalkeeper

* permanece próximo da linha.

---

### Sweeper Keeper

* joga adiantado;
* participa da saída de bola;
* intercepta lançamentos.

Cada visão tática pode alterar automaticamente essa função.

---

# 29.17 Integração

O Goalkeeper System comunica-se com:

* Utility AI;
* Movement Engine;
* Ball Engine;
* Probability Engine;
* Set Pieces System;
* Match Controller.

---

# 29.18 Regras Arquiteturais

* O goleiro utiliza a mesma Utility AI dos demais jogadores.
* Apenas funções e pesos são diferentes.
* Nunca existe animação obrigatória.
* Toda defesa é resultado de decisão + probabilidade.
* O goleiro pode atuar com os pés.

---

# 29.19 Eventos

```text
GK_POSITIONING

GK_SAVE

GK_CATCH

GK_PUNCH

GK_REBOUND

GK_DISTRIBUTION

GK_RUSH_OUT

GK_ONE_ON_ONE

GK_INTERCEPTION

GK_ERROR
```

---

# 29.20 Checklist de Implementação

## Estrutura

* [ ] Criar classe `GoalkeeperSystem`.
* [ ] Criar funções específicas do goleiro.
* [ ] Integrar com Utility AI.

## IA

* [ ] Posicionamento dinâmico.
* [ ] Saídas do gol.
* [ ] Um contra um.
* [ ] Cruzamentos.

## Defesas

* [ ] Encaixe.
* [ ] Espalma.
* [ ] Rebote.
* [ ] Defesa com os pés.

## Construção

* [ ] Passe curto.
* [ ] Passe longo.
* [ ] Goleiro líbero.

## Debug

* [ ] Mostrar posição ideal.
* [ ] Mostrar Score da decisão.
* [ ] Mostrar motivo da saída do gol.

---

# 29.21 Exemplo Completo

Situação:

Minuto **67**.

O ponta cruza para a área.

Fluxo:

```text
Ball Engine

↓

Trajetória aérea

↓

Goalkeeper System

↓

Calcula interceptação

↓

Score = 84

↓

Sai do gol

↓

Probability Engine

↓

GK Handling = 88

↓

Encaixa a bola

↓

Match Controller

↓

Posse confirmada

↓

Utility AI escolhe reposição
```

Se o Score fosse menor, o goleiro permaneceria na linha e deixaria a disputa para seus defensores.

---

# 29.22 Conclusão

O Goalkeeper System transforma o goleiro em um participante ativo da partida, e não apenas um "executor de defesas". Seu comportamento é guiado pela mesma inteligência dos demais jogadores, mas adaptado às exigências únicas da posição. Isso permite goleiros que saem jogando, antecipam lançamentos, fecham espaços e tomam decisões coerentes com a estratégia da equipe.

---

# 📌 Decisão arquitetural mais importante

Aqui está uma decisão que considero um dos maiores diferenciais do Fut Simulator.

**O goleiro não reage ao chute; ele reage à jogada inteira.**

Ou seja, desde o momento em que um atacante domina a bola, o goleiro já começa a recalcular sua posição.

```text
Atacante domina

↓

Perception System

↓

Goalkeeper Utility AI

↓

Reposicionamento

↓

Atacante prepara o chute

↓

Probability Engine

↓

Finalização

↓

Goalkeeper já está melhor posicionado

↓

Defesa
```

Isso reproduz o comportamento dos grandes goleiros do futebol real. Eles raramente fazem defesas espetaculares apenas por reflexo; na maioria das vezes, já estavam no lugar certo porque leram a jogada com antecedência. Essa abordagem valoriza atributos como **Positioning**, **Reactions** e **Composure**, tornando goleiros de elite realmente diferentes dos goleiros comuns, sem recorrer a bônus artificiais.

