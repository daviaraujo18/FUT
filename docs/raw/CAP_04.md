Achei que chegamos no ponto mais importante da documentação.

O **Capítulo 004** vai ser o cérebro inteiro do Fut Simulator.

Na minha opinião, esse capítulo não deve ser um capítulo comum. Ele deve ser praticamente um "livro" dentro da GDS, porque absolutamente tudo depende dele.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)
**Documento:** Capítulo 004
**Título:** Utility AI — Sistema de Tomada de Decisão

---

# 4.1 Objetivo

Este documento define como todos os jogadores do Fut Simulator tomam decisões durante uma partida.

A Utility AI é responsável por transformar o estado atual do jogo em ações inteligentes, coerentes e contextualizadas.

Ela substitui completamente sistemas baseados em scripts ou árvores de decisão fixas.

Cada decisão será consequência da interação entre:

* atributos do jogador;
* função tática;
* visão tática da equipe;
* contexto da partida;
* probabilidades controladas.

---

# 4.2 Filosofia

O objetivo da IA não é escolher a ação "correta".

O objetivo é escolher a ação que **faz mais sentido naquele instante**.

Isso significa que um jogador pode errar.

Pode assumir riscos.

Pode tomar decisões conservadoras.

Pode mudar completamente seu comportamento dependendo do contexto.

Nenhuma ação será pré-programada.

---

# 4.3 O Ciclo de Decisão

Todo Tick segue exatamente o mesmo fluxo.

```text
Percepção

↓

Construção do Contexto

↓

Geração das Ações Possíveis

↓

Cálculo do Utility Score

↓

Escolha da Melhor Ação

↓

Sistema de Probabilidades

↓

Execução

↓

Evento

↓

Próximo Tick
```

---

# 4.4 Percepção

Antes de pensar, o jogador precisa perceber o ambiente.

Ele coleta informações do World State.

Entre elas:

## Bola

* posição;
* velocidade;
* direção;
* dono.

## Companheiros

* distância;
* velocidade;
* função;
* espaço livre.

## Adversários

* distância;
* velocidade;
* direção;
* pressão.

## Campo

* zona;
* corredor;
* distância ao gol;
* linha defensiva;
* linha ofensiva;
* linhas de passe.

## Partida

* minuto;
* placar;
* competição;
* tempo restante.

---

# 4.5 Construção do Contexto

A percepção é convertida em um contexto estruturado.

Exemplo.

```yaml
Context

Possui bola: Sim

Pressionado: Não

Companheiro livre: Sim

Distância ao gol: 23 m

Espaço para condução: Grande

Linha de passe: Livre

Placar: Empate

Minuto: 81
```

Todo cálculo posterior utiliza esse contexto.

---

# 4.6 Geração das Ações

O jogador nunca avalia todas as ações do futebol.

Primeiro ele monta uma lista válida.

Exemplo.

Um zagueiro dificilmente poderá:

* finalizar;
* cruzar.

Já um goleiro não poderá:

* disputar um cabeceio ofensivo.

Exemplo para um meia com a bola:

* Passe curto
* Passe longo
* Bola enfiada
* Condução
* Drible
* Chute
* Proteção
* Virada de jogo

Somente essas ações entram na avaliação.

---

# 4.7 Utility Score

Cada ação recebe uma nota entre **0 e 100**.

Quanto maior a nota, maior a tendência da IA em escolhê-la.

Essa nota nunca é fixa.

Ela muda a cada Tick.

---

## Estrutura Geral

```text
Utility Score

=

Base

+

Função Tática

+

Visão Tática

+

Contexto

+

Atributos

+

Aleatoriedade Controlada
```

---

# 4.8 Base Score

Toda ação começa com um valor inicial.

Exemplo:

| Ação        | Base |
| ----------- | ---: |
| Passe curto |   40 |
| Passe longo |   20 |
| Condução    |   35 |
| Drible      |   25 |
| Cruzamento  |   15 |
| Finalização |   10 |

Esse valor serve apenas como ponto de partida.

---

# 4.9 Influência da Função Tática

A função tática modifica a prioridade das ações.

Exemplo:

**Inside Forward**

| Ação        | Bônus |
| ----------- | ----: |
| Finalização |   +18 |
| Drible      |   +15 |
| Condução    |   +12 |
| Cruzamento  |    -8 |

---

**Wide Playmaker**

| Ação         | Bônus |
| ------------ | ----: |
| Cruzamento   |   +18 |
| Passe        |   +15 |
| Bola enfiada |   +10 |
| Finalização  |   -10 |

A função nunca obriga uma ação.

Ela apenas altera pesos.

---

# 4.10 Influência da Visão Tática

A visão tática modifica o comportamento coletivo.

Exemplo:

**Tiki-Taka**

* Passe curto +20
* Passe longo -8
* Chute de longe -12

---

**Contra-Ataque**

* Lançamento +15
* Bola enfiada +18
* Passe lateral -10

---

**Wing Play**

* Cruzamento +20
* Inversão de jogo +12

---

# 4.11 Influência do Contexto

O contexto é o maior modificador do Utility Score.

Exemplo:

O ponta recebe a bola.

