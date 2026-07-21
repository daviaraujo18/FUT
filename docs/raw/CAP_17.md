Perfeito. Seguindo a reorganização que sugeri, o **Capítulo 017** será sobre uma mecânica que aparece em praticamente toda partida, mas que normalmente é simplificada nos jogos de futebol: **as disputas físicas e aéreas**.

Esse sistema vai decidir quem ganha uma bola espirrada, um lançamento, um cruzamento, uma dividida no meio-campo ou uma disputa de corpo.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 017

**Título:** Sistema de Disputas Físicas e Duelos Aéreos (Physical & Aerial Duel System)

---

# 17.1 Objetivo

Este documento define como a Match Engine resolve todas as disputas entre dois ou mais jogadores pela posse da bola.

O sistema controla:

* disputas de corpo;
* bolas divididas;
* duelos aéreos;
* cabeceios ofensivos;
* cabeceios defensivos;
* proteção da bola;
* choque entre jogadores.

Seu objetivo é produzir resultados naturais, evitando que a posse seja decidida apenas por um atributo isolado.

---

# 17.2 Filosofia

No Fut Simulator, uma disputa nunca é decidida apenas pela força.

O vencedor depende da combinação entre:

* posicionamento;
* tempo de reação;
* impulsão;
* força;
* equilíbrio;
* contexto da jogada.

Um zagueiro muito forte pode perder um duelo para um atacante mais ágil se chegar atrasado.

---

# 17.3 Fluxo Geral

```text
Bola disputável

↓

Perception System

↓

Identificar participantes

↓

Utility AI

↓

Escolher forma de disputa

↓

Probability Engine

↓

Resultado

↓

Novo estado da bola
```

---

# 17.4 Tipos de Disputa

O sistema contempla cinco categorias principais.

### Disputa Física

Jogadores ombro a ombro tentando manter ou recuperar a posse.

---

### Bola Dividida

Nenhum jogador possui controle da bola.

Todos correm para alcançá-la.

---

### Duelo Aéreo

Disputa por uma bola alta.

---

### Cabeceio Ofensivo

Tentativa de finalizar após bola aérea.

---

### Cabeceio Defensivo

Objetivo de afastar o perigo.

---

# 17.5 Participantes

Cada disputa identifica automaticamente:

* jogador favorito;
* jogadores concorrentes;
* distância de cada um;
* tempo estimado de chegada.

Nem sempre quem está mais perto vence.

---

# 17.6 Disputa Física

Quando dois jogadores estão em contato.

A IA calcula:

* força aplicada;
* equilíbrio corporal;
* velocidade;
* direção do movimento;
* domínio da bola.

Resultado possível:

* posse mantida;
* posse roubada;
* bola solta;
* falta.

---

# 17.7 Bola Dividida

A bola está livre.

O vencedor depende de:

* Reactions;
* Acceleration;
* Sprint Speed;
* distância;
* orientação corporal.

Essas situações acontecem frequentemente após:

* rebotes;
* carrinhos;
* defesas do goleiro;
* cortes.

---

# 17.8 Duelos Aéreos

Antes do salto, cada jogador calcula:

* posição;
* tempo de chegada da bola;
* impulsão necessária.

Depois ocorre o salto.

A disputa considera:

* Jumping;
* Heading Accuracy;
* Strength;
* Balance;
* altura estimada do contato.

---

# 17.9 Cabeceio Ofensivo

Quando o objetivo é finalizar.

O sistema avalia:

* qualidade do cruzamento;
* tempo do salto;
* oposição do marcador;
* posicionamento do goleiro.

Resultado possível:

* gol;
* defesa;
* bola para fora;
* trave;
* escanteio.

---

# 17.10 Cabeceio Defensivo

Quando o objetivo é afastar o perigo.

A IA escolhe automaticamente:

* afastar para lateral;
* afastar para escanteio;
* afastar para frente;
* tocar para companheiro.

Essa escolha depende do contexto da partida.

---

# 17.11 Proteção da Bola

Jogadores também utilizam o corpo para proteger a posse.

Mais comum em:

* pivôs;
* centroavantes;
* volantes.

Principais atributos:

* Strength;
* Balance;
* Ball Control;
* Composure.

---

# 17.12 Choques

Durante disputas intensas pode ocorrer contato corporal.

O choque pode gerar:

