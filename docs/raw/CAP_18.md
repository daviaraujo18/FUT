Perfeito. Agora entramos em um sistema que vai influenciar absolutamente todas as partidas longas da temporada.

Como o **Fut Simulator** simula uma temporada inteira (Brasileirão, Copa do Brasil e Libertadores), a fadiga deixa de ser apenas um modificador durante um jogo e passa a ser um fator estratégico.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 018

**Título:** Sistema de Fadiga e Condicionamento Físico (Stamina & Fatigue System)

---

# 18.1 Objetivo

Este documento define como os jogadores consomem energia durante uma partida e como essa fadiga influencia seu desempenho ao longo da temporada.

O sistema controla:

* consumo de stamina;
* recuperação física;
* intensidade das ações;
* desgaste acumulado;
* impacto no desempenho.

Seu objetivo é tornar a gestão física dos jogadores um elemento estratégico, sem tornar a experiência frustrante.

---

# 18.2 Filosofia

No Fut Simulator, fadiga **não significa apenas correr mais devagar**.

Um jogador cansado:

* toma decisões menos ousadas;
* demora mais para reagir;
* erra mais passes;
* perde explosão;
* disputa menos bolas;
* pressiona menos.

A fadiga afeta tanto a **IA** quanto a **execução**.

---

# 18.3 Estrutura

Cada jogador possui dois indicadores.

## Energia Instantânea

Representa o desgaste durante a partida.

Escala:

```text
0 → 100
```

---

## Condicionamento

Representa o estado físico acumulado na temporada.

Também varia entre:

```text
0 → 100
```

Esse valor influencia a recuperação entre partidas.

---

# 18.4 Consumo de Energia

Cada ação possui um custo.

Exemplo:

| Ação       |     Consumo |
| ---------- | ----------: |
| Caminhar   | Muito Baixo |
| Trotar     |       Baixo |
| Correr     |       Médio |
| Sprint     |        Alto |
| Pressionar |        Alto |
| Driblar    |       Médio |
| Carrinho   |       Médio |
| Salto      |       Baixo |
| Chute      | Muito Baixo |

Esses custos serão parametrizáveis para facilitar o balanceamento.

---

# 18.5 Intensidade da Partida

A intensidade coletiva modifica o consumo.

Exemplos:

### Gegenpress

Consumo elevado.

---

### Tiki-Taka

Consumo moderado.

---

### Park the Bus

Consumo reduzido.

---

### Long Ball

Consumo intermediário.

---

# 18.6 Recuperação Durante o Jogo

Jogadores recuperam parte da energia quando:

* caminham;
* trotam;
* permanecem fora da jogada;
* aguardam reorganização.

A recuperação nunca é instantânea.

---

# 18.7 Recuperação Entre Partidas

Ao final de cada partida, o jogador recupera condicionamento de acordo com:

* minutos disputados;
* intensidade da partida;
* intervalo entre jogos.

Exemplo:

```text
72 horas

↓

Recuperação quase completa
```

Já partidas em sequência reduzem essa recuperação.

---

# 18.8 Influência da Stamina

O atributo **Stamina** determina:

* velocidade do desgaste;
* velocidade da recuperação;
* capacidade de manter alto rendimento.

Jogadores com alta stamina conseguem repetir ações intensas por mais tempo.

---

# 18.9 Impacto no Desempenho

À medida que a energia diminui, ocorre redução gradual em:

* aceleração;
* velocidade máxima;
* impulsão;
* precisão técnica;
* frequência de pressão;
* agressividade defensiva.

A redução é contínua, não em degraus bruscos.

---

# 18.10 Impacto na Utility AI

A Utility AI leva a fadiga em consideração.

Exemplo:

Jogador descansado.

↓

Drible Score = 88.

---

Mesmo jogador muito cansado.

↓

Drible Score = 63.

↓

Passe Score = 84.

Ou seja, a IA naturalmente passa a tomar decisões mais conservadoras.

---

# 18.11 Influência do Contexto

O contexto altera o comportamento mesmo sob fadiga.

Exemplo:

Minuto 89.

Perdendo por um gol.

↓

