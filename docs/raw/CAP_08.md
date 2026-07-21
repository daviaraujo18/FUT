Na minha opinião, agora chegamos ao ponto onde o futebol realmente "acontece".

Até agora criamos toda a infraestrutura da Match Engine:

* Cap. 0 — Filosofia
* Cap. 1 — Modelo de Dados
* Cap. 2 — Campo
* Cap. 3 — Match Loop
* Cap. 4 — Utility AI
* Cap. 5 — Sistema de Percepção
* Cap. 6 — Sistema de Probabilidades
* Cap. 7 — Sistema de Movimentação

Mas ainda falta uma peça enorme.

Os jogadores sabem pensar.
Sabem se mover.

**Mas como eles interagem com a bola?**

Este capítulo vai definir exatamente isso.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 008

**Título:** Ball Engine (Motor da Bola)

---

# 8.1 Objetivo

Este documento define o comportamento físico e lógico da bola durante toda a partida.

A bola é a entidade central da Match Engine.

Todos os eventos do jogo são consequência direta do seu estado.

A Ball Engine garante que a bola se comporte de maneira consistente, previsível e integrada às decisões da IA.

---

# 8.2 Filosofia

A bola nunca toma decisões.

Ela apenas responde às ações executadas pelos jogadores.

Todo movimento da bola possui uma causa.

Exemplos:

* passe;
* chute;
* cruzamento;
* desvio;
* defesa;
* corte;
* cabeceio;
* rebote.

Nunca existe movimentação "espontânea".

---

# 8.3 Estados da Bola

Durante uma partida a bola sempre estará em exatamente um estado.

```text
EM_POSSE

↓

EM_PASSE

↓

EM_CRUZAMENTO

↓

EM_LANCAMENTO

↓

EM_FINALIZACAO

↓

EM_DISPUTA

↓

LIVRE

↓

FORA_DE_JOGO
```

Nenhum estado pode coexistir com outro.

---

# 8.4 Posição

A bola possui coordenadas tridimensionais.

```yaml
Ball

x

y

z
```

Onde:

* X = comprimento
* Y = largura
* Z = altura

---

# 8.5 Posse

A posse pertence sempre a um jogador ou a ninguém.

```yaml
owner

PlayerID

ou

NULL
```

Quando a bola está livre, `owner = NULL`.

---

# 8.6 Velocidade

Toda movimentação possui:

```yaml
velocity

direction

spin
```

* **velocity**: velocidade da bola;
* **direction**: direção do deslocamento;
* **spin**: efeito aplicado (preparado para versões futuras).

---

# 8.7 Tipos de Movimento

Cada ação gera um tipo específico de trajetória.

### Passe curto

* baixa velocidade;
* trajetória rasteira;
* destino próximo.

---

### Passe longo

* velocidade média;
* trajetória aérea;
* maior alcance.

---

### Bola enfiada

* trajetória rasteira ou semi-aérea;
* direcionada ao espaço.

---

### Cruzamento

* trajetória alta;
* curva;
* destino na área.

---

### Chute

* velocidade máxima;
* direção ao gol ou alvo definido.

---

### Cabeceio

* trajetória curta;
* pouca aceleração;
* direção dependente do duelo aéreo.

---

# 8.8 Atualização por Tick

A Ball Engine é atualizada a cada Tick.

Fluxo:

```text
Atualizar posição

↓

Atualizar velocidade

↓

Atualizar altura

↓

Detectar colisões

↓

Detectar recepção

↓

Atualizar estado

↓

Gerar eventos
```

---

# 8.9 Recepção

Quando a bola se aproxima de um jogador elegível:

O sistema verifica:

* distância;
* velocidade da bola;
* direção;
* Ball Control;
* pressão.

Resultado:

```text
Recepção limpa

ou

Domínio ruim

ou

Perda da posse
```

---

# 8.10 Interceptação

Enquanto a bola viaja:

Todos os jogadores próximos verificam:

* conseguem alcançar?
* conseguem interceptar?
* conseguem cortar?

Caso positivo:

A trajetória é interrompida.

Novo estado:

```text
EM_POSSE

ou

LIVRE
```

---

# 8.11 Rebotes

Nem toda ação termina com posse imediata.

