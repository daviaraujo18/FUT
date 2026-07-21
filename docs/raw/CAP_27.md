Perfeito. Agora chegamos a um dos sistemas mais delicados de implementar em qualquer simulador de futebol.

O impedimento parece simples, mas precisa ser extremamente preciso, pois influencia diretamente ataques, movimentações e decisões da IA.

Na arquitetura do **Fut Simulator**, o impedimento não será apenas uma verificação quando ocorre um passe. Ele fará parte da percepção e da tomada de decisão dos jogadores.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 027

**Título:** Sistema de Impedimento (Offside System)

---

# 27.1 Objetivo

Este documento define como a Match Engine identifica, sinaliza e aplica a regra do impedimento.

O sistema é responsável por:

* identificar posições irregulares;
* validar se houve participação na jogada;
* interromper a partida quando necessário;
* permitir movimentações para evitar impedimento;
* integrar a regra com a Utility AI.

---

# 27.2 Filosofia

No Fut Simulator, um jogador **pode estar em posição de impedimento sem cometer infração**.

A infração só acontece quando ele:

* participa da jogada;
* disputa a bola;
* interfere em um adversário;
* obtém vantagem da posição irregular.

Assim como determina a regra oficial do futebol.

---

# 27.3 Fluxo Geral

```text
Passe realizado

↓

Registrar instante exato do passe

↓

Congelar posições dos jogadores

↓

Identificar jogadores em posição irregular

↓

Aguardar participação

↓

Aplicar ou cancelar impedimento

↓

Atualizar Match Controller
```

O instante analisado é sempre o momento em que a bola deixa o pé do passador.

---

# 27.4 Linha de Impedimento

O sistema calcula automaticamente:

* posição da bola;
* penúltimo defensor;
* linha de meio-campo.

A linha válida será:

```text
Maior entre:

Posição da bola

ou

Penúltimo defensor
```

Conforme a regra oficial.

---

# 27.5 Critérios

Um jogador está em posição de impedimento quando:

* está no campo de ataque;
* está mais próximo da linha de gol adversária do que a bola;
* está além do penúltimo defensor.

Mas isso, sozinho, **não caracteriza infração**.

---

# 27.6 Participação na Jogada

O impedimento só será marcado se o jogador:

* receber o passe;
* disputar a bola;
* bloquear um defensor;
* interferir na visão do goleiro;
* alterar claramente a jogada.

Caso contrário:

↓

Segue o jogo.

---

# 27.7 Corridas em Profundidade

Antes de iniciar uma corrida, a Utility AI consulta o Offside System.

Exemplo.

```text
Espaço livre

↓

Linha defensiva alta

↓

Posição regular?

↓

SIM

↓

Infiltrar

↓

NÃO

↓

Esperar ou recuar
```

Assim os atacantes tentam evitar impedimentos.

---

# 27.8 Sincronização

A sincronização depende de:

* Vision do passador;
* Reactions do atacante;
* Acceleration;
* função tática.

Atacantes melhores conseguem atacar o espaço no momento ideal.

---

# 27.9 Funções Táticas

Cada função influencia o comportamento.

### Advanced Forward

* ataca constantemente a última linha;
* aceita maior risco de impedimento.

---

### Poacher

* permanece entre os zagueiros;
* vive no limite da linha.

---

### False 9

* recua frequentemente;
* raramente fica impedido.

---

### Winger

* busca diagonais;
* alterna amplitude e profundidade.

---

# 27.10 Visões Táticas

### Counter Attack

Maior número de infiltrações.

Maior risco de impedimento.

---

### Tiki-Taka

Mais aproximação.

Menor incidência.

---

### Long Ball

Ataques constantes nas costas da defesa.

---

### Wing Play

Impedimentos mais frequentes em cruzamentos rasteiros e passes diagonais.

---

# 27.11 Defesa

A linha defensiva também utiliza o sistema.

Quando apropriado:

* sobe em bloco;
* tenta deixar atacantes impedidos.

Essa decisão depende de:

