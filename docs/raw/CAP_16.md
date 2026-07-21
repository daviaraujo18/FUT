Perfeito. Agora chegamos em um dos capítulos mais importantes de toda a Match Engine.

Até aqui nós definimos:

* como atacar;
* como defender;
* como recuperar a bola.

Agora precisamos definir **o que faz um jogador ser melhor que outro**.

Na minha opinião, este será o **maior capítulo da documentação inteira**. Ele vai definir como os **40+ atributos do EA FC** influenciam absolutamente tudo na engine.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 016

**Título:** Sistema de Atributos (Player Attributes System)

---

# 16.1 Objetivo

Este documento define como os atributos individuais influenciam todas as decisões e execuções da Match Engine.

No Fut Simulator, os atributos **não representam apenas qualidade técnica**, mas modificam:

* tomada de decisão;
* probabilidade de sucesso;
* velocidade de execução;
* comportamento tático;
* consistência durante a partida.

Nenhuma ação ignora os atributos do jogador.

---

# 16.2 Filosofia

O Fut Simulator **não terá habilidades exclusivas por jogador**.

Não existirão regras como:

> "Vini Jr. sempre dribla."

ou

> "Rodri sempre lança."

Em vez disso, os comportamentos emergem da combinação de:

* atributos;
* função tática;
* visão tática;
* contexto da partida;
* Utility AI.

Isso significa que qualquer jogador pode apresentar um estilo semelhante ao de outro caso possua atributos equivalentes.

---

# 16.3 Estrutura Geral

Os atributos são divididos em seis grupos.

```text
PACE

↓

SHOOTING

↓

PASSING

↓

DRIBBLING

↓

DEFENDING

↓

PHYSICAL
```

Cada grupo contém atributos específicos.

---

# 16.4 Atributos de Pace

### Acceleration

Define a rapidez para atingir a velocidade máxima.

Influencia:

* arrancadas;
* recuperação defensiva;
* ataques em profundidade;
* pressão.

---

### Sprint Speed

Define a velocidade máxima sustentada.

Influencia:

* contra-ataques;
* perseguições;
* corridas sem bola.

---

# 16.5 Atributos de Shooting

### Finishing

Precisão em finalizações próximas.

---

### Shot Power

Velocidade da bola após o chute.

---

### Long Shots

Qualidade das finalizações de longa distância.

---

### Volleys

Precisão em bolas aéreas.

---

### Penalties

Execução em cobranças de pênalti.

---

# 16.6 Atributos de Passing

### Vision

Capacidade de perceber opções de passe.

Aumenta o número de alternativas avaliadas pela Utility AI.

---

### Crossing

Precisão em cruzamentos.

---

### FK Accuracy

Cobranças de falta.

---

### Short Passing

Precisão em passes curtos.

---

### Long Passing

Precisão em lançamentos.

---

### Curve

Curvatura aplicada na bola.

---

# 16.7 Atributos de Dribbling

### Agility

Velocidade de mudança de direção.

---

### Balance

Estabilidade corporal.

---

### Reactions

Velocidade para responder aos eventos.

Afeta praticamente toda a Match Engine.

---

### Ball Control

Qualidade do domínio.

---

### Dribbling

Eficiência em superar marcadores.

---

### Composure

Capacidade de manter a qualidade sob pressão.

---

# 16.8 Atributos Defensivos

### Interceptions

Leitura das linhas de passe.

---

### Heading Accuracy

Precisão em cabeceios ofensivos e defensivos.

---

### Defensive Awareness

Posicionamento defensivo.

---

### Standing Tackle

Qualidade do bote.

---

### Sliding Tackle

Qualidade do carrinho.

---

# 16.9 Atributos Físicos

### Jumping

Altura efetiva em disputas aéreas.

---

### Stamina

Capacidade de manter desempenho durante o jogo.

---

### Strength

Disputas físicas.

---

### Aggression

Intensidade das ações defensivas.

Não representa violência.

Representa disposição para disputar bolas.

---

# 16.10 Atributos do Goleiro

Separados dos jogadores de linha.

* Diving
* Handling
* Kicking
* Reflexes
* Positioning

No futuro poderá existir:

* Reach
* One on Ones
* Sweeper Ability

---

# 16.11 Peso dos Atributos

Cada ação possui pesos diferentes.

Exemplo:

Passe curto

| Atributo      | Peso |
| ------------- | ---: |
| Short Passing |  45% |
| Vision        |  20% |
| Composure     |  15% |
| Balance       |  10% |
| Reactions     |  10% |

---

Drible

| Atributo     | Peso |
| ------------ | ---: |
| Dribbling    |  35% |
| Agility      |  20% |
| Ball Control |  20% |
| Balance      |  15% |
| Acceleration |  10% |

---

Esses pesos serão utilizados pelo Probability Engine.

---

# 16.12 Influência na Utility AI

Os atributos não apenas alteram a execução.

Eles também alteram a decisão.

