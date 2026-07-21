Perfeito. Agora entramos em outro dos pilares da Match Engine.

Se o **Capítulo 10** define como a bola circula, o **Capítulo 11** define como as jogadas terminam.

Depois dos passes, a segunda ação mais importante do futebol é a **finalização**.

Mas eu não quero que seja apenas um cálculo de "Finishing". Quero que a IA tome decisões como um jogador real:

* Será que vale chutar?
* É melhor tocar?
* Chute colocado ou potência?
* Primeira ou dominar?
* Vale arriscar de longe?

Esse capítulo define exatamente isso.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 011

**Título:** Sistema de Finalização (Shooting System)

---

# 11.1 Objetivo

Este documento define como os jogadores avaliam oportunidades de gol, escolhem o tipo de finalização e executam o chute.

O Shooting System é responsável por transformar uma oportunidade ofensiva em uma tentativa de gol, considerando contexto, atributos, posicionamento e oposição defensiva.

---

# 11.2 Filosofia

No Fut Simulator, um chute não acontece simplesmente porque o jogador está perto do gol.

Antes de finalizar, a IA responde perguntas como:

* Existe ângulo suficiente?
* O goleiro está bem posicionado?
* Há um companheiro em melhor condição?
* Estou sob pressão?
* Vale a pena arriscar?

A finalização é sempre uma decisão estratégica.

---

# 11.3 Fluxo Geral

```text
Jogador em posse

↓

Perception System

↓

Avaliação da oportunidade

↓

Utility AI

↓

Escolha do tipo de finalização

↓

Probability Engine

↓

Ball Engine

↓

Resultado
```

---

# 11.4 Condições para Finalizar

Um chute só entra na lista de ações possíveis quando determinadas condições mínimas são atendidas.

Entre elas:

* distância razoável ao gol;
* ângulo mínimo;
* linha de chute parcialmente livre;
* posse estabilizada ou bola disputável.

Caso contrário, a IA tende a priorizar outras ações.

---

# 11.5 Avaliação da Oportunidade

Antes de decidir, a IA calcula um **Shot Opportunity Score**.

Critérios avaliados:

* distância ao gol;
* ângulo disponível;
* pressão defensiva;
* número de bloqueadores;
* posição do goleiro;
* função tática;
* visão tática;
* momento da partida.

Exemplo:

| Critério          | Valor |
| ----------------- | ----: |
| Distância         |   +20 |
| Ângulo            |   +18 |
| Pressão           |   -12 |
| Goleiro adiantado |   +15 |
| Bloqueadores      |   -10 |

Score Final: **31**

---

# 11.6 Tipos de Finalização

Toda finalização utiliza uma ação parametrizada.

Os principais parâmetros são:

### Chute Colocado

Características:

* menor potência;
* maior precisão;
* busca o canto.

---

### Chute Forte

Características:

* alta potência;
* menor precisão;
* difícil para o goleiro reagir.

---

### Finalização de Primeira

Características:

* sem domínio;
* muito rápida;
* precisão reduzida.

---

### Cabeceio

Características:

* disputa aérea;
* depende da qualidade do cruzamento e do posicionamento.

---

### Voleio

Características:

* executado com a bola no ar;
* alta dificuldade;
* potencial de grande recompensa.

---

### Toque por Cobertura

Características:

* utilizado quando o goleiro está adiantado;
* exige excelente percepção e técnica.

---

# 11.7 Escolha do Tipo de Chute

A Utility AI define qual finalização faz mais sentido.

Exemplo:

Pouco espaço.

↓

Chute de primeira.

---

Goleiro adiantado.

↓

Cobertura.

---

Muito ângulo.

↓

Chute colocado.

---

Pressão extrema.

↓

Chute forte para finalizar rapidamente.

---

# 11.8 Influência dos Atributos

Os principais atributos utilizados são:

### Técnicos

* Finishing
* Shot Power
* Long Shots
* Volleys
* Heading Accuracy
* Curve

### Mentais

* Composure
* Positioning
* Vision (para decidir entre chutar ou passar)

### Físicos

* Balance
* Agility

---

# 11.9 Influência do Goleiro

Toda finalização gera um duelo.

Atacante:

* Finishing
* Shot Power
* Composure

vs

Goleiro:

* Reflexes
* Positioning
* Diving
* Handling
* Reach (caso seja incluído futuramente)

O resultado altera significativamente a chance de gol.

---