* visão tática;
* função dos zagueiros;
* contexto da partida.

---

# 27.12 Vantagem da Defesa

Se um atacante está impedido, mas não participa da jogada:

↓

Os defensores continuam normalmente.

A IA não "para esperando o apito".

---

# 27.13 Estatísticas

O sistema registra:

* impedimentos cometidos;
* impedimentos provocados;
* corridas anuladas;
* infiltrações bem-sucedidas;
* taxa de sucesso das linhas de impedimento.

---

# 27.14 Integração

O Offside System comunica-se com:

* Match Controller;
* Ball Engine;
* Utility AI;
* Perception System;
* Movement Engine;
* Referee System.

---

# 27.15 Regras Arquiteturais

* O impedimento é avaliado no instante do passe.
* A posição da bola sempre é considerada.
* Apenas participação ativa gera infração.
* Jogadores podem permanecer em posição irregular sem punição.
* Toda marcação gera evento.

---

# 27.16 Eventos

```text
OFFSIDE_POSITION

OFFSIDE_PARTICIPATION

OFFSIDE_CONFIRMED

OFFSIDE_CANCELLED

PLAY_CONTINUES

DEFENSIVE_LINE_STEP

ATTACK_TIMED_RUN
```

---

# 27.17 Checklist de Implementação

## Estrutura

* [ ] Criar classe `OffsideSystem`.
* [ ] Criar detector da linha de impedimento.
* [ ] Registrar instante do passe.

## IA

* [ ] Integrar Utility AI às corridas em profundidade.
* [ ] Integrar linha defensiva.

## Arbitragem

* [ ] Confirmar participação ativa.
* [ ] Interromper a partida quando necessário.

## Estatísticas

* [ ] Registrar impedimentos.
* [ ] Registrar armadilhas de impedimento.
* [ ] Registrar infiltrações bem-sucedidas.

## Debug

* [ ] Exibir linha de impedimento.
* [ ] Destacar jogadores em posição irregular.
* [ ] Mostrar motivo da marcação.

---

# 27.18 Exemplo Completo

Situação:

Minuto **58**.

O meia tenta um passe em profundidade para o centroavante.

Fluxo:

```text
Passing System

↓

Ball Engine registra o instante do passe

↓

Offside System congela as posições

↓

Centroavante está além do penúltimo defensor

↓

A bola segue em movimento

↓

Centroavante domina a bola

↓

Referee System confirma participação ativa

↓

OFFSIDE_CONFIRMED

↓

Match Controller interrompe a partida

↓

Tiro livre indireto para a defesa
```

Em outro cenário, se esse atacante deixar a bola passar para um companheiro que vinha em posição legal, o evento será:

```text
OFFSIDE_CANCELLED

↓

PLAY_CONTINUES
```

---

# 27.19 Conclusão

O Sistema de Impedimento garante que a regra seja aplicada de forma fiel ao futebol real, sem prejudicar a fluidez da simulação. Além de validar jogadas, ele influencia diretamente a inteligência dos atacantes e defensores, permitindo infiltrações bem sincronizadas e linhas defensivas organizadas.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma melhoria que pode diferenciar bastante o **Fut Simulator**.

**O Offside System será consultivo antes da ação e validativo depois da ação.**

Ou seja:

```text
Antes do passe

↓

Utility AI consulta o Offside System

↓

"Essa corrida tem alto risco de impedimento?"

↓

Jogador ajusta sua movimentação

↓

Passe acontece

↓

Offside System valida oficialmente

↓

Referee System decide
```

Assim, o sistema não serve apenas para anular jogadas; ele também ajuda a **produzir jogadas mais inteligentes**. Atacantes de alto nível vão sincronizar melhor suas infiltrações, enquanto defesas organizadas conseguirão executar armadilhas de impedimento de maneira natural, sem scripts específicos. Isso cria um futebol mais realista e valoriza atributos como **Vision**, **Reactions**, **Acceleration** e as funções táticas definidas para cada jogador.

