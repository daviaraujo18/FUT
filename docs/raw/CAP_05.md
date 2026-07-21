Acho que aqui vale uma mudança na estrutura da GDS.

O Capítulo 005 **não deveria ser "Sistema de Probabilidades"**.

Nós percebemos, durante nossas conversas, que antes da IA calcular qualquer score, ela precisa saber **o que ela consegue enxergar**.

Isso muda completamente a qualidade da Match Engine.

Então eu faria:

> **Capítulo 005 — Sistema de Percepção (Perception System)**

E depois:

> Capítulo 006 — Sistema de Probabilidades.

Essa ordem faz mais sentido arquiteturalmente.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 005

**Título:** Sistema de Percepção (Perception System)

---

# 5.1 Objetivo

Este documento define como um jogador percebe o ambiente ao seu redor antes de tomar qualquer decisão.

A Utility AI nunca utiliza diretamente o World State completo.

Ela utiliza uma interpretação desse estado construída pelo Sistema de Percepção.

O objetivo é aproximar a tomada de decisão do comportamento observado em jogadores reais.

---

# 5.2 Filosofia

No Fut Simulator, jogadores não "enxergam tudo".

Eles interpretam o jogo a partir de informações disponíveis naquele instante.

Isso significa que uma boa decisão depende de duas etapas distintas:

1. Perceber corretamente.
2. Decidir corretamente.

Mesmo um jogador extremamente técnico pode tomar uma decisão ruim se perceber poucas opções.

---

# 5.3 Fluxo Geral

```text
World State

↓

Perception System

↓

Context Builder

↓

Utility AI

↓

Escolha da ação
```

O Sistema de Percepção é responsável por transformar milhares de informações do World State em um conjunto reduzido de dados relevantes para aquele jogador.

---

# 5.4 Fontes de Informação

Cada jogador percebe continuamente:

### Bola

* posição;
* velocidade;
* direção;
* altura;
* último toque;
* posse.

---

### Companheiros

Para cada companheiro:

* posição;
* velocidade;
* direção;
* função tática;
* distância;
* disponibilidade para passe.

---

### Adversários

Para cada adversário:

* posição;
* distância;
* direção;
* velocidade;
* pressão exercida.

---

### Campo

O jogador percebe:

* zona atual;
* corredor ocupado;
* distância ao gol;
* espaço livre;
* linhas de passe;
* compactação das equipes.

---

### Partida

Também são percebidos:

* placar;
* minuto;
* tempo restante;
* competição;
* necessidade de atacar ou defender.

---

# 5.5 Espaço Livre

O Sistema calcula continuamente o espaço disponível ao redor do jogador.

Esse espaço recebe uma classificação.

| Estado               | Significado                |
| -------------------- | -------------------------- |
| Livre                | Nenhum adversário próximo  |
| Parcialmente ocupado | Um marcador próximo        |
| Congestionado        | Dois ou mais marcadores    |
| Fechado              | Sem rota segura disponível |

Esse dado influencia fortemente a Utility AI.

---

# 5.6 Pressão

Cada jogador possui um nível de pressão instantâneo.

A pressão é determinada por:

* quantidade de adversários próximos;
* distância dos marcadores;
* direção dos marcadores;
* velocidade de aproximação.

Exemplo.

```text
Sem pressão

↓

Leve pressão

↓

Pressão média

↓

Alta pressão

↓

Pressão extrema
```

Quanto maior a pressão:

* menor tendência ao drible;
* maior tendência ao passe rápido;
* maior risco de erro técnico.

---

# 5.7 Linhas de Passe

Antes de cada decisão, o jogador avalia todos os companheiros.

Cada linha de passe recebe uma nota.

Critérios:

* distância;
* ângulo;
* interceptação possível;
* velocidade da bola;
* pressão no receptor.

Exemplo.

| Jogador      | Score |
| ------------ | ----: |
| LD           |    94 |
| Volante      |    87 |
| Centroavante |    42 |

A Utility AI utilizará essas notas.

---

# 5.8 Linhas de Condução

Também são avaliados corredores disponíveis para conduzir a bola.

Cada direção recebe um score.

Exemplo.

```text
Frente

82

Diagonal esquerda

91

Diagonal direita

63

Lateral

55

Voltar

41
```

Se não existir corredor livre, conduzir perde prioridade.

---

# 5.9 Distância ao Gol

O sistema calcula:

* distância absoluta;
* ângulo;
* quantidade de defensores;
* qualidade da posição.

