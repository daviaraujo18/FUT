Perfeito. Até aqui nós construímos o "cérebro" e o "corpo" da Match Engine.

Agora falta o sistema que conecta tudo isso.

Até esse momento, um jogador pode:

* perceber o jogo;
* pensar;
* calcular Utility;
* mover-se;
* chutar;
* passar;
* interagir com a bola.

Mas ainda não definimos **as próprias ações**.

Ou seja:

> **O que um jogador realmente pode fazer durante uma partida?**

Esse será, provavelmente, um dos maiores capítulos da documentação.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 009

**Título:** Sistema de Ações (Action Engine)

---

# 9.1 Objetivo

Este documento define todas as ações que um jogador pode executar durante uma partida.

Uma ação representa uma intenção escolhida pela Utility AI e executada pela Match Engine.

Toda interação do jogador com o jogo acontece através de ações.

---

# 9.2 Filosofia

No Fut Simulator, jogadores **não executam comandos**.

Eles executam **ações inteligentes**.

Exemplo.

O jogador não recebe:

> Passe.

Ele recebe:

> Executar um passe rasteiro para o volante livre utilizando o pé dominante.

Ou:

> Conduzir em velocidade pelo corredor interno.

Quanto mais específica a ação, mais rica será a simulação.

---

# 9.3 Fluxo

```text
Perception

↓

Utility AI

↓

Escolha da Ação

↓

Action Engine

↓

Probability Engine

↓

Ball Engine

↓

Evento
```

O Action Engine é responsável apenas pela execução lógica.

---

# 9.4 Estrutura de uma Ação

Toda ação possui a mesma estrutura.

```yaml
Action

id

tipo

executor

alvo

destino

contexto

atributos

probabilidade

resultado
```

---

# 9.5 Estados da Ação

```text
CRIADA

↓

VALIDADA

↓

EXECUTANDO

↓

FINALIZADA
```

Caso seja interrompida:

```text
CANCELADA
```

---

# 9.6 Categorias

Todas as ações pertencem a uma categoria.

## Com bola

* Passe curto
* Passe médio
* Passe longo
* Bola enfiada
* Virada de jogo
* Cruzamento alto
* Cruzamento rasteiro
* Condução
* Drible
* Proteção
* Finalização
* Cabeceio
* Chute colocado
* Chute forte

---

## Sem bola

* Aproximar
* Abrir corredor
* Atacar profundidade
* Oferecer apoio
* Recuar
* Pressionar
* Cobrir
* Marcar
* Fechar linha
* Recuperar posição

---

## Defensivas

* Carrinho
* Bote
* Interceptação
* Corte
* Bloqueio
* Disputa aérea

---

## Goleiro

* Defesa
* Encaixe
* Espalma
* Soco
* Reposição curta
* Reposição longa

---

# 9.7 Pré-condições

Toda ação possui requisitos.

Exemplo.

Passe.

Necessário:

* possuir bola.

---

Drible.

Necessário:

* possuir bola;
* existir espaço mínimo.

---

Carrinho.

Necessário:

* adversário próximo;
* bola disputável.

---

# 9.8 Alvos

Algumas ações possuem alvo.

Exemplo.

Passe.

↓

Companheiro.

---

Marcação.

↓

Adversário.

---

Cobertura.

↓

Companheiro.

---

Outras não.

Exemplo.

Condução.

↓

Destino apenas.

---

# 9.9 Duração

Nem toda ação termina no mesmo Tick.

Exemplos.

Passe.

↓

Instantâneo.

---

Condução.

↓

Diversos Ticks.

---

Pressão.

↓

Enquanto existir contexto.

---

Marcação.

↓

Contínua.

---

# 9.10 Cancelamento

Uma ação pode ser interrompida.

Exemplo.

Jogador decide conduzir.

Durante a condução.

↓

Perde a bola.

↓

Ação cancelada.

↓

Nova decisão.

---

