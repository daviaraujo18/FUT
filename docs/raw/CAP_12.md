Perfeito. Depois de passe e finalização, vem a mecânica que mais diferencia um jogador do outro.

Não é o chute.

Não é o passe.

É **o que ele faz quando decide carregar a bola**.

Esse capítulo será responsável por transformar jogadores como Vini Jr., Mbappé e Dembélé em jogadores completamente diferentes de Rodri, Kroos ou Casemiro, **sem criar regras individuais**. Tudo surgirá da combinação entre atributos e função tática.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 012

**Título:** Sistema de Condução e Drible (Dribbling & Ball Carrying System)

---

# 12.1 Objetivo

Este documento define como um jogador progride com a bola dominada.

O sistema engloba:

* condução;
* mudança de direção;
* proteção da bola;
* dribles;
* aceleração;
* desaceleração;
* enfrentamento de marcadores.

Seu objetivo é criar jogadas individuais sem depender de animações ou scripts.

---

# 12.2 Filosofia

No Fut Simulator, **driblar não é apertar um botão**.

Driblar é uma decisão.

Antes de qualquer tentativa, a IA avalia:

* existe espaço?
* existe vantagem numérica?
* vale o risco?
* minha função tática incentiva isso?
* meus atributos permitem isso?

Se a resposta for negativa, ela normalmente escolherá outra ação.

---

# 12.3 Fluxo Geral

```text
Jogador com posse

↓

Perception System

↓

Análise do espaço

↓

Utility AI

↓

Escolha:
• Conduzir
• Proteger
• Driblar

↓

Movement Engine

↓

Probability Engine

↓

Novo estado da partida
```

---

# 12.4 Diferença entre Condução e Drible

São ações diferentes.

## Condução

Objetivo:

Transportar a bola para uma zona melhor.

Não exige superar diretamente um adversário.

---

## Drible

Objetivo:

Superar um ou mais marcadores mantendo a posse.

Possui muito mais risco.

---

# 12.5 Análise do Espaço

Antes da decisão, o jogador calcula:

* espaço livre à frente;
* pressão;
* quantidade de marcadores;
* velocidade atual;
* distância ao gol;
* companheiros disponíveis.

Resultado:

```text
Espaço Excelente

↓

Espaço Bom

↓

Espaço Limitado

↓

Sem Espaço
```

---

# 12.6 Quando Conduzir

A condução recebe prioridade quando:

* existe corredor livre;
* nenhum companheiro possui opção muito melhor;
* a defesa está recuando;
* o jogador possui boa velocidade.

---

# 12.7 Quando Driblar

O drible entra na lista de ações quando:

* existe apenas um marcador;
* há possibilidade clara de superação;
* o risco compensa;
* a função tática favorece o drible.

---

# 12.8 Tipos de Drible

O sistema não simula firulas específicas.

Em vez disso, utiliza categorias.

## Drible Curto

Pequena mudança de direção.

Baixo risco.

---

## Drible em Velocidade

Mantém a aceleração.

Muito usado por pontas.

---

## Drible de Corpo

Utiliza proteção física.

Mais comum em centroavantes.

---

## Mudança Brusca de Direção

Perde velocidade.

Ganha espaço.

---

Cada categoria será escolhida automaticamente pela IA.

---

# 12.9 Influência dos Atributos

Principais atributos:

### Técnicos

* Dribbling
* Ball Control

### Físicos

* Agility
* Balance
* Sprint Speed
* Acceleration
* Strength

### Mentais

* Composure
* Reactions

Todos influenciam tanto a decisão quanto a execução.

---

# 12.10 Influência da Função Tática

Exemplos:

### Inside Forward

Maior tendência para:

* conduzir;
* cortar para dentro;
* enfrentar marcadores.

---

### Wide Playmaker

Maior tendência para:

* conduzir pela linha;
* cruzar;
* evitar dribles de alto risco.

---

### Advanced Forward

Maior tendência para:

* condução vertical;
* atacar profundidade.

---

### Holding Midfielder

Maior tendência para:

* proteger a bola;
* condução curta;
* poucos dribles.

---

# 12.11 Influência da Visão Tática

### Tiki-Taka

