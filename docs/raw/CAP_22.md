Perfeito. Agora chegamos ao sistema que literalmente **move tudo dentro do jogo**.

Até agora documentamos:

* quem decide (Utility AI);
* como a ação é resolvida (Probability Engine).

Agora precisamos definir **como jogadores e bola se deslocam pelo campo**.

Na minha opinião, este é o terceiro pilar da Match Engine.

Sem ele, toda a IA parece artificial.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 022

**Título:** Movement Engine (Motor de Movimentação)

---

# 22.1 Objetivo

Este documento define como todos os jogadores se movimentam durante uma partida.

O Movement Engine controla:

* deslocamento;
* aceleração;
* desaceleração;
* mudança de direção;
* ocupação de espaço;
* corridas sem bola;
* recomposição;
* posicionamento.

Seu objetivo é transformar decisões em movimento físico dentro do campo.

---

# 22.2 Filosofia

No Fut Simulator, jogadores nunca "teletransportam".

Toda mudança de posição exige:

* tempo;
* aceleração;
* deslocamento;
* consumo de stamina.

A movimentação é contínua.

---

# 22.3 Fluxo Geral

```text
Utility AI

↓

Escolhe objetivo

↓

Movement Engine

↓

Calcula trajetória

↓

Atualiza velocidade

↓

Atualiza posição

↓

Novo Tick
```

---

# 22.4 Objetivo de Movimento

Todo jogador possui um destino.

Exemplo.

```text
Receber passe

↓

Pressionar

↓

Cobrir companheiro

↓

Atacar profundidade

↓

Marcar adversário

↓

Recompor defesa
```

O destino muda constantemente conforme a Utility AI.

---

# 22.5 Estados de Movimento

Todo jogador estará em um destes estados.

```text
PARADO

↓

CAMINHANDO

↓

TROTANDO

↓

CORRENDO

↓

SPRINTANDO

↓

MUDANDO DIREÇÃO
```

Cada estado possui:

* velocidade;
* consumo de stamina;
* capacidade de reação.

---

# 22.6 Velocidade

A velocidade depende de:

* Sprint Speed;
* Acceleration;
* Stamina;
* posse da bola;
* direção.

Jogadores nunca atingem velocidade máxima instantaneamente.

---

# 22.7 Aceleração

A aceleração define:

* tempo para atingir velocidade máxima;
* retomada após mudanças de direção;
* explosão inicial.

Jogadores rápidos se destacam principalmente nos primeiros metros.

---

# 22.8 Mudança de Direção

Toda mudança brusca reduz velocidade.

O impacto depende de:

* Agility;
* Balance;
* velocidade atual.

Exemplo.

```text
Sprint

↓

Giro de 90°

↓

Perda de velocidade

↓

Nova aceleração
```

---

# 22.9 Corridas Sem Bola

O sistema gera automaticamente movimentos ofensivos.

Exemplos.

* atacar profundidade;
* abrir na ponta;
* infiltrar;
* aproximar para tabela;
* ocupar espaço livre.

Essas corridas surgem da Utility AI e das funções táticas.

---

# 22.10 Recomposição

Sem a posse, o jogador retorna para:

* sua zona;
* cobertura;
* bloco defensivo.

A prioridade depende da função tática.

---

# 22.11 Ocupação de Espaços

O Movement Engine evita:

* jogadores sobrepostos;
* excesso de atletas na mesma região;
* linhas quebradas sem necessidade.

Cada jogador procura ocupar o espaço mais útil para a equipe.

---

# 22.12 Distância de Segurança

Jogadores mantêm espaçamentos mínimos.

Exemplo.

```text
Zagueiro

← 8 m →

Zagueiro
```

Essa distância varia conforme:

* visão tática;
* fase do jogo;
* posição da bola.

---

# 22.13 Corridas Coordenadas

Determinadas ações geram movimentos sincronizados.

Exemplo.

Contra-ataque.

```text
Ponta acelera

↓

Centroavante ataca área

↓

Meia aproxima

↓

Lateral apoia
```

Não existe script.

Cada corrida nasce das decisões individuais coordenadas.

---

# 22.14 Influência da Função Tática

Exemplo.

