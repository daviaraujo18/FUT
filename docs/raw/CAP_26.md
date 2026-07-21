Perfeito. O Capítulo 25 definiu **quem interpreta as regras** (o árbitro). Agora o Capítulo 26 define **quais regras disciplinares existem**.

Apesar de parecer semelhante ao capítulo anterior, eles têm responsabilidades diferentes:

* **Capítulo 25:** o árbitro detecta e decide.
* **Capítulo 26:** define as infrações, punições e consequências.

Essa separação deixa a arquitetura muito mais limpa.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 026

**Título:** Sistema de Faltas, Cartões e Disciplina (Fouls & Discipline System)

---

# 26.1 Objetivo

Este documento define como as infrações são classificadas e quais punições são aplicadas durante uma partida.

O sistema controla:

* tipos de falta;
* vantagem disciplinar;
* cartões amarelos;
* cartões vermelhos;
* expulsões;
* suspensão do jogador durante a partida.

Ele não identifica as infrações.

Essa responsabilidade pertence ao **Referee System**.

---

# 26.2 Filosofia

Nem toda falta merece cartão.

Nem todo carrinho é falta.

A punição depende do contexto da jogada e da gravidade da infração.

O objetivo é reproduzir o comportamento real da arbitragem.

---

# 26.3 Fluxo Geral

```text
Evento

↓

Referee System

↓

Infração Confirmada

↓

Discipline System

↓

Classificar Gravidade

↓

Aplicar Punição

↓

Atualizar Match Controller
```

---

# 26.4 Tipos de Infração

As infrações são classificadas em cinco níveis.

### Contato Leve

Exemplo:

* empurrão leve;
* carga irregular.

Resultado:

* falta.

---

### Contato Imprudente

Exemplo:

* carrinho atrasado;
* entrada forte.

Resultado:

* falta;
* possível amarelo.

---

### Contato Temerário

Exemplo:

* entrada por trás;
* força excessiva.

Resultado:

* amarelo obrigatório.

---

### Jogo Brusco Grave

Exemplo:

* carrinho extremamente violento;
* risco à integridade física.

Resultado:

* vermelho direto.

---

### Conduta Antidesportiva

Exemplos:

* impedir ataque promissor;
* impedir oportunidade clara de gol;
* simulação (expansão futura).

Resultado:

* amarelo ou vermelho conforme o caso.

---

# 26.5 Cartão Amarelo

Um cartão amarelo pode ser aplicado por:

* entrada imprudente;
* impedir ataque promissor;
* reclamação (futuro);
* atraso de jogo (futuro);
* reincidência (futuro).

Após dois amarelos:

↓

Expulsão automática.

---

# 26.6 Cartão Vermelho

Pode ocorrer por:

* violência;
* impedir gol com falta;
* segundo amarelo;
* agressão (expansão futura).

O jogador deixa a partida imediatamente.

---

# 26.7 Expulsão

Após a expulsão:

```text
Jogador

↓

Sai do campo

↓

Não participa mais

↓

Equipe permanece com um jogador a menos
```

Não existe substituição para expulsos.

---

# 26.8 Jogador Expulso

O jogador mantém apenas informações estatísticas.

Ele deixa de participar de:

* Utility AI;
* Movement Engine;
* Ball Engine;
* Match Engine.

Permanece apenas nos registros da partida.

---

# 26.9 Vantagem Disciplinar

Caso exista vantagem:

```text
Falta

↓

Ataque continua

↓

Primeira paralisação

↓

Aplicar cartão
```

Assim como ocorre no futebol real.

---

# 26.10 Registro Disciplinar

Cada jogador possui durante a partida:

```text
Amarelos

Vermelho

Faltas cometidas

Faltas sofridas

Minuto da punição
```

Esses dados alimentam estatísticas e futuras suspensões.

---

# 26.11 Influência no Comportamento

Após receber amarelo, a Utility AI modifica levemente seu comportamento.

Exemplo:

* reduz agressividade em disputas;
* evita carrinhos de alto risco;
* prioriza contenção.

O objetivo é simular jogadores que evitam uma expulsão.

---

# 26.12 Faltas Táticas

Algumas funções táticas favorecem faltas estratégicas.

Exemplo:

Volante defensivo.

↓

