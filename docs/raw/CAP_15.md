Perfeito. Agora chegamos a um dos capítulos que mais influencia a sensação de "IA inteligente".

Depois de marcar e pressionar, precisamos definir **como a defesa realmente recupera a bola**.

O desarme não deve ser um evento aleatório. Deve ser uma decisão calculada: um defensor só entra de carrinho ou dá o bote quando a chance de sucesso compensa o risco.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 015

**Título:** Sistema de Interceptação e Desarme (Interception & Tackling System)

---

# 15.1 Objetivo

Este documento define como os jogadores recuperam a posse de bola através de:

* interceptações;
* botes;
* carrinhos;
* antecipações;
* disputas físicas;
* roubadas de bola.

O sistema determina **quando** tentar recuperar a posse e **qual ação utilizar**, sempre considerando contexto, atributos e risco.

---

# 15.2 Filosofia

No Fut Simulator, recuperar a bola não é uma ação automática.

Antes de agir, o defensor avalia:

* a bola está ao meu alcance?
* consigo chegar antes do adversário?
* vale a pena arriscar um carrinho?
* é melhor esperar e conter?

Uma boa defesa recupera a bola no momento certo.

---

# 15.3 Fluxo Geral

```text
Jogador sem posse

↓

Perception System

↓

Detecta oportunidade

↓

Utility AI

↓

Escolha da ação defensiva

↓

Probability Engine

↓

Ball Engine

↓

Novo estado da partida
```

---

# 15.4 Tipos de Recuperação

## Interceptação

Objetivo:

Interceptar um passe antes que ele chegue ao destino.

Baixo risco.

Alta recompensa.

---

## Bote (Standing Tackle)

Objetivo:

Roubar a bola diretamente do adversário.

Risco médio.

---

## Carrinho

Objetivo:

Alcançar bolas que o bote não alcançaria.

Maior alcance.

Maior risco.

---

## Antecipação

Objetivo:

Chegar antes do atacante na bola.

Muito utilizada por zagueiros.

---

## Disputa Física

Objetivo:

Usar força corporal para recuperar ou proteger a bola.

Muito comum entre atacantes e zagueiros.

---

# 15.5 Escolha da Ação

A Utility AI calcula um **Defensive Action Score** para cada opção.

Exemplo:

| Ação          | Score |
| ------------- | ----: |
| Interceptação |    94 |
| Bote          |    81 |
| Carrinho      |    42 |
| Conter        |    77 |

A ação com maior score tende a ser escolhida.

---

# 15.6 Interceptação

Uma interceptação depende de:

* linha de passe;
* velocidade da bola;
* distância até a trajetória;
* tempo de reação;
* velocidade do defensor.

Quanto mais cedo o defensor "ler" o passe, maior a chance de sucesso.

---

# 15.7 Bote

O bote é utilizado quando:

* o adversário conduz lentamente;
* a bola está relativamente exposta;
* existe cobertura defensiva.

Principais atributos:

* Standing Tackle;
* Defensive Awareness;
* Reactions;
* Strength.

---

# 15.8 Carrinho

O carrinho só será escolhido quando:

* a bola está um pouco fora do alcance do bote;
* a chance de sucesso compensa o risco;
* o contexto permite uma recuperação urgente.

O carrinho nunca deve ser uma ação frequente.

---

# 15.9 Antecipação

A antecipação ocorre antes mesmo da disputa.

Exemplo:

Centroavante prepara o domínio.

↓

Zagueiro lê a jogada.

↓

Chega primeiro.

↓

Recupera a posse.

Esse comportamento depende principalmente da leitura defensiva.

---

# 15.10 Disputa Física

Quando atacante e defensor chegam juntos.

Resultado depende principalmente de:

* Strength;
* Balance;
* Aggression;
* Ball Control (caso o atacante esteja dominando).

A bola pode:

* permanecer com o atacante;
* ser recuperada pelo defensor;
* sobrar livre.

---

# 15.11 Influência dos Atributos

### Defensivos

* Interceptions
* Standing Tackle
* Sliding Tackle
* Defensive Awareness

### Mentais

* Reactions
* Composure
* Aggression

### Físicos

* Strength
* Balance
* Sprint Speed
* Acceleration

---