* perda de equilíbrio;
* redução de velocidade;
* bola livre;
* falta.

O sistema não utiliza animações específicas; apenas altera o estado dos jogadores e da bola.

---

# 17.13 Influência dos Atributos

### Técnicos

* Heading Accuracy
* Ball Control

### Físicos

* Strength
* Jumping
* Balance
* Sprint Speed
* Acceleration

### Mentais

* Reactions
* Aggression
* Composure

Nenhum atributo atua sozinho.

---

# 17.14 Influência da Função Tática

### Target Forward

* protege melhor a bola;
* participa mais de duelos aéreos.

---

### Ball Playing Defender

* tenta direcionar cabeceios para companheiros.

---

### Stopper

* disputa mais bolas físicas.

---

### Holding Midfielder

* busca recuperar segundas bolas.

---

# 17.15 Influência do Contexto

Exemplos:

Fim da partida.

↓

Zagueiros priorizam afastar qualquer bola da área.

---

Contra-ataque.

↓

Centroavante tenta proteger a posse até receber apoio.

---

Escanteio.

↓

Maior número de disputas aéreas.

---

# 17.16 Resultado

Toda disputa gera um novo estado.

Possibilidades:

* posse mantida;
* posse recuperada;
* bola dividida;
* rebote;
* falta;
* finalização;
* corte.

Nunca existe "posse garantida" antes da resolução.

---

# 17.17 Estatísticas

O sistema registra:

* duelos disputados;
* duelos vencidos;
* duelos aéreos;
* cabeceios ofensivos;
* cabeceios defensivos;
* bolas protegidas;
* segundas bolas recuperadas.

---

# 17.18 Integração

O Sistema de Disputas utiliza:

* Utility AI;
* Probability Engine;
* Movement Engine;
* Ball Engine;
* Shooting System;
* Passing System;
* Marking System.

---

# 17.19 Regras Arquiteturais

* Toda disputa possui pelo menos dois participantes.
* A bola nunca muda de posse sem resolução.
* O contexto modifica os pesos dos atributos.
* Disputas podem gerar novos eventos em sequência.
* O sistema suporta múltiplos jogadores disputando simultaneamente.

---

# 17.20 Eventos

```text
DUEL_START

GROUND_DUEL

AERIAL_DUEL

HEADER_ATTACK

HEADER_CLEARANCE

BALL_PROTECTED

LOOSE_BALL

SECOND_BALL

DUEL_WON

DUEL_LOST

PHYSICAL_CONTACT
```

---

# 17.21 Checklist de Implementação

## Estrutura

* [ ] Criar classe `PhysicalDuelAction`.
* [ ] Criar classe `AerialDuelAction`.
* [ ] Criar classe `HeaderAction`.

## IA

* [ ] Identificar participantes.
* [ ] Calcular Duel Score.
* [ ] Escolher objetivo da disputa.

## Resolução

* [ ] Integrar com Probability Engine.
* [ ] Atualizar estado da bola.
* [ ] Detectar rebotes.

## Estatísticas

* [ ] Registrar duelos vencidos.
* [ ] Registrar duelos aéreos.
* [ ] Registrar segundas bolas.

## Debug

* [ ] Exibir Duel Score.
* [ ] Mostrar atributos considerados.
* [ ] Registrar sequência da disputa.

---

# 17.22 Conclusão

O Sistema de Disputas Físicas e Duelos Aéreos garante que toda bola contestada seja resolvida de forma lógica, transparente e baseada em atributos, posicionamento e contexto. Ele conecta praticamente todos os outros sistemas da Match Engine e é fundamental para criar partidas imprevisíveis e realistas.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma diferença em relação aos simuladores atuais: **toda disputa será tratada como um "microevento competitivo"**.

Em vez de apenas comparar atributos e decidir um vencedor, a Match Engine executará uma sequência de etapas:

```text
Identificação da disputa
        ↓
Cálculo da vantagem inicial (posição + tempo de chegada)
        ↓
Aplicação dos atributos efetivos (Strength, Jumping, Balance...)
        ↓
Resolução do contato
        ↓
Definição do estado final da bola
```

Essa abordagem torna as disputas muito mais naturais e explicáveis no modo de debug. Você poderá saber exatamente **por que** um jogador ganhou ou perdeu um duelo, facilitando o balanceamento da engine e evitando situações que pareçam injustas ou aleatórias para o jogador.