Poucas conduções longas.

Mais passes.

---

### Counter Attack

Conduções rápidas.

Ataques verticais.

---

### Wing Play

Muito jogo pelos corredores.

---

### Gegenpress

Condução intensa após recuperação da posse.

---

# 12.12 Duelos

Todo drible gera um duelo.

Atacante:

* Dribbling;
* Agility;
* Ball Control;
* Balance.

vs

Defensor:

* Standing Tackle;
* Defensive Awareness;
* Agility;
* Strength.

O vencedor define o resultado.

---

# 12.13 Proteção da Bola

Nem sempre o objetivo é avançar.

Às vezes a melhor ação é proteger.

Essa ação é comum quando:

* o jogador espera apoio;
* o time quer manter a posse;
* existe muita pressão.

Principais atributos:

* Strength;
* Balance;
* Ball Control;
* Composure.

---

# 12.14 Perda da Posse

Uma tentativa malsucedida pode gerar:

* desarme;
* interceptação;
* bola dividida;
* falta;
* rebote.

Cada resultado gera eventos específicos.

---

# 12.15 Estatísticas

O sistema registra:

* conduções;
* metros percorridos com bola;
* dribles tentados;
* dribles certos;
* perdas de posse;
* faltas sofridas.

---

# 12.16 Integração

O Dribbling System utiliza:

* Utility AI;
* Movement Engine;
* Probability Engine;
* Ball Engine;
* Sistema de Eventos.

---

# 12.17 Regras Arquiteturais

* Condução e drible são ações distintas.
* Nenhum jogador dribla automaticamente.
* Toda tentativa depende do contexto.
* Toda tentativa gera um duelo.
* Toda perda de posse gera evento.

---

# 12.18 Eventos

O sistema pode gerar:

```text
BALL_CARRY_START

BALL_CARRY_END

DRIBBLE_START

DRIBBLE_SUCCESS

DRIBBLE_FAILED

DISPOSSESSED

FOUL_WON

TACKLED

LOOSE_BALL
```

---

# 12.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `CarryAction`.
* [ ] Criar classe `DribbleAction`.

## IA

* [ ] Calcular Carry Score.
* [ ] Calcular Dribble Score.
* [ ] Escolher categoria de drible.

## Movimento

* [ ] Integrar com Movement Engine.
* [ ] Atualizar trajetória durante a condução.

## Resolução

* [ ] Implementar duelo atacante × defensor.
* [ ] Detectar perdas de posse.
* [ ] Detectar faltas.

## Estatísticas

* [ ] Registrar conduções.
* [ ] Registrar dribles.
* [ ] Registrar perdas de posse.

## Debug

* [ ] Exibir Carry Score.
* [ ] Exibir Dribble Score.
* [ ] Registrar motivo da decisão.

---

# 12.20 Conclusão

O Sistema de Condução e Drible permite que diferentes estilos de jogadores emerjam naturalmente a partir dos atributos e das funções táticas. Um ponta veloz com alto Dribbling e função **Inside Forward** tenderá a conduzir e enfrentar defensores com frequência, enquanto um volante com atributos de passe e função **Holding Midfielder** preferirá proteger a bola e distribuir o jogo. Nenhum comportamento é roteirizado; ele surge da interação entre contexto, IA e características do jogador.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma melhoria importante em relação ao EA FC.

No EA FC, muitas vezes o drible é tratado como uma ação isolada. No **Fut Simulator**, a condução e o drible devem formar uma **ação contínua**.

Exemplo:

```text
Recepção
        ↓
Condução
        ↓
Mudança de direção
        ↓
Supera marcador
        ↓
Continua conduzindo
        ↓
Passe
```

Ou:

```text
Recepção
        ↓
Condução
        ↓
Enfrenta marcador
        ↓
Perde a posse
```

Ou seja, **driblar não encerra a jogada**. O drible é apenas um momento dentro de uma sequência contínua de condução. Isso deixa a Match Engine muito mais natural, elimina transições artificiais entre ações e facilita a criação de jogadas fluidas, principalmente no modo de visualização 2D. Essa decisão também reduz a quantidade de estados na engine e simplifica bastante a implementação.