# 15.12 Influência da Função Tática

### Stopper

* antecipa mais;
* dá mais botes.

---

### Cover Defender

* evita carrinhos;
* protege profundidade.

---

### Holding Midfielder

* intercepta passes;
* recupera bolas no meio.

---

### Wingback

* pressiona corredores laterais;
* disputa cruzamentos.

---

# 15.13 Influência do Contexto

O contexto altera a agressividade.

Exemplo:

Minuto 15.

Empate.

↓

Menor risco.

---

Minuto 90.

Perdendo.

↓

Mais botes e carrinhos.

---

Perto da área.

↓

Evitar carrinhos desnecessários.

---

# 15.14 Faltas

Toda tentativa de desarme pode resultar em:

* recuperação limpa;
* falta;
* vantagem;
* cartão.

A decisão depende de:

* tempo da entrada;
* intensidade;
* ponto de contato;
* posição da bola.

O sistema de arbitragem será detalhado em capítulos posteriores.

---

# 15.15 Bola Dividida

Nem toda recuperação termina imediatamente.

Após um bloqueio ou disputa:

```text
Bola Livre

↓

Jogadores convergem

↓

Novo duelo

↓

Nova posse
```

Isso cria sequências naturais de rebotes.

---

# 15.16 Estatísticas

O sistema registra:

* desarmes tentados;
* desarmes certos;
* interceptações;
* antecipações;
* carrinhos;
* faltas cometidas;
* bolas recuperadas.

---

# 15.17 Integração

O sistema utiliza:

* Utility AI;
* Perception System;
* Probability Engine;
* Ball Engine;
* Movement Engine;
* Marking System;
* Pressing System.

---

# 15.18 Regras Arquiteturais

* O desarme nunca é automático.
* Toda recuperação nasce de uma decisão.
* Carrinhos são exceções, não regra.
* Interceptações têm prioridade sobre carrinhos quando ambas são viáveis.
* Toda tentativa gera um evento.

---

# 15.19 Eventos

O sistema pode gerar:

```text
INTERCEPTION_START

INTERCEPTION_SUCCESS

STANDING_TACKLE

SLIDING_TACKLE

BALL_RECOVERED

FOUL_COMMITTED

ADVANTAGE

LOOSE_BALL

DUEL_WON

DUEL_LOST
```

---

# 15.20 Checklist de Implementação

## Estrutura

* [ ] Criar classe `InterceptionAction`.
* [ ] Criar classe `StandingTackleAction`.
* [ ] Criar classe `SlidingTackleAction`.
* [ ] Criar classe `PhysicalDuelAction`.

## IA

* [ ] Calcular Defensive Action Score.
* [ ] Escolher automaticamente a melhor ação.
* [ ] Avaliar risco da tentativa.

## Resolução

* [ ] Integrar com Probability Engine.
* [ ] Detectar faltas.
* [ ] Detectar bolas divididas.
* [ ] Atualizar posse.

## Estatísticas

* [ ] Registrar recuperações.
* [ ] Registrar interceptações.
* [ ] Registrar desarmes.
* [ ] Registrar faltas.

## Debug

* [ ] Exibir motivo da escolha da ação.
* [ ] Exibir probabilidade de sucesso.
* [ ] Registrar resultado do duelo.

---

# 15.21 Conclusão

O Sistema de Interceptação e Desarme transforma a recuperação da posse em uma sequência lógica de decisões, e não em eventos aleatórios. Cada defensor escolhe a melhor forma de agir com base em sua função tática, atributos e contexto da partida, produzindo comportamentos coerentes entre zagueiros, laterais e volantes.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma melhoria em relação aos simuladores atuais: **a bola nunca "teletransporta" para o defensor após um desarme**.

Todo desarme deve gerar um **novo estado físico da bola**. Por exemplo:

* um bote perfeito pode manter a posse com o defensor;
* um carrinho pode apenas desviar a bola, criando uma disputa;
* uma interceptação pode deixar a bola viva para outro jogador;
* um bloqueio pode gerar um rebote perigoso.

Essa abordagem elimina recuperações artificiais e faz com que muitas jogadas continuem após o primeiro contato, aumentando a imprevisibilidade e aproximando a Match Engine do comportamento observado no futebol real.