Essas informações alimentam:

* finalização;
* passe;
* cruzamento.

---

# 5.10 Espaços Atacáveis

O Sistema identifica espaços promissores.

Exemplos.

* profundidade atrás da defesa;
* corredor lateral vazio;
* meia-lua livre;
* segundo pau livre.

Esses espaços aumentam a atratividade de determinadas ações.

---

# 5.11 Estado Defensivo

Sem a bola, cada jogador percebe:

* quem está marcando;
* quem precisa marcar;
* linha defensiva;
* cobertura;
* jogador mais perigoso.

Essas informações alimentam decisões defensivas.

---

# 5.12 Prioridade de Informação

Nem todas as informações possuem o mesmo peso.

Prioridade:

1. Bola
2. Pressão imediata
3. Companheiros livres
4. Adversários próximos
5. Espaços livres
6. Contexto da partida

Assim evitamos decisões irreais.

---

# 5.13 Atualização

A percepção é recalculada a cada Tick.

Nenhuma informação é reutilizada entre Ticks.

Isso garante que mudanças rápidas no jogo sejam imediatamente refletidas na IA.

---

# 5.14 Construção do Contexto

Após coletar todas as informações, o sistema gera um objeto Context.

Exemplo.

```yaml
Possui bola: Sim

Pressão: Alta

Companheiro livre: LD

Linha de passe: Boa

Corredor livre: Não

Distância ao gol: 29 m

Placar: Perdendo

Minuto: 86
```

Esse Context é enviado para a Utility AI.

---

# 5.15 Exemplo Completo

Inside Forward recebe a bola.

O Sistema identifica:

* corredor interno livre;
* lateral adversário distante;
* volante cobrindo;
* centroavante atacando profundidade.

Resultado:

Contexto:

```text
Passe:

81

Condução:

86

Drible:

84

Finalização:

49
```

A IA provavelmente conduzirá.

---

# 5.16 Princípios

O Sistema de Percepção segue cinco princípios:

### Localidade

O jogador reage principalmente ao que acontece ao seu redor.

---

### Atualização

Todas as informações são renovadas a cada Tick.

---

### Objetividade

O sistema nunca "interpreta".

Ele apenas mede.

---

### Neutralidade

A percepção é igual para todos.

As diferenças surgem dos atributos e da IA.

---

### Escalabilidade

Novas informações poderão ser adicionadas futuramente.

Exemplos:

* clima;
* fadiga;
* moral;
* torcida;
* PlayStyles.

---

# 5.17 Interface com a Utility AI

O Sistema de Percepção nunca toma decisões.

Ele apenas entrega informações.

A Utility AI continua sendo a única responsável por decidir a ação.

---

# 5.18 Checklist de Implementação

### World State

* [ ] Integrar leitura do estado global.

### Bola

* [ ] Detectar posição.
* [ ] Detectar direção.
* [ ] Detectar velocidade.

### Espaço

* [ ] Calcular espaços livres.
* [ ] Detectar congestionamentos.

### Pressão

* [ ] Implementar cálculo de pressão.

### Linhas

* [ ] Avaliar linhas de passe.
* [ ] Avaliar linhas de condução.

### Context Builder

* [ ] Gerar objeto `Context`.

### Integração

* [ ] Enviar Context para a Utility AI.

---

# 5.19 Conclusão

O Sistema de Percepção atua como os "olhos" da Match Engine. Ele converte o estado bruto da partida em informações úteis para a Utility AI, garantindo que as decisões dos jogadores sejam baseadas em contexto real e não em regras fixas.

Ao separar percepção e decisão, o Fut Simulator ganha uma arquitetura mais modular, explicável e preparada para futuras expansões, como fadiga, moral, clima e PlayStyles.

---

## 📌 Nota do Arquiteto

Quero registrar uma decisão importante da arquitetura: **não vamos tentar simular limitações humanas de visão ou reação** (como um jogador "não ver" alguém atrás dele). Isso adicionaria muita complexidade com pouco ganho para um simulador de gerenciamento. O Sistema de Percepção representa uma **abstração tática**, não uma simulação biológica.

Assim, a IA sempre terá acesso ao estado relevante da partida, mas transformará essas informações em decisões por meio dos atributos, funções táticas e contexto. Isso mantém o jogo inteligente, previsível para debug e muito mais simples de balancear. Acho que esse compromisso entre realismo e engenharia é o melhor caminho para o Fut Simulator.