# 9.11 Prioridade

Existem ações prioritárias.

Exemplo.

Receber bola.

Sempre possui prioridade sobre:

* movimentação.

---

Interceptação.

Possui prioridade sobre:

* cobertura.

---

Finalização.

Possui prioridade sobre:

* condução.

---

# 9.12 Encadeamento

Uma ação pode iniciar outra.

Exemplo.

```text
Recepção

↓

Condução

↓

Passe

↓

Finalização
```

Isso gera sequências naturais de jogadas.

---

# 9.13 Ações Contínuas

Algumas ações permanecem ativas.

Exemplos.

* Marcação
* Cobertura
* Pressão
* Proteção

Enquanto o contexto existir.

---

# 9.14 Cooldown Natural

Algumas ações não podem ser repetidas imediatamente.

Exemplo.

Carrinho.

↓

Necessita recuperação.

---

Mudança brusca de direção.

↓

Pequeno tempo de estabilização.

---

Sprint máximo.

↓

Redução temporária da aceleração.

---

# 9.15 Compatibilidade

Nem toda posição executa todas as ações.

Exemplo.

Goleiro.

↓

Nunca realiza carrinho ofensivo.

---

Centroavante.

↓

Raramente executa cobertura defensiva profunda.

---

# 9.16 Integração

O Action Engine conversa diretamente com:

* Utility AI
* Probability Engine
* Movement Engine
* Ball Engine
* Event Engine

Ele nunca altera o placar.

---

# 9.17 Debug

Cada ação gera um registro.

Exemplo.

```text
Jogador

Vini Jr

Ação

Drible

Destino

Corredor interno

Score

92

Chance

74%

Resultado

Sucesso
```

Isso será essencial para balanceamento.

---

# 9.18 Regras Arquiteturais

* Toda ação nasce da Utility AI.
* Toda ação possui contexto.
* Toda ação gera evento.
* Nenhuma ação ignora atributos.
* Nenhuma ação altera diretamente o estado da partida.

---

# 9.19 Checklist

## Núcleo

* [ ] Criar classe `Action`.
* [ ] Criar sistema de estados.
* [ ] Implementar ciclo de vida.

## Categorias

* [ ] Ações ofensivas.
* [ ] Ações defensivas.
* [ ] Ações do goleiro.
* [ ] Ações sem bola.

## Integração

* [ ] Integrar com Utility AI.
* [ ] Integrar com Probability Engine.
* [ ] Integrar com Ball Engine.
* [ ] Integrar com Event Engine.

## Debug

* [ ] Registrar todas as ações.

---

# 9.20 Conclusão

O Action Engine é a camada que transforma decisões abstratas em comportamentos concretos. Ele padroniza todas as interações dos jogadores com a partida, permitindo que novas ações sejam adicionadas no futuro sem modificar a arquitetura principal da Match Engine.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma alteração em relação ao que discutimos anteriormente.

Em vez de tratar "Passe Curto", "Passe Longo", "Bola Enfiada", "Cruzamento" e "Lançamento" como ações completamente diferentes, eu criaria um **sistema de ações parametrizadas**.

Por exemplo:

```yaml
Action:
  type: PASS

Parâmetros:
  trajectory: Ground
  distance: Short
  target: Player 8
  risk: Medium
  speed: High
```

Ou:

```yaml
Action:
  type: PASS

Parâmetros:
  trajectory: Air
  distance: Long
  target: Space
  curve: High
```

Da mesma forma, uma finalização poderia ser uma única ação (`SHOT`) com parâmetros como tipo do chute, força, efeito e alvo.

Isso reduz drasticamente a quantidade de código duplicado, facilita o balanceamento e torna muito mais simples adicionar novos comportamentos no futuro. Em vez de criar dezenas de ações específicas, teremos um conjunto pequeno de ações altamente configuráveis, o que combina perfeitamente com a arquitetura modular que estamos construindo para o Fut Simulator.

