Perfeito. Com este capítulo encerramos praticamente toda a **Match Engine**. A partir daqui começamos a conectar a partida com o restante do jogo (temporadas, economia, evolução, etc.).

O Capítulo 30 cria um sistema que, apesar de parecer simples, será fundamental para estatísticas, comentários, histórico e IA futura.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 030

**Título:** Event & Statistics System (Sistema de Eventos e Estatísticas)

---

# 30.1 Objetivo

Este documento define o sistema responsável por registrar todos os acontecimentos de uma partida.

O sistema controla:

* eventos da partida;
* estatísticas individuais;
* estatísticas coletivas;
* histórico dos lances;
* métricas avançadas;
* comunicação com outros sistemas.

Nenhum sistema calcula estatísticas diretamente.

Todos apenas publicam eventos.

---

# 30.2 Filosofia

A Match Engine nunca atualiza estatísticas.

Ela apenas produz acontecimentos.

Exemplo.

```text
Passe

↓

PASS_COMPLETED

↓

Statistics System

↓

+1 Passe Certo
```

Isso mantém toda a arquitetura desacoplada.

---

# 30.3 Fluxo Geral

```text
Movement Engine

↓

Probability Engine

↓

Event Bus

↓

Statistics System

↓

Atualizar estatísticas

↓

Salvar histórico
```

O Statistics System é um consumidor de eventos.

---

# 30.4 Tipos de Evento

Todos os acontecimentos importantes são registrados.

Exemplos.

* passe;
* chute;
* gol;
* assistência;
* drible;
* desarme;
* interceptação;
* defesa;
* impedimento;
* falta;
* cartão;
* substituição.

---

# 30.5 Estrutura do Evento

Todo evento possui uma estrutura comum.

```text
ID

Tipo

Minuto

Tick

Equipe

Jogador

Posição

Resultado

Dados extras
```

Exemplo.

```text
Evento #438

PASS_COMPLETED

34:18

Player = Rodri

Origem = (42,18)

Destino = (53,21)

Resultado = Sucesso
```

---

# 30.6 Estatísticas Individuais

Cada jogador possui métricas próprias.

Exemplos.

Ataque.

* gols;
* assistências;
* finalizações;
* finalizações no alvo;
* dribles;
* passes-chave;
* xG;
* xA.

---

Passe.

* passes certos;
* passes errados;
* bolas longas;
* cruzamentos;
* enfiadas.

---

Defesa.

* desarmes;
* interceptações;
* cortes;
* bloqueios;
* bolas recuperadas.

---

Goleiro.

* defesas;
* gols sofridos;
* saídas;
* cruzamentos interceptados;
* distribuição.

---

Disciplina.

* faltas;
* amarelos;
* vermelhos.

---

Movimentação.

* distância percorrida;
* sprints;
* velocidade máxima.

---

# 30.7 Estatísticas da Equipe

O sistema registra automaticamente.

* posse de bola;
* passes;
* precisão de passe;
* finalizações;
* escanteios;
* faltas;
* cartões;
* impedimentos;
* xG;
* gols.

---

# 30.8 Estatísticas Avançadas

O Fut Simulator já nascerá preparado para métricas modernas.

Exemplos.

* xG;
* xA;
* Progressive Passes;
* Progressive Carries;
* Deep Completions;
* Touches na área;
* Pressões;
* Recuperações altas;
* PPDA;
* Field Tilt.

Nem todas estarão disponíveis inicialmente.

A arquitetura suportará todas.

---

# 30.9 Histórico da Partida

O sistema mantém um log cronológico.

```text
00:00 Início

03:12 Passe

03:13 Passe

03:15 Cruzamento

03:16 Finalização

03:16 Defesa

03:17 Escanteio
```

Esse histórico poderá alimentar:

* modo texto;
* replay (futuro);
* melhores momentos;
* exportação.

---

# 30.10 Comentários (Futuro)

O sistema permitirá um narrador gerar frases utilizando os eventos.

Exemplo.

```text
PASS_COMPLETED

↓

SHOT

↓

SAVE

↓

Narrador

↓

"Grande defesa do goleiro!"
```

O narrador nunca acessa diretamente a Match Engine.

---

# 30.11 Replay (Futuro)

Todos os eventos importantes permanecem registrados.

Isso permitirá.

