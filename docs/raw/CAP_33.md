Perfeito. Como eliminamos toda a parte de gerenciamento, o próximo passo lógico é definir **como os times são montados antes de uma partida**.

Até agora sabemos que existem:

* formações;
* visões táticas;
* funções táticas;
* atributos;
* Draft.

Mas ainda falta documentar **como tudo isso vira uma equipe pronta para entrar em campo**.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 033

**Título:** Team Setup System (Sistema de Configuração da Equipe)

---

# 33.1 Objetivo

Este documento define como uma equipe é configurada antes do início de uma partida.

O Team Setup System é responsável por organizar:

* escalação;
* formação;
* visão tática;
* funções táticas;
* capitão;
* cobradores;
* banco de reservas.

Ao final desse processo, a Match Engine recebe uma equipe completamente configurada.

---

# 33.2 Filosofia

Toda equipe entra em campo com uma identidade.

Essa identidade é definida por três níveis.

```text
Escalação

↓

Formação

↓

Visão Tática

↓

Funções Táticas

↓

Match Engine
```

A Match Engine nunca escolhe jogadores ou formações.

Ela apenas executa a partida.

---

# 33.3 Fluxo Geral

```text
Equipe

↓

Selecionar Titulares

↓

Selecionar Banco

↓

Escolher Formação

↓

Escolher Visão Tática

↓

Aplicar Funções Táticas

↓

Escolher Capitão

↓

Escolher Cobradores

↓

Pronto para jogar
```

---

# 33.4 Escalação

Cada equipe possui:

* 11 titulares;
* banco de reservas.

Nenhum jogador pode ocupar duas vagas simultaneamente.

---

# 33.5 Formação

A formação determina apenas o posicionamento inicial.

Exemplos.

* 4-3-3
* 4-2-3-1
* 4-4-2
* 3-5-2
* 5-3-2

Durante a partida, os jogadores podem abandonar essas posições conforme a Utility AI.

---

# 33.6 Visão Tática

Cada equipe utiliza uma única visão tática.

Exemplos.

* Standard
* Tiki-Taka
* Gegenpress
* Counter Attack
* Wing Play
* Long Ball

A visão tática altera automaticamente as funções individuais dos jogadores.

---

# 33.7 Funções Táticas

Cada jogador recebe exatamente uma função.

Exemplos.

Centroavante.

* Advanced Forward
* False 9
* Target Forward
* Poacher

Volante.

* Holding
* Deep Lying Playmaker
* Box-to-Box

Lateral.

* Fullback
* Wingback
* Inverted Fullback

Essas funções são responsáveis pelo comportamento da IA.

---

# 33.8 Capitão

O capitão é definido antes da partida.

Inicialmente sua função será apenas representativa.

No futuro poderá influenciar:

* cobranças de pênalti;
* organização da equipe;
* liderança (expansão futura).

---

# 33.9 Cobradores

Antes da partida são definidos:

* pênaltis;
* faltas diretas;
* faltas laterais;
* escanteios pela direita;
* escanteios pela esquerda.

O sistema seleciona automaticamente o melhor jogador para cada função com base nos atributos.

O usuário poderá alterar essas escolhas.

---

# 33.10 Banco de Reservas

Os reservas permanecem disponíveis durante toda a partida.

O sistema registra:

* posição principal;
* posições secundárias;
* funções compatíveis.

Isso auxilia a IA e o usuário nas substituições.

---

# 33.11 Alterações Pré-Partida

Antes do apito inicial, o jogador poderá modificar livremente:

* formação;
* titulares;
* reservas;
* visão tática;
* funções táticas;
* capitão;
* cobradores.

Após o início da partida, apenas alterações permitidas pelas regras do jogo poderão ser realizadas.

---

# 33.12 Validação

Antes de iniciar a partida, o sistema verifica:

* 11 titulares definidos;
* goleiro presente;
* formação válida;
* funções atribuídas;
* banco preenchido.

Caso alguma condição não seja atendida, a partida não é iniciada.

---

# 33.13 Integração

O Team Setup System comunica-se com:

* Draft System;
* Match Controller;
* Utility AI;
* Set Pieces System;
* Statistics System.

---

# 33.14 Regras Arquiteturais

* Toda partida exige uma equipe válida.
* Cada jogador possui apenas uma função tática ativa.
* Existe apenas uma visão tática por equipe.
* O Team Setup System encerra sua atuação quando a partida começa.
* A Match Engine apenas consome os dados gerados.

---

# 33.15 Eventos

```text
TEAM_SETUP_STARTED

LINEUP_SELECTED

FORMATION_SELECTED

TACTICAL_VISION_SELECTED

TACTICAL_ROLE_ASSIGNED

CAPTAIN_SELECTED

SET_PIECE_TAKERS_DEFINED

TEAM_SETUP_FINISHED
```

---

# 33.16 Checklist de Implementação

## Estrutura

* [ ] Criar classe `TeamSetupSystem`.
* [ ] Criar estrutura `Lineup`.
* [ ] Criar estrutura `MatchTeam`.

## Configuração

* [ ] Selecionar titulares.
* [ ] Selecionar reservas.
* [ ] Escolher formação.
* [ ] Aplicar visão tática.
* [ ] Aplicar funções táticas.

## Validação

* [ ] Verificar goleiro.
* [ ] Verificar 11 titulares.
* [ ] Verificar funções.
* [ ] Verificar cobradores.

## Debug

* [ ] Mostrar formação final.
* [ ] Mostrar funções de cada jogador.
* [ ] Mostrar cobradores.
* [ ] Mostrar validação da equipe.

---

# 33.17 Exemplo Completo

Situação.

O usuário terminou de montar seu time no modo Draft.

Fluxo.

```text
Draft Finalizado

↓

Team Setup System

↓

Escalação confirmada

↓

Formação: 4-3-3

↓

Visão Tática: Gegenpress

↓

Funções aplicadas

↓

Capitão: Gerson

↓

Cobradores definidos

↓

Validação concluída

↓

Equipe enviada para a Match Engine

↓

Início da partida
```

---

# 33.18 Conclusão

O Team Setup System é a ponte entre a montagem do elenco e a simulação da partida. Ele transforma um conjunto de jogadores em uma equipe organizada, garantindo que formação, visão tática, funções individuais e responsabilidades estejam corretamente definidas antes do início do jogo.

---

# 📌 Decisão arquitetural importante

Para manter a arquitetura limpa, **a Match Engine nunca poderá modificar a configuração da equipe**.

O fluxo será sempre:

```text
Draft ou Temporada

↓

Team Setup System

↓

MatchTeam (imutável)

↓

Match Engine
```

Durante a partida, apenas eventos como substituições, cartões vermelhos e mudanças táticas atualizam o estado da equipe. Isso mantém a separação entre **configuração pré-jogo** e **simulação**, reduz o acoplamento entre sistemas e facilita testes, depuração e futuras expansões do projeto.