Mesmo cansado, o jogador aceita gastar mais energia.

---

Minuto 89.

Vencendo por dois gols.

↓

Prioriza economizar energia.

---

# 18.12 Exaustão

Quando a energia atinge níveis muito baixos:

* sprints tornam-se raros;
* pressão intensa praticamente desaparece;
* tempo de reação aumenta;
* risco de erros cresce significativamente.

O jogador continua atuando, mas com desempenho reduzido.

---

# 18.13 Segunda Bola

Jogadores cansados têm menor probabilidade de chegar primeiro em:

* rebotes;
* bolas divididas;
* sobras de escanteio;
* segundas bolas.

---

# 18.14 Relação com o Calendário

Como haverá:

* Brasileirão;
* Libertadores;
* Copa do Brasil;

o calendário influencia diretamente o desgaste.

Equipes com mais partidas precisarão administrar melhor o elenco.

No lançamento, como haverá apenas os 11 titulares draftados, esse desgaste afetará principalmente o desempenho ao longo da temporada, sem rotações. Quando substituições e banco forem implementados, esse sistema ganhará ainda mais importância.

---

# 18.15 Estatísticas

O sistema registra:

* distância percorrida;
* número de sprints;
* energia restante;
* desgaste acumulado;
* intensidade média;
* tempo em alta intensidade.

---

# 18.16 Integração

O Sistema de Fadiga utiliza:

* Utility AI;
* Movement Engine;
* Pressing System;
* Dribbling System;
* Passing System;
* Shooting System;
* Calendário da Temporada.

---

# 18.17 Regras Arquiteturais

* Toda ação consome energia.
* A recuperação é gradual.
* A fadiga influencia decisões e execuções.
* O desgaste continua entre partidas.
* Todos os parâmetros devem ser configuráveis.

---

# 18.18 Eventos

```text
STAMINA_LOSS

STAMINA_RECOVERY

HIGH_INTENSITY_RUN

PLAYER_FATIGUED

PLAYER_EXHAUSTED

MATCH_END_RECOVERY

SEASON_RECOVERY
```

---

# 18.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `FatigueComponent`.
* [ ] Criar classe `ConditioningComponent`.
* [ ] Definir curvas de consumo.

## IA

* [ ] Aplicar fadiga ao cálculo da Utility AI.
* [ ] Reduzir ações de alto risco conforme o desgaste.

## Movimento

* [ ] Reduzir aceleração e velocidade.
* [ ] Ajustar frequência de sprints.

## Temporada

* [ ] Persistir condicionamento entre partidas.
* [ ] Recuperar energia conforme intervalo do calendário.

## Estatísticas

* [ ] Registrar distância percorrida.
* [ ] Registrar consumo energético.
* [ ] Registrar intensidade.

## Debug

* [ ] Mostrar energia atual.
* [ ] Mostrar modificadores aplicados.
* [ ] Registrar consumo por ação.

---

# 18.20 Conclusão

O Sistema de Fadiga conecta cada partida ao restante da temporada. Ele faz com que o desempenho dos jogadores evolua de forma natural conforme o desgaste físico, tornando estilos de jogo mais intensos mais exigentes e valorizando decisões táticas ao longo do calendário.

---

# 📌 Decisão arquitetural importante

Eu faria uma mudança importante em relação ao EA FC: **a fadiga não será apenas um valor numérico**, mas um **modificador distribuído por sistemas**.

Em vez de reduzir simplesmente a velocidade do jogador, a fadiga será aplicada pelo **Attribute Resolver** (definido no Capítulo 016), recalculando os atributos efetivos em tempo real.

Exemplo:

```text
Acceleration: 92 → 84
Sprint Speed: 95 → 89
Composure: 88 → 84
Reactions: 90 → 86
Dribbling: 91 → 87
```

Assim, cada ação da Match Engine continuará utilizando os mesmos atributos, mas já ajustados pelo estado físico do jogador. Isso evita código duplicado, mantém a arquitetura consistente e faz com que a fadiga influencie naturalmente todas as mecânicas do jogo — passe, chute, drible, marcação, pressão e movimentação — sem que cada sistema precise implementar sua própria lógica de cansaço.