Exemplo.

Dois pontas recebem exatamente a mesma situação.

Jogador A

* Dribbling 94

↓

Drible recebe Score 91.

---

Jogador B

* Dribbling 71

↓

Passe recebe Score 87.

---

A IA naturalmente produzirá comportamentos diferentes.

---

# 16.13 Influência do Contexto

Os atributos nunca atuam isoladamente.

Exemplo.

Jogador:

Sprint Speed 96.

↓

Stamina baixa.

↓

Velocidade efetiva reduzida.

---

Outro exemplo.

Finishing 90.

↓

Sob forte pressão.

↓

Precisão reduzida.

---

# 16.14 Escala dos Atributos

Todos os atributos utilizam escala:

```text
1 → 99
```

Faixas de interpretação:

| Valor | Classificação |
| ----- | ------------- |
| 1–29  | Muito Fraco   |
| 30–49 | Fraco         |
| 50–69 | Médio         |
| 70–79 | Bom           |
| 80–89 | Excelente     |
| 90–94 | Elite         |
| 95–99 | Excepcional   |

A Match Engine utiliza os valores absolutos, não apenas as faixas.

---

# 16.15 Overall (OVR)

O Overall **não influencia diretamente a partida**.

Ele será utilizado apenas para:

* Draft;
* Interface;
* Balanceamento de elencos.

Durante a simulação, apenas os atributos individuais são considerados.

---

# 16.16 Evolução Futura

A arquitetura permitirá adicionar novos atributos sem alterar a engine.

Exemplos:

* Weak Foot
* Skill Moves
* Consistency
* Leadership
* Injury Resistance

Cada novo atributo apenas entra nas fórmulas das ações relevantes.

---

# 16.17 Integração

O Sistema de Atributos é utilizado por:

* Utility AI;
* Probability Engine;
* Movement Engine;
* Ball Engine;
* Passing System;
* Shooting System;
* Dribbling System;
* Marking System;
* Pressing System;
* Interception System.

Praticamente toda a Match Engine depende dele.

---

# 16.18 Regras Arquiteturais

* Nenhuma ação ignora atributos.
* OVR nunca substitui atributos.
* Atributos alteram decisões e execuções.
* Todos os pesos são configuráveis.
* Novos atributos podem ser adicionados sem modificar a arquitetura principal.

---

# 16.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `PlayerAttributes`.
* [ ] Separar atributos por categoria.
* [ ] Criar sistema de pesos configuráveis.

## IA

* [ ] Integrar atributos ao cálculo da Utility AI.
* [ ] Permitir que atributos influenciem decisões.

## Execução

* [ ] Integrar atributos ao Probability Engine.
* [ ] Aplicar modificadores de contexto.

## Dados

* [ ] Importar todos os atributos das cartas do EA FC.
* [ ] Validar intervalos (1–99).

## Debug

* [ ] Exibir atributos considerados em cada ação.
* [ ] Exibir pesos aplicados.
* [ ] Registrar modificadores de contexto.

---

# 16.20 Conclusão

O Sistema de Atributos é o núcleo da identidade dos jogadores no Fut Simulator. Em vez de depender de comportamentos fixos ou habilidades exclusivas, toda a variedade emerge da interação entre atributos, funções táticas, visões táticas e contexto da partida. Isso garante escalabilidade, facilita a manutenção da engine e permite incorporar novos jogadores e novos atributos sem alterar a lógica principal.

---

# 📌 Decisão arquitetural importante (a maior do projeto)

Aqui eu faria uma mudança em relação ao EA FC.

**Os atributos nunca serão usados diretamente pelas ações.**

Em vez disso, toda ação consultará um **Attribute Resolver**.

Exemplo:

```text
ShotAction
      │
      ▼
Attribute Resolver
      │
      ▼
Finishing
Shot Power
Composure
Balance
Vision
Contexto
Fadiga
Função Tática
      │
      ▼
Effective Shooting Rating = 87.3
```

Assim, a ação (`ShotAction`) nunca precisa saber quais atributos existem. Se amanhã você adicionar **Weak Foot**, **Consistency**, **Leadership** ou qualquer outro atributo, basta atualizar o `Attribute Resolver`, sem modificar nenhuma outra parte da Match Engine.

## 📌 Minha única sugestão de reorganização

Na verdade, eu **mudaria a ordem dos capítulos** daqui para frente. Este capítulo deveria se chamar **Capítulo 017**, e antes dele entraria um capítulo sobre **Sistema de Disputa Física e Duelos Aéreos**.

Isso porque a disputa física (ombro a ombro, bolas divididas, impulsão, cabeceios ofensivos e defensivos) é uma mecânica própria do jogo. Depois dela, faz mais sentido apresentar o Sistema de Atributos completo, mostrando como cada atributo alimenta todas as mecânicas já documentadas.

Essa pequena mudança deixa a documentação mais lógica e facilita a implementação incremental da Match Engine.

