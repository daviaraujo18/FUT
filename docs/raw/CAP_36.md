Perfeito. A essa altura, toda a arquitetura da partida está praticamente pronta. O próximo passo lógico é definir **como o usuário acompanha a simulação**.

Você já decidiu que existirão dois modos:

* **Modo 2D**
* **Modo Texto (somente eventos)**

Este capítulo define exatamente isso.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 036

**Título:** Match Visualization System (Sistema de Visualização da Partida)

---

# 36.1 Objetivo

Este documento define como a partida é apresentada ao usuário.

O Match Visualization System é responsável apenas pela exibição da simulação.

Ele nunca altera o resultado da partida.

O sistema oferece dois modos de visualização:

* Modo 2D
* Modo Texto

Ambos utilizam exatamente a mesma Match Engine.

---

# 36.2 Filosofia

A simulação acontece independentemente da interface.

O sistema apenas lê os dados produzidos pela Match Engine.

```text
Match Engine

↓

Game State

↓

Visualization System

↓

Modo 2D
      ou
Modo Texto
```

A visualização nunca interfere na IA.

---

# 36.3 Modos Disponíveis

## Modo 2D

Representação simplificada da partida.

Exibe:

* jogadores;
* bola;
* campo;
* movimentação;
* placar;
* cronômetro;
* eventos.

---

## Modo Texto

Exibe apenas informações relevantes.

Exemplo.

```text
12'

Pedro recebe.

↓

Passa para Arrascaeta.

↓

Finalização!

↓

Grande defesa do goleiro.
```

Nenhuma animação é exibida.

---

# 36.4 Modo 2D

O campo representa continuamente o estado atual da partida.

Cada jogador possui:

* posição;
* direção;
* velocidade;
* equipe.

A bola possui:

* posição;
* trajetória;
* velocidade.

Todas essas informações são obtidas diretamente da Match Engine.

---

# 36.5 Interface

Durante a partida são exibidos:

```text
Placar

Cronômetro

Competição

Nome das equipes

Cartões

Substituições

Posse

Eventos recentes
```

Nenhuma dessas informações é calculada pela interface.

---

# 36.6 Atualização

A interface é atualizada continuamente.

Fluxo.

```text
Tick

↓

Match State

↓

Atualizar Interface

↓

Próximo Tick
```

A frequência da atualização poderá ser diferente da frequência da simulação.

Isso permite otimizar desempenho.

---

# 36.7 Controle de Velocidade

O usuário poderá escolher a velocidade de exibição.

Exemplo.

* 1x
* 2x
* 4x
* 8x

A Match Engine continua executando normalmente.

Apenas a visualização muda.

---

# 36.8 Pausa

Durante a partida.

O usuário poderá.

* pausar;
* continuar;
* alterar velocidade;
* trocar entre modo Texto e modo 2D.

Nenhuma dessas ações altera a simulação.

---

# 36.9 Modo Texto

O sistema acompanha os eventos publicados pela Match Engine.

Exemplo.

```text
PASS_COMPLETED

↓

SHOT

↓

SAVE

↓

CORNER
```

Cada evento gera uma descrição.

Exemplo.

```text
42'

Raphael Veiga encontra Estêvão pela direita.

↓

Estêvão invade a área.

↓

Finalização cruzada.

↓

Defesa de Weverton.
```

O modo texto apresenta apenas acontecimentos relevantes, evitando excesso de mensagens.

---

# 36.10 Eventos Exibidos

O usuário poderá visualizar:

* gols;
* assistências;
* finalizações;
* grandes defesas;
* cartões;
* faltas perigosas;
* escanteios;
* impedimentos;
* substituições;
* início e fim dos tempos;
* pênaltis.

Eventos de baixa relevância, como passes simples no meio-campo, normalmente não serão exibidos no modo texto.

---

# 36.11 Troca de Modo

Durante a partida.

O usuário pode alternar.

```text
Modo Texto

↓

Modo 2D

↓

Modo Texto
```

Sem interromper a simulação.

---

# 36.12 Interface Pós-Jogo

Após o apito final.

O sistema apresenta.

* placar;
* estatísticas;
* timeline;
* notas dos jogadores;
* melhores momentos (futuro).

---

# 36.13 Integração

O Match Visualization System comunica-se com:

* Match Controller;
* Match State;
* Statistics System;
* Event Bus;
* Interface do Usuário.

---

# 36.14 Regras Arquiteturais

* A visualização nunca altera a partida.
* O modo 2D e o modo texto utilizam exatamente os mesmos dados.
* Toda informação exibida vem da Match Engine.
* A interface pode ser desligada sem interromper a simulação.
* A troca de modo ocorre em tempo real.

---

# 36.15 Eventos

```text
VISUALIZATION_STARTED

VIEW_MODE_CHANGED

MATCH_PAUSED

MATCH_RESUMED

SPEED_CHANGED

POST_MATCH_SCREEN_OPENED
```

---

# 36.16 Checklist de Implementação

## Estrutura

* [ ] Criar classe `MatchVisualizationSystem`.
* [ ] Criar renderizador 2D.
* [ ] Criar renderizador de texto.

## Interface

* [ ] Mostrar cronômetro.
* [ ] Mostrar placar.
* [ ] Mostrar eventos.
* [ ] Mostrar estatísticas.

## Controles

* [ ] Pausar.
* [ ] Alterar velocidade.
* [ ] Alternar entre 2D e Texto.

## Pós-jogo

* [ ] Tela de estatísticas.
* [ ] Timeline.
* [ ] Notas dos jogadores.

## Debug

* [ ] Mostrar FPS da renderização.
* [ ] Mostrar Tick atual.
* [ ] Mostrar modo ativo.

---

# 36.17 Exemplo Completo

Situação.

O usuário inicia uma partida em modo texto.

Fluxo.

```text
MATCH_STARTED

↓

Modo Texto

↓

18'

Pedro domina no pivô.

↓

Passe para Arrascaeta.

↓

Chute de fora da área.

↓

Grande defesa do goleiro.

↓

Usuário muda para modo 2D.

↓

A partida continua normalmente.

↓

MATCH_FINISHED

↓

Tela de estatísticas.
```

---

# 36.18 Expansões Futuras

A arquitetura permite adicionar novos modos de visualização sem alterar a Match Engine, como:

* visualização 3D;
* mapa de calor em tempo real;
* replay dos melhores momentos;
* câmera tática;
* transmissão com narração automática.

Todos esses modos utilizarão o mesmo `MatchState` como fonte de dados.

---

# 36.19 Conclusão

O Match Visualization System separa completamente a simulação da apresentação. Isso garante que o usuário possa acompanhar uma partida em 2D, em texto ou por futuras interfaces, sempre assistindo exatamente à mesma simulação executada pela Match Engine. Essa separação torna o Fut Simulator mais flexível, leve e preparado para evoluções futuras sem alterar o núcleo do jogo.

