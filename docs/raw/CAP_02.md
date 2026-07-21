# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)
**Documento:** Capítulo 002
**Título:** Campo de Jogo (Field System)

---

# 2.1 Objetivo

Este documento define como o campo de futebol é representado dentro da Match Engine.

O campo não é apenas um cenário visual.

Ele é um componente ativo da IA, responsável por influenciar movimentações, decisões, posicionamentos, linhas de passe, coberturas e criação de espaços.

Todas as decisões dos jogadores utilizam o Campo como referência.

---

# 2.2 Filosofia

O Fut Simulator **não trabalha com coordenadas apenas para renderização**.

Cada posição do campo possui significado tático.

Quando um jogador ocupa determinada região, ele altera:

* linhas de passe;
* espaços livres;
* marcação adversária;
* profundidade;
* compactação;
* pressão.

O campo é um elemento estratégico.

---

# 2.3 Sistema de Coordenadas

A Match Engine utiliza um plano cartesiano bidimensional.

```text
          Y
          ↑

 0 ─────────────────────────► X

```

Origem:

```text
(0,0)
```

O eixo X representa o comprimento.

O eixo Y representa a largura.

---

## Convenção

Mandante ataca para a direita.

```text
Casa

◄──────────── Campo ────────────►

Visitante
```

No segundo tempo os lados são invertidos.

---

# 2.4 Dimensões Lógicas

Visualmente o campo pode possuir qualquer tamanho.

Internamente ele será normalizado.

```text
Comprimento

0 → 100

Largura

0 → 100
```

Assim:

```text
Gol esquerdo

X = 0

Centro

X = 50

Gol direito

X = 100
```

---

# 2.5 Estrutura do Campo

```text
┌────────────────────────────────────┐

 Área Defesa

 Meio Defensivo

 Meio Campo

 Meio Ofensivo

 Área Ataque

└────────────────────────────────────┘
```

Essas regiões servem apenas como agrupamentos.

A IA utilizará subdivisões menores.

---

# 2.6 Sistema de Zonas

O campo será dividido em **40 zonas táticas**.

Essa divisão é suficiente para representar o futebol moderno sem tornar a IA excessivamente complexa.

Divisão:

```text
8 colunas

×

5 linhas

=

40 zonas
```

---

## Exemplo

```text
+----+----+----+----+----+----+----+----+

|01|02|03|04|05|06|07|08|

+----+----+----+----+----+----+----+----+

|09|10|11|12|13|14|15|16|

+----+----+----+----+----+----+----+----+

|17|18|19|20|21|22|23|24|

+----+----+----+----+----+----+----+----+

|25|26|27|28|29|30|31|32|

+----+----+----+----+----+----+----+----+

|33|34|35|36|37|38|39|40|

+----+----+----+----+----+----+----+----+
```

Cada zona possui identidade tática.

---

# 2.7 Macrozonas

Além das zonas individuais, o campo é dividido em grandes regiões.

## Defesa

Primeiros 30% do campo.

Objetivos:

* proteger o gol;
* iniciar construção.

---

## Meio

Região central.

Objetivos:

* circulação;
* criação;
* controle.

---

## Ataque

Últimos 30%.

Objetivos:

* romper linhas;
* finalizar.

---

# 2.8 Corredores

Horizontalmente o campo é dividido em cinco corredores.

```text
Linha lateral

Corredor esquerdo

Meio-esquerda

Centro

Meio-direita

Corredor direito

Linha lateral
```

Esses corredores são extremamente importantes.

Jogadores com funções diferentes ocupam corredores diferentes.

Exemplos:

Wing Back:

↓

Corredor lateral.

---

Inside Forward:

↓

Meio-esquerda.

---

Wide Playmaker:

↓

Lateral.

---

False 9:

↓

Centro.

---

# 2.9 Espaços Prioritários

Nem todas as regiões possuem o mesmo valor.

A Match Engine atribui pesos táticos.

Exemplo.

```text
Área pequena

★★★★★

Marca do pênalti

★★★★★

Entrada da área

★★★★☆

Laterais defensivas

★★☆☆☆

Escanteio ofensivo

★★★☆☆
```

Esses pesos influenciam decisões.

---

# 2.10 Linhas

O campo possui linhas virtuais.

Linha defensiva.

Linha do meio.

Linha ofensiva.

Linha de impedimento.

Linha da bola.

Cada uma será recalculada constantemente.

---

# 2.11 Distâncias

Toda decisão considera distâncias reais.

Exemplos.

Passe.

↓

Distância ao receptor.

---

Finalização.

↓

Distância ao gol.

---

