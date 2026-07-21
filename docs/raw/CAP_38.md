Perfeito. Neste ponto, toda a arquitetura principal do jogo está documentada. Agora vamos documentar o sistema que conecta tudo isso ao jogador: **a interface do usuário**.

Este capítulo não trata da parte gráfica (cores, botões ou layout), mas da organização das telas e da navegação do Fut Simulator.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 038

**Título:** User Interface System (Sistema de Interface do Usuário)

---

# 38.1 Objetivo

Este documento define todas as interfaces do Fut Simulator.

O sistema é responsável por permitir que o jogador:

* navegue pelos menus;
* inicie competições;
* monte equipes;
* configure táticas;
* acompanhe partidas;
* visualize estatísticas;
* gerencie saves.

A interface nunca altera diretamente a lógica do jogo.

Ela apenas envia comandos aos sistemas responsáveis.

---

# 38.2 Filosofia

A interface é apenas uma camada de apresentação.

Todo fluxo segue o modelo:

```text
Usuário

↓

Interface

↓

Sistema responsável

↓

Resposta

↓

Interface
```

Nenhuma tela possui regras de negócio.

---

# 38.3 Estrutura Geral

```text
Menu Principal

│

├── Nova Temporada

├── Draft

├── Carregar Jogo

├── Configurações

└── Créditos
```

Cada tela possui responsabilidade única.

---

# 38.4 Menu Principal

O menu principal oferece acesso para:

* Nova Temporada
* Novo Draft
* Carregar Save
* Configurações
* Sair

---

# 38.5 Tela de Temporadas

Nesta tela o jogador escolhe a competição.

Exemplos.

* Campeonato Brasileiro
* Copa do Brasil
* Libertadores

Ao selecionar uma competição, o sistema cria uma nova temporada.

---

# 38.6 Tela de Draft

O Draft possui seu próprio fluxo.

```text
Selecionar Formação

↓

Escolher Capitão

↓

Escolher Jogadores

↓

Confirmar Elenco

↓

Iniciar Competição
```

---

# 38.7 Tela de Configuração da Equipe

Antes de cada partida.

O jogador poderá alterar.

* escalação;
* formação;
* visão tática;
* funções táticas;
* capitão;
* cobradores.

Após confirmar.

O Team Setup System recebe essas informações.

---

# 38.8 Tela da Partida

Durante a partida serão exibidos.

```text
Placar

↓

Cronômetro

↓

Modo 2D ou Texto

↓

Eventos

↓

Controles
```

Também estarão disponíveis.

* pausa;
* velocidade;
* substituições;
* alterações táticas.

---

# 38.9 Tela Pós-Partida

Após o encerramento.

São apresentados.

* placar;
* estatísticas;
* notas;
* timeline dos eventos.

O usuário poderá seguir para a próxima rodada ou retornar ao menu da competição.

---

# 38.10 Tela de Classificação

Durante uma competição.

O jogador pode consultar.

* tabela;
* artilharia;
* assistências;
* resultados;
* próximas partidas.

---

# 38.11 Tela de Configurações

Configurações disponíveis.

* idioma;
* velocidade padrão;
* modo de visualização padrão;
* volume (quando existir áudio);
* atalhos.

As configurações são armazenadas pelo Save System.

---

# 38.12 Fluxo Geral de Navegação

```text
Menu Principal

↓

Competição

↓

Configuração da Equipe

↓

Partida

↓

Pós-jogo

↓

Próxima Rodada

↓

Fim da Competição

↓

Menu Principal
```

---

# 38.13 Integração

A Interface comunica-se com:

* Competition System;
* Draft System;
* Team Setup System;
* Match Controller;
* Save System;
* Settings System.

A Interface nunca acessa diretamente os dados internos da Match Engine.

---

# 38.14 Regras Arquiteturais

* Toda ação do usuário gera um comando para um sistema específico.
* Nenhuma tela altera diretamente o estado do jogo.
* A Interface apenas apresenta dados fornecidos pelos sistemas.
* As telas podem ser substituídas sem alterar a lógica do jogo.

---

# 38.15 Eventos

```text
MAIN_MENU_OPENED

COMPETITION_SELECTED

DRAFT_STARTED

TEAM_CONFIRMED

MATCH_VIEW_OPENED

POST_MATCH_OPENED

SETTINGS_CHANGED

SAVE_SELECTED
```

---

# 38.16 Checklist de Implementação

## Estrutura

* [ ] Criar gerenciador de telas (`ScreenManager`).
* [ ] Criar sistema de navegação.
* [ ] Criar sistema de comandos da interface.

## Telas

* [ ] Menu Principal.
* [ ] Competições.
* [ ] Draft.
* [ ] Configuração da Equipe.
* [ ] Partida.
* [ ] Pós-Partida.
* [ ] Classificação.
* [ ] Configurações.

## Integração

* [ ] Conectar telas aos sistemas correspondentes.
* [ ] Implementar atualização automática das informações.
* [ ] Validar fluxo completo da navegação.

## Debug

* [ ] Mostrar tela ativa.
* [ ] Mostrar tempo de carregamento.
* [ ] Registrar transições entre telas.

---

# 38.17 Exemplo Completo

Situação.

O usuário deseja disputar um Draft.

Fluxo.

```text
Menu Principal

↓

Draft

↓

Escolher Formação

↓

Escolher Jogadores

↓

Configuração da Equipe

↓

Partida

↓

Tela Pós-Partida

↓

Semifinal

↓

Final

↓

Tela de Campeão

↓

Menu Principal
```

---

# 38.18 Responsividade

A interface deve ser projetada para funcionar tanto em resoluções menores quanto maiores, mantendo a organização das informações.

Princípios:

* informações importantes sempre visíveis;
* poucos cliques para acessar funções principais;
* navegação consistente entre todas as telas;
* tempos de resposta imediatos para ações do usuário.

---

# 38.19 Conclusão

O User Interface System organiza toda a interação entre o jogador e o Fut Simulator. Ao separar completamente a interface da lógica do jogo, a arquitetura permanece modular, permitindo evoluções visuais e novas plataformas sem impactar a Match Engine ou os demais sistemas.

---

# 📌 Decisão arquitetural importante

Uma decisão que pode facilitar bastante o desenvolvimento é fazer com que **todas as telas consumam apenas dados prontos (ViewModels)**, em vez de acessar diretamente os sistemas do jogo.

Exemplo:

```text
Competition System

↓

CompetitionViewModel

↓

Tela da Competição
```

```text
Match Controller

↓

MatchViewModel

↓

Tela da Partida
```

Com isso, a interface nunca precisa conhecer a implementação interna da Match Engine ou dos outros módulos. Além de deixar o código mais organizado, essa abordagem facilita futuras mudanças de tecnologia (por exemplo, migrar de Godot para Unity ou criar uma versão web) sem reescrever a lógica do jogo.