# 11.10 Influência da Pressão

Quanto maior a pressão defensiva:

* menor precisão;
* menor tempo para decidir;
* maior chance de bloqueio.

Pressão não impede o chute, apenas reduz sua qualidade.

---

# 11.11 Influência da Função Tática

Exemplos:

### Inside Forward

Maior tendência a:

* cortar para dentro;
* finalizar colocado.

---

### Advanced Forward

Maior tendência a:

* finalizar rapidamente;
* atacar profundidade.

---

### False 9

Maior tendência a:

* procurar assistência antes do chute.

---

# 11.12 Influência da Visão Tática

### Tiki-Taka

A IA procura mais um passe antes da finalização.

---

### Wing Play

Mais finalizações após cruzamentos.

---

### Counter Attack

Mais chutes em velocidade.

---

### Long Ball

Mais finalizações de primeira.

---

# 11.13 Bloqueios

Antes da bola chegar ao gol, defensores podem:

* bloquear o chute;
* desviar parcialmente;
* alterar a trajetória.

Cada bloqueio gera uma nova resolução na Ball Engine.

---

# 11.14 Resultado da Finalização

Após a execução, o resultado pode ser:

* Gol
* Defesa
* Trave
* Travessão
* Bloqueio
* Tiro de meta
* Escanteio
* Rebote

Cada resultado gera um evento específico.

---

# 11.15 Estatísticas

O sistema registra:

* finalizações;
* finalizações no alvo;
* gols;
* xG (versão futura);
* chutes bloqueados;
* chutes para fora;
* cabeceios;
* voleios.

Essas estatísticas alimentam a tela da partida e da temporada.

---

# 11.16 Integração

O Shooting System utiliza:

* Utility AI;
* Probability Engine;
* Ball Engine;
* Movement Engine;
* Sistema de Eventos.

---

# 11.17 Regras Arquiteturais

* Nenhuma finalização ignora o contexto.
* O goleiro sempre participa da resolução.
* Todo chute gera um evento.
* A escolha do tipo de chute é separada da execução.
* A execução é separada do resultado.

---

# 11.18 Eventos

O sistema pode gerar:

```text
SHOT_START

SHOT_ON_TARGET

SHOT_OFF_TARGET

SHOT_BLOCKED

SAVE

POST_HIT

GOAL

CORNER

GOAL_KICK

REBOUND
```

---

# 11.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `ShotAction`.
* [ ] Definir parâmetros do chute.

## IA

* [ ] Calcular Shot Opportunity Score.
* [ ] Escolher tipo de finalização.
* [ ] Escolher alvo do chute.

## Resolução

* [ ] Integrar com Probability Engine.
* [ ] Integrar com Ball Engine.
* [ ] Implementar duelo atacante × goleiro.
* [ ] Implementar bloqueios defensivos.

## Estatísticas

* [ ] Registrar finalizações.
* [ ] Registrar gols.
* [ ] Registrar aproveitamento.
* [ ] Preparar suporte para xG.

## Debug

* [ ] Exibir Shot Opportunity Score.
* [ ] Registrar motivo da escolha.
* [ ] Registrar cálculo da chance de gol.

---

# 11.20 Conclusão

O Shooting System representa o momento de maior impacto ofensivo da Match Engine. Ele transforma uma oportunidade criada ao longo da jogada em uma tentativa concreta de marcar, equilibrando atributos técnicos, inteligência tática, posicionamento e qualidade defensiva.

---

# 📌 Decisão arquitetural importante

Em vez de calcular diretamente uma **"chance de gol"**, cada finalização deve seguir uma sequência de microeventos:

```text
Decisão de chutar
        ↓
Escolha do alvo (canto esquerdo, centro, canto direito)
        ↓
Qualidade da execução (atributos do atacante)
        ↓
Possibilidade de bloqueio
        ↓
Reação do goleiro
        ↓
Trajetória final da bola
        ↓
Resultado (gol, defesa, trave, rebote ou tiro de meta)
```

Essa abordagem produz resultados muito mais naturais. Um chute forte no canto pode virar um rebote se o goleiro espalmar, um desvio pode transformar uma bola para fora em escanteio, ou um bloqueio pode gerar um contra-ataque. Em vez de um único sorteio de "gol ou não", a partida passa a ser construída por uma sequência lógica de eventos, tornando a Match Engine mais rica, explicável e compatível com a filosofia do Fut Simulator.

