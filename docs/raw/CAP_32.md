Perfeito. Agora ficou muito mais claro o escopo do jogo.

O **Draft** será um dos modos principais, inspirado no **FUT Draft do EA FC**, mas adaptado à identidade do Fut Simulator:

* sem química;
* sem cartas especiais;
* sem versões IF, TOTY, etc.;
* apenas jogadores "base";
* elenco formado por escolhas sucessivas;
* foco total na simulação da partida.

Eu mudaria completamente o Capítulo 32.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 032

**Título:** Draft System (Sistema de Draft)

---

# 32.1 Objetivo

Este documento define o funcionamento do modo Draft do Fut Simulator.

O Draft permite que o jogador monte um elenco temporário através de escolhas sucessivas de atletas, formando uma equipe única para disputar uma competição.

O objetivo é criar partidas equilibradas e incentivar diferentes combinações táticas.

---

# 32.2 Filosofia

O Draft não busca montar o "melhor time possível".

Ele busca criar decisões interessantes.

Cada escolha deve representar uma troca entre:

* qualidade técnica;
* equilíbrio do elenco;
* funções táticas;
* formação escolhida.

Como não existe química, todas as decisões são exclusivamente futebolísticas.

---

# 32.3 Estrutura Geral

O Draft segue a seguinte sequência:

```text
Escolher Formação

↓

Gerar Capitão

↓

Escolher Capitão

↓

Gerar opções para cada posição

↓

Montar elenco

↓

Competição
```

---

# 32.4 Escolha da Formação

O Draft começa pela escolha da formação.

Exemplos:

* 4-3-3
* 4-2-3-1
* 4-4-2
* 3-5-2
* 4-1-2-1-2
* 5-2-3

Após escolhida, a formação permanece fixa durante todo o Draft.

Durante as partidas, o jogador poderá alterá-la normalmente, como em qualquer outro modo de jogo.

---

# 32.5 Escolha do Capitão

O primeiro jogador do elenco será o capitão.

O sistema apresenta cinco opções.

Exemplo:

```text
Opção 1

Arrascaeta

↓

Opção 2

Pedro

↓

Opção 3

Raphael Veiga

↓

Opção 4

Paulinho

↓

Opção 5

Gerson
```

Após a escolha, o restante do Draft continua normalmente.

O capitão não concede bônus de atributos.

Sua função é apenas representar a equipe.

---

# 32.6 Escolha por Posição

Cada posição da formação recebe uma rodada de escolhas.

Exemplo para Centroavante.

```text
Pedro

↓

Calleri

↓

Yuri Alberto

↓

Luciano

↓

Vegetti
```

O jogador escolhe apenas um.

Os demais são descartados.

---

# 32.7 Banco de Reservas

Após completar os titulares.

O Draft gera jogadores para o banco.

O banco pode conter atletas de qualquer posição, respeitando uma distribuição mínima.

Exemplo.

* 1 goleiro
* 2 defensores
* 2 meio-campistas
* 2 atacantes

O número total de reservas será definido posteriormente.

---

# 32.8 Geração das Opções

Cada rodada apresenta cinco jogadores.

O sistema utiliza pesos para equilibrar as escolhas.

Critérios.

* Overall
* Posição
* Popularidade (peso baixo)
* Diversidade
* Evitar repetições

O objetivo é evitar escolhas previsíveis.

---

# 32.9 Jogadores Disponíveis

Inicialmente.

O Draft utiliza apenas atletas do Campeonato Brasileiro.

Isso inclui jogadores pertencentes aos clubes disponíveis no jogo.

Clubes estrangeiros existirão apenas para compor competições internacionais, como a Libertadores, mas seus jogadores não entram no Draft.

---

# 32.10 Duplicatas

Um jogador só pode aparecer uma vez durante o Draft.

Após ser escolhido ou descartado, ele é removido da lista de candidatos daquela sessão.

Isso garante diversidade entre as escolhas.

---

# 32.11 Formação do Elenco

Ao final do Draft.

Cada equipe possui:

* titulares;
* banco de reservas;
* capitão;
* formação inicial.