* melhores momentos;
* replay;
* reconstrução da partida.

Sem necessidade de gravar vídeo.

---

# 30.12 Ratings Pós-Jogo

Ao término da partida.

O sistema calcula automaticamente a nota de cada jogador.

Utilizando:

* ações positivas;
* ações negativas;
* contexto;
* dificuldade das ações.

Não será apenas uma soma de gols.

---

# 30.13 Integração

O Statistics System comunica-se com.

* Match Controller;
* Utility AI;
* Event Bus;
* Temporadas;
* Interface;
* Comentários.

---

# 30.14 Regras Arquiteturais

* Nenhum sistema altera estatísticas diretamente.
* Toda estatística nasce de eventos.
* Todo evento possui timestamp.
* Eventos nunca são modificados.
* Estatísticas podem ser recalculadas a partir do histórico.

---

# 30.15 Eventos Consumidos

```text
PASS_COMPLETED

PASS_FAILED

SHOT

GOAL

SAVE

DRIBBLE

TACKLE

INTERCEPTION

FOUL

CARD

CORNER

OFFSIDE

SUBSTITUTION

MATCH_FINISHED
```

---

# 30.16 Checklist de Implementação

## Estrutura

* [ ] Criar classe `StatisticsSystem`.
* [ ] Criar Event Logger.
* [ ] Criar Match Timeline.

## Estatísticas

* [ ] Implementar estatísticas individuais.
* [ ] Implementar estatísticas coletivas.
* [ ] Implementar métricas avançadas.

## Histórico

* [ ] Registrar timeline.
* [ ] Exportar eventos.
* [ ] Salvar replay lógico.

## Pós-jogo

* [ ] Calcular notas.
* [ ] Gerar resumo.
* [ ] Gerar melhores momentos.

## Debug

* [ ] Mostrar eventos em tempo real.
* [ ] Mostrar estatísticas atualizadas.
* [ ] Mostrar timeline completa.

---

# 30.17 Exemplo Completo

Situação.

O meia realiza um passe para o atacante.

Fluxo.

```text
Utility AI

↓

Passing System

↓

Probability Engine

↓

PASS_COMPLETED

↓

Event Bus

↓

Statistics System

↓

Passes Certos +1

↓

Timeline registra o evento

↓

Interface atualiza estatísticas
```

Poucos segundos depois.

```text
SHOT

↓

SAVE

↓

CORNER

↓

GOAL
```

Cada evento gera automaticamente novas estatísticas, sem qualquer código específico para atualizar placares ou contadores.

---

# 30.18 Estrutura das Estatísticas

Cada partida possui três níveis de informação.

```text
Match

│

├── Estatísticas da Equipe

│

├── Estatísticas Individuais

│

└── Timeline de Eventos
```

Após o apito final, essas informações são enviadas ao sistema de Temporadas para atualização de históricos, tabelas, recordes e desempenho dos jogadores.

---

# 30.19 Conclusão

O Event & Statistics System transforma a Match Engine em uma fonte única e confiável de informações sobre a partida. Ao registrar todos os acontecimentos como eventos imutáveis, ele permite gerar estatísticas, notas, comentários, replays e análises sem criar dependências entre os sistemas.

---

# 📌 Decisão arquitetural mais importante

Na minha opinião, esta será uma das decisões mais inteligentes de todo o projeto:

**as estatísticas nunca serão armazenadas como a fonte da verdade. A fonte da verdade será sempre a Timeline de Eventos.**

Ou seja:

```text
Evento 001 → Passe certo

Evento 002 → Passe certo

Evento 003 → Passe errado

Evento 004 → Assistência

Evento 005 → Gol
```

As estatísticas são apenas uma agregação desses eventos.

```text
Passes Certos = 2

Passes Errados = 1

Assistências = 1

Gols = 1
```

Isso traz inúmeras vantagens:

* é possível recalcular estatísticas a qualquer momento;
* adicionar novas métricas (como xThreat ou Progressive Passes) não exige alterar a Match Engine;
* o replay pode reconstruir a partida apenas lendo os eventos;
* fica muito mais fácil encontrar bugs e validar a simulação.

Essa abordagem é a mesma filosofia utilizada em sistemas modernos de software baseados em **Event Sourcing**, e acredito que dará ao **Fut Simulator** uma base extremamente robusta e escalável.