* sem marcação;
* corredor aberto;
* velocidade alta.

Resultado:

Condução recebe grande bônus.

Agora outro cenário:

* três marcadores;
* pouco espaço;
* volante livre atrás.

Resultado:

Passe curto recebe bônus.

---

# 4.12 Influência dos Atributos

Os atributos atuam em duas etapas:

## Tomada de decisão

Exemplo:

Vision alta aumenta a tendência de perceber passes difíceis.

Aggression aumenta a tendência de disputar bolas.

Positioning melhora decisões sem bola.

Composure reduz decisões precipitadas.

---

## Execução

Depois da escolha, outros atributos determinam a qualidade da ação.

Exemplo:

Short Passing.

Long Passing.

Crossing.

Finishing.

Dribbling.

---

# 4.13 Influência do Momento do Jogo

O mesmo jogador pode agir de maneira diferente dependendo do placar.

Exemplo.

88 minutos.

Vencendo.

↓

Maior tendência:

* proteger posse;
* passe curto;
* menos dribles.

Agora:

88 minutos.

Perdendo.

↓

Maior tendência:

* acelerar jogo;
* lançamento;
* cruzamentos;
* finalizações.

---

# 4.14 Aleatoriedade Controlada

Nenhum jogador toma exatamente a mesma decisão em situações semelhantes.

Após o cálculo do Utility Score é aplicada uma pequena variação probabilística.

Essa variação nunca deve ser suficiente para gerar decisões absurdas.

Ela serve apenas para evitar repetição.

---

# 4.15 Escolha da Ação

Depois do cálculo:

```text
Passe
82

Drible
79

Finalização
41

Condução
76
```

A IA normalmente escolhe o Passe.

Mas, em alguns casos, Condução ou Drible também podem ser selecionados.

---

# 4.16 Sistema de Probabilidades

Escolher uma ação não significa sucesso.

Depois da decisão:

```text
Escolha

↓

Chance de sucesso

↓

Resultado

↓

Evento
```

Exemplo:

Passe.

↓

89%

↓

Erro.

↓

Interceptação.

---

# 4.17 Explicabilidade

Toda decisão deve ser registrada durante o desenvolvimento.

Exemplo:

```text
Jogador

CAM

Escolheu

Bola Enfiada

Motivos

+ Vision alta

+ Passes altos

+ Atacante atacando profundidade

+ Defesa desorganizada

- Distância elevada

Score final

87
```

---

# 4.18 Restrições

A IA nunca poderá:

* ignorar o contexto;
* ignorar atributos;
* ignorar função tática;
* ignorar visão tática.

Também nunca poderá:

* favorecer jogador humano;
* favorecer IA;
* criar roteiros.

---

# 4.19 Fluxo Completo

```text
World State

↓

Percepção

↓

Contexto

↓

Ações disponíveis

↓

Utility Score

↓

Escolha

↓

Sistema de Probabilidades

↓

Execução

↓

Evento

↓

Novo World State
```

---

# 4.20 Regras Arquiteturais

* Toda decisão nasce do Utility Score.
* Nenhuma ação é roteirizada.
* Toda ação possui risco.
* Toda ação deve ser justificável.
* O contexto sempre possui prioridade.
* Funções Táticas alteram tendências.
* Visões Táticas alteram o comportamento coletivo.
* Atributos influenciam decisão e execução.
* O sistema deve ser determinístico quando utilizada a mesma seed.

---

# 4.21 Checklist de Implementação

## Núcleo da IA

* [ ] Criar sistema de percepção.
* [ ] Criar construtor de contexto.
* [ ] Criar gerador de ações disponíveis.

## Utility Score

* [ ] Implementar Base Score.
* [ ] Implementar modificadores por função tática.
* [ ] Implementar modificadores por visão tática.
* [ ] Implementar modificadores por contexto.
* [ ] Implementar modificadores por atributos.
* [ ] Implementar aleatoriedade controlada.

## Execução

* [ ] Integrar Sistema de Probabilidades.
* [ ] Registrar eventos.
* [ ] Registrar logs de debug.

---

# 4.22 Conclusão

A Utility AI é o coração cognitivo do Fut Simulator. Ela garante que cada decisão em campo seja resultado da combinação entre contexto, tática e qualidade técnica dos jogadores, produzindo partidas variadas, explicáveis e sem qualquer tipo de script.

---

## 📌 Antes de irmos para o Capítulo 005

Eu faria uma mudança importante na nossa GDS.

Até agora estamos falando de **como a IA decide**.

Mas ainda não definimos **o que ela pode perceber**.

Na minha visão, o próximo capítulo não deveria ser "Sistema de Probabilidades". Deveria ser:

> **Capítulo 005 — Sistema de Percepção (Perception System)**

Porque, assim como um jogador real não enxerga o campo inteiro com a mesma clareza, nossa IA também não deveria "saber tudo" instantaneamente. Esse capítulo definiria exatamente quais informações cada jogador consegue obter em cada Tick, abrindo espaço para comportamentos ainda mais naturais e inteligentes. Acho que essa pequena mudança deixaria a arquitetura da Match Engine mais sólida e mais próxima do futebol real.