Nenhum outro bônus é aplicado.

---

# 32.12 Alterações Durante a Competição

Após o Draft terminar.

O jogador poderá.

* alterar escalação;
* trocar titulares e reservas;
* modificar formação;
* alterar funções táticas;
* alterar visão tática.

O elenco permanece o mesmo.

---

# 32.13 Competições do Draft

O modo Draft utiliza torneios próprios.

Exemplos.

```text
Quartas

↓

Semifinal

↓

Final
```

Ou.

```text
Fase de grupos

↓

Semifinal

↓

Final
```

O formato poderá ser configurável.

---

# 32.14 IA Adversária

As equipes controladas pela IA utilizam exatamente o mesmo sistema de Draft.

Elas também:

* escolhem formação;
* escolhem jogadores;
* montam banco;
* disputam normalmente.

Nenhum elenco é montado manualmente.

---

# 32.15 Integração

O Draft System comunica-se com:

* Player Database
* Match Controller
* Competition System
* Statistics System
* Save System

---

# 32.16 Regras Arquiteturais

* Todo Draft começa pela escolha da formação.
* Cada rodada apresenta cinco opções.
* Um jogador não pode aparecer duas vezes na mesma sessão.
* Não existe química.
* Não existem cartas especiais.
* Todos os jogadores possuem seus atributos base.
* O Draft gera apenas o elenco; a Match Engine permanece inalterada.

---

# 32.17 Eventos

```text
DRAFT_STARTED

FORMATION_SELECTED

CAPTAIN_SELECTED

PLAYER_OPTIONS_GENERATED

PLAYER_SELECTED

BENCH_COMPLETED

DRAFT_FINISHED

DRAFT_MATCH_STARTED
```

---

# 32.18 Checklist de Implementação

## Estrutura

* [ ] Criar classe `DraftSystem`.
* [ ] Criar gerador de opções.
* [ ] Criar gerenciador de escolhas.

## Geração

* [ ] Selecionar formação.
* [ ] Gerar capitão.
* [ ] Gerar titulares.
* [ ] Gerar banco.

## IA

* [ ] Implementar Draft automático para equipes da IA.
* [ ] Balancear distribuição de posições.

## Integração

* [ ] Integrar Competition System.
* [ ] Integrar Save System.
* [ ] Integrar Match Controller.

## Debug

* [ ] Mostrar jogadores disponíveis.
* [ ] Mostrar jogadores removidos da pool.
* [ ] Mostrar histórico das escolhas.

---

# 32.19 Exemplo Completo

Situação.

O jogador inicia um novo Draft.

Fluxo.

```text
Selecionar formação

↓

4-3-3

↓

Escolher capitão

↓

Arrascaeta

↓

Escolher goleiro

↓

Weverton

↓

Escolher lateral direito

↓

Mayke

↓

...

↓

Completar titulares

↓

Gerar banco

↓

Draft finalizado

↓

Iniciar competição
```

---

# 32.20 Conclusão

O Draft System oferece uma forma rápida e estratégica de montar equipes sem depender de mercado de transferências ou gerenciamento de clubes. Ao eliminar química e cartas especiais, o foco passa a ser exclusivamente a qualidade dos jogadores, o equilíbrio do elenco e as decisões táticas, reforçando a proposta do Fut Simulator de priorizar a simulação de futebol sobre elementos colecionáveis.

---

## 📌 Sugestão arquitetural

Eu faria **uma diferença importante em relação ao EA FC**.

Em vez de escolher jogadores por **posição fixa**, o Draft escolheria por **grupo de posições**.

Exemplo:

```text
Zagueiro

↓

5 opções

↓

Escolhe 1

↓

Ainda faltam 2 defensores

↓

Próxima rodada

↓

Lateral, Zagueiro ou Ala podem aparecer
```

Assim o Draft fica menos previsível e permite montar elencos mais variados. Como o seu jogo já possui **funções táticas** e jogadores capazes de atuar em múltiplas posições, essa abordagem aproveita melhor a flexibilidade da Match Engine e torna cada Draft realmente diferente do anterior.