Contra-ataque adversário.

↓

Utility AI pode considerar uma falta como melhor opção defensiva.

A decisão dependerá de:

* Aggression;
* contexto;
* risco disciplinar.

---

# 26.13 Estatísticas

O sistema registra:

* faltas cometidas;
* faltas sofridas;
* cartões amarelos;
* cartões vermelhos;
* expulsões;
* minuto da punição.

---

# 26.14 Integração

O Sistema Disciplinar comunica-se com:

* Referee System;
* Match Controller;
* Statistics System;
* Utility AI;
* Event Bus.

---

# 26.15 Regras Arquiteturais

* Apenas o Referee System pode solicitar punições.
* Apenas o Discipline System aplica cartões.
* Expulsões removem imediatamente o jogador da Match Engine.
* Dois amarelos resultam em vermelho automático.
* Todo cartão gera evento.

---

# 26.16 Eventos

```text
FOUL_COMMITTED

FOUL_SUFFERED

YELLOW_CARD

SECOND_YELLOW

RED_CARD

PLAYER_SENT_OFF

DISCIPLINE_UPDATED

PLAYER_SUSPENDED (temporadas)
```

---

# 26.17 Checklist de Implementação

## Estrutura

* [ ] Criar classe `DisciplineSystem`.
* [ ] Criar estrutura `PlayerDiscipline`.

## Regras

* [ ] Implementar classificação das infrações.
* [ ] Implementar cartões.
* [ ] Implementar expulsões.
* [ ] Implementar segundo amarelo.

## IA

* [ ] Reduzir agressividade após amarelo.
* [ ] Permitir faltas táticas em situações específicas.

## Estatísticas

* [ ] Registrar punições.
* [ ] Registrar minutos.
* [ ] Registrar reincidências.

## Debug

* [ ] Mostrar motivo da punição.
* [ ] Mostrar classificação da infração.
* [ ] Mostrar histórico disciplinar.

---

# 26.18 Exemplo Completo

Situação:

Minuto **74**.

O volante perde a bola e o adversário inicia um contra-ataque.

Fluxo:

```text
Utility AI

↓

Decide realizar falta tática

↓

Probability Engine

↓

Contato confirmado

↓

Referee System

↓

Falta

↓

Discipline System

↓

Ataque promissor impedido

↓

Cartão amarelo

↓

Tiro livre
```

Caso esse jogador já tivesse recebido um amarelo anteriormente:

```text
Segundo amarelo

↓

Cartão vermelho

↓

Expulsão

↓

Match Controller reorganiza a equipe com 10 jogadores
```

---

# 26.19 Suspensões (Temporadas)

O sistema já será preparado para integração com o modo temporada.

Ao final da partida, o histórico disciplinar será enviado ao sistema de competições.

Exemplos:

* 3 amarelos acumulados → suspensão por uma partida (conforme regulamento da competição).
* Vermelho direto → suspensão conforme a regra configurada da competição.
* Regras independentes para Brasileirão, Copa do Brasil e Libertadores.

Essas regras não ficam no Match Engine, mas no **Competition System**, que será documentado posteriormente.

---

# 26.20 Conclusão

O Sistema de Faltas, Cartões e Disciplina é responsável por transformar infrações em consequências esportivas. Ele mantém a partida fiel às regras do futebol, influencia o comportamento da IA após punições e prepara a integração com suspensões e regulamentos das competições.

---

# 📌 Decisão arquitetural importante

Eu faria uma melhoria em relação aos jogos atuais: **o histórico disciplinar influencia a tomada de decisão da IA em tempo real**.

Exemplo:

```text
Jogador sem cartão
        │
Aggression = 85
        │
Disputa forte = Score 82
```

Após receber amarelo:

```text
Jogador com cartão amarelo
        │
Aggression efetiva = 70
        │
Disputa forte = Score 61
Contenção = Score 83
```

Assim, a IA não apenas "sabe" que o jogador foi advertido; ela adapta seu comportamento de maneira natural. Volantes passam a evitar carrinhos desnecessários, zagueiros preferem temporizar em vez de fazer o bote, e atacantes podem explorar justamente o marcador amarelado. Isso cria partidas mais inteligentes e aproxima ainda mais o Fut Simulator do comportamento observado no futebol real.