Marcação.

↓

Distância ao adversário.

---

Cobertura.

↓

Distância ao companheiro.

---

# 2.12 Área de Influência

Cada jogador exerce influência ao seu redor.

Essa influência varia conforme:

* posição;
* velocidade;
* direção;
* atributo físico;
* atributo aceleração.

Quanto maior a influência, maior a capacidade de:

* pressionar;
* interceptar;
* disputar.

---

# 2.13 Espaço Livre

A Match Engine calcula continuamente:

Espaço livre.

Espaço ocupado.

Espaço ameaçado.

Espaço controlado.

Essas informações alimentam a Utility AI.

---

# 2.14 Linhas de Passe

Entre dois jogadores existe uma linha virtual.

A IA verifica:

* adversários próximos;
* possibilidade de interceptação;
* distância;
* ângulo.

Cada linha recebe uma nota de risco.

---

# 2.15 Ângulos

Toda ação considera ângulo.

Exemplo.

Passe.

↓

Quanto menor o giro necessário, maior a velocidade da execução.

---

Finalização.

↓

Quanto melhor o ângulo para o gol, maior a qualidade esperada.

---

Cruzamento.

↓

Ângulo influencia precisão.

---

# 2.16 Zona de Pressão

Cada equipe possui uma região onde tende a pressionar.

Essa região depende da Visão Tática.

Exemplo.

Gegenpress.

↓

Pressão alta.

---

Park the Bus.

↓

Pressão baixa.

---

Balanced.

↓

Pressão intermediária.

---

# 2.17 Compactação

O campo nunca será ocupado aleatoriamente.

Cada equipe mantém:

* largura;
* profundidade;
* distância entre linhas.

Esses parâmetros são definidos pela visão tática.

---

# 2.18 Campo e Utility AI

Toda decisão recebe informações do campo.

Exemplo.

```text
LW

↓

Espaço livre?

SIM

↓

Marcador distante?

SIM

↓

Corredor interno aberto?

SIM

↓

Utility do drible aumenta.
```

Outro exemplo.

```text
CAM

↓

Linha de passe bloqueada?

SIM

↓

Utility do passe diminui.
```

---

# 2.19 Eventos Relacionados ao Campo

O Campo não gera eventos.

Entretanto, altera a probabilidade de todos eles.

Exemplo.

```text
Passe

↓

Zona congestionada

↓

Chance de erro aumenta.
```

---

```text
Finalização

↓

Área pequena

↓

Chance de gol aumenta.
```

---

# 2.20 Regras Arquiteturais

Durante toda a implementação deverão ser respeitadas as seguintes regras:

* O campo é sempre normalizado entre 0 e 100.
* Toda decisão deve considerar a zona ocupada.
* Toda movimentação altera o World State.
* As linhas de passe são recalculadas continuamente.
* A área de influência dos jogadores é dinâmica.
* Nenhuma decisão pode ignorar o contexto espacial.

---

# 2.21 Expansões Futuras

O sistema foi projetado para suportar:

* clima;
* gramado pesado;
* vento;
* altitude;
* qualidade do campo;
* diferentes dimensões de estádio.

Esses elementos modificarão apenas parâmetros do Campo, sem alterar a Match Engine.

---

# 2.22 Checklist de Implementação

## Sistema de Coordenadas

* [ ] Criar plano cartesiano normalizado (0–100).
* [ ] Implementar inversão de lados no intervalo.

## Campo

* [ ] Criar objeto `Field`.
* [ ] Definir dimensões lógicas.

## Zonas

* [ ] Implementar grade 8×5.
* [ ] Mapear cada zona.

## Corredores

* [ ] Implementar cinco corredores horizontais.

## Linhas

* [ ] Calcular linha da bola.
* [ ] Calcular linha defensiva.
* [ ] Calcular linha ofensiva.
* [ ] Calcular linha de impedimento.

## Espaço

* [ ] Implementar áreas de influência.
* [ ] Detectar espaços livres.
* [ ] Detectar congestionamentos.

## Utility AI

* [ ] Integrar informações espaciais às decisões.

---

# 2.23 Conclusão

O Campo é muito mais do que o local onde a partida acontece. Ele é um componente inteligente da Match Engine, responsável por fornecer contexto espacial para todas as decisões dos jogadores.

A partir do próximo capítulo (**Capítulo 003 — Match Loop**), definiremos o funcionamento interno da simulação: como o relógio avança, como cada *tick* é processado e em que ordem a IA percebe o ambiente, toma decisões e executa ações. Esse será o documento que transformará toda a arquitetura definida até aqui em uma simulação viva e contínua.