### Inside Forward

* corta para dentro;
* infiltra frequentemente.

---

### Wide Playmaker

* permanece aberto;
* aproxima para cruzar.

---

### Holding Midfielder

* protege espaço central;
* sobe pouco.

---

### Ball Playing Defender

* avança para iniciar construção.

---

# 22.15 Influência da Visão Tática

### Tiki-Taka

* aproximações constantes;
* triangulações;
* pouca profundidade.

---

### Counter Attack

* corridas longas;
* ataque vertical.

---

### Wing Play

* amplitude máxima.

---

### Park the Bus

* recomposição imediata.

---

# 22.16 Colisões

Jogadores possuem um raio físico.

O sistema evita:

* sobreposição de posições;
* atravessar outros jogadores;
* movimentos impossíveis.

Em disputas intensas, colisões podem ocorrer naturalmente.

---

# 22.17 Integração com a Bola

Jogadores ajustam seu deslocamento considerando:

* velocidade da bola;
* trajetória;
* ponto previsto de encontro.

Eles não correm para a posição atual da bola, mas para onde ela estará.

---

# 22.18 Movimento Preditivo

O sistema calcula continuamente:

```text
Posição atual

↓

Velocidade da bola

↓

Velocidade do jogador

↓

Ponto de interceptação
```

Isso produz recepções e interceptações muito mais naturais.

---

# 22.19 Integração

O Movement Engine comunica-se com:

* Utility AI;
* Ball Engine;
* Perception System;
* Fatigue System;
* Marking System;
* Pressing System;
* Probability Engine.

---

# 22.20 Regras Arquiteturais

* Todo movimento possui destino.
* Jogadores nunca mudam de posição instantaneamente.
* Toda corrida consome stamina.
* Mudanças bruscas reduzem velocidade.
* O movimento é recalculado continuamente.

---

# 22.21 Eventos

```text
MOVE_START

MOVE_UPDATE

SPRINT_START

SPRINT_END

CHANGE_DIRECTION

TARGET_REACHED

POSITION_UPDATED

MOVEMENT_CANCELLED
```

---

# 22.22 Checklist de Implementação

## Estrutura

* [ ] Criar classe `MovementEngine`.
* [ ] Criar componente `MovementComponent`.
* [ ] Implementar estados de movimento.

## Movimento

* [ ] Implementar aceleração.
* [ ] Implementar desaceleração.
* [ ] Implementar mudança de direção.
* [ ] Implementar corrida preditiva.

## IA

* [ ] Integrar Utility AI.
* [ ] Integrar ocupação de espaços.
* [ ] Integrar recomposição.

## Física

* [ ] Implementar colisões simples.
* [ ] Implementar distância mínima entre jogadores.

## Debug

* [ ] Mostrar destino atual.
* [ ] Mostrar velocidade.
* [ ] Mostrar estado de movimento.
* [ ] Mostrar trajetória prevista.

---

# 22.23 Conclusão

O Movement Engine transforma decisões abstratas em deslocamentos contínuos dentro do campo. Ele garante que cada jogador respeite limitações físicas, mantenha a organização coletiva e ocupe espaços de forma inteligente, tornando a Match Engine visualmente coerente tanto no modo 2D quanto na simulação por eventos.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma mudança significativa em relação ao EA FC e ao Football Manager: **nenhum jogador se move para uma posição fixa; todos se movem para uma intenção**.

Por exemplo, em vez de dizer:

```text
Ir para X=42, Y=18
```

o sistema trabalha com objetivos como:

```text
Criar linha de passe

↓

Cobrir profundidade

↓

Atacar espaço vazio

↓

Fechar corredor

↓

Aproximar para tabela
```

O Movement Engine então converte essa intenção em um destino dinâmico, recalculado a cada tick conforme a bola, os companheiros e os adversários se movem.

Essa decisão torna a movimentação muito mais orgânica. Em vez de jogadores "correndo para bolinhas invisíveis", eles passam a perseguir objetivos táticos que evoluem em tempo real, exatamente como acontece em uma partida de futebol real. Na minha visão, essa será uma das características que mais diferenciará o Fut Simulator de outros jogos do gênero.