Exemplos:

* defesa do goleiro;
* bloqueio;
* carrinho;
* bola na trave.

Nesses casos:

```text
Evento

↓

Nova trajetória

↓

Bola livre

↓

Nova disputa
```

---

# 8.12 Disputas Aéreas

Quando a bola está no alto:

Jogadores elegíveis entram em disputa.

A Chance Final utiliza:

* Jumping;
* Heading Accuracy;
* Strength;
* Aggression;
* Positioning.

O vencedor define a nova trajetória.

---

# 8.13 Goleiro

O goleiro possui interações exclusivas.

Pode:

* segurar;
* espalmar;
* encaixar;
* socar;
* rebater.

A escolha continua sendo feita pela Utility AI.

A Ball Engine apenas executa.

---

# 8.14 Colisões

A bola pode colidir com:

* jogadores;
* goleiro;
* trave;
* travessão;
* redes;
* linhas do campo.

Cada colisão gera um novo cálculo de trajetória.

---

# 8.15 Bola Fora

A Ball Engine detecta automaticamente:

* lateral;
* escanteio;
* tiro de meta;
* gol.

Assim que a bola cruza completamente a linha correspondente, um evento é emitido para a Match Engine.

---

# 8.16 Gol

Um gol ocorre somente quando:

* toda a bola ultrapassa completamente a linha do gol;
* não existe infração anterior (como impedimento ou falta).

Fluxo:

```text
Finalização

↓

Linha do gol

↓

Evento GOAL

↓

Atualizar placar

↓

Reiniciar partida
```

---

# 8.17 Integração com Outros Sistemas

A Ball Engine se comunica com:

* Match Loop;
* Utility AI;
* Probability Engine;
* Movement Engine;
* Sistema de Eventos.

Ela nunca altera diretamente estatísticas ou placar.

---

# 8.18 Regras Arquiteturais

* A bola nunca toma decisões.
* Todo movimento é consequência de uma ação.
* Toda colisão gera uma nova trajetória.
* Toda mudança de posse gera um evento.
* A posição da bola é atualizada antes do próximo Tick.

---

# 8.19 Checklist de Implementação

## Estados

* [ ] Implementar estados da bola.
* [ ] Garantir exclusividade entre estados.

## Física

* [ ] Atualizar posição.
* [ ] Atualizar velocidade.
* [ ] Atualizar altura.

## Interações

* [ ] Implementar recepção.
* [ ] Implementar interceptações.
* [ ] Implementar rebotes.
* [ ] Implementar disputas aéreas.

## Colisões

* [ ] Detectar jogadores.
* [ ] Detectar trave.
* [ ] Detectar linhas.

## Eventos

* [ ] Emitir GOAL.
* [ ] Emitir OUT.
* [ ] Emitir CORNER.
* [ ] Emitir GOAL_KICK.

---

# 8.20 Conclusão

A Ball Engine conecta a inteligência dos jogadores ao estado físico da partida. Ela garante que cada passe, chute, cruzamento ou disputa seja representado de maneira consistente e integrada ao restante da Match Engine.

Sem esse sistema, a IA apenas "pensaria"; com ele, as decisões ganham forma dentro do campo.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma melhoria em relação ao plano original.

Em vez de modelar a bola com uma física contínua e complexa (como motores 3D fazem), o **Fut Simulator** pode utilizar uma **física híbrida orientada a eventos**:

* A trajetória da bola é calculada no momento da ação (passe, chute, cruzamento etc.).
* A cada Tick, a Ball Engine apenas atualiza a posição ao longo dessa trajetória e verifica se ocorreu algum evento que a interrompa (interceptação, domínio, desvio, trave, saída pela linha de fundo, etc.).
* Se nada interromper a trajetória, ela continua normalmente até o destino previsto.

Essa abordagem reduz drasticamente o custo computacional, facilita a sincronização no multiplayer, mantém a simulação determinística e ainda produz um comportamento muito convincente para um simulador de futebol em 2D e modo texto. Ela está totalmente alinhada com a filosofia do projeto: **simular decisões e eventos, não cada detalhe físico desnecessário**. Essa escolha deve tornar a Match Engine mais simples de implementar, mais fácil de depurar e altamente escalável.

