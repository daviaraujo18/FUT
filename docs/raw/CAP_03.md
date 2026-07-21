# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)
**Documento:** Capítulo 003
**Título:** Match Engine e Match Loop

---

# 3.1 Objetivo

Este documento define como uma partida é executada pela Match Engine.

Enquanto os capítulos anteriores responderam:

* **Quem existe?** (Modelo de Dados)
* **Onde acontece?** (Campo)

Este capítulo responde:

> **Como o futebol acontece?**

Toda partida do Fut Simulator é executada através de um ciclo contínuo denominado **Match Loop**.

Esse loop representa o "coração" da Match Engine.

---

# 3.2 Filosofia

A Match Engine não simula minutos.

Ela simula **decisões**.

O relógio é apenas uma consequência da quantidade de ciclos processados.

Cada Tick representa um pequeno intervalo de tempo onde:

* jogadores percebem o ambiente;
* pensam;
* escolhem uma ação;
* executam essa ação;
* alteram o estado da partida.

---

# 3.3 O Tick

Um Tick é a menor unidade de processamento da Match Engine.

Durante um Tick, todos os jogadores recebem exatamente a mesma oportunidade de atualizar seu comportamento.

Exemplo:

```text
Tick 14231

↓

Atualizar relógio

↓

Atualizar World State

↓

22 jogadores analisam o contexto

↓

Cada jogador calcula Utility Score

↓

Cada jogador escolhe uma ação

↓

Resolver conflitos

↓

Executar ações

↓

Atualizar bola

↓

Gerar eventos

↓

Próximo Tick
```

---

# 3.4 Ordem de Processamento

A ordem de execução nunca muda.

```text
1. Atualizar Relógio

↓

2. Atualizar Estado da Bola

↓

3. Atualizar World State

↓

4. Atualizar Informações Espaciais

↓

5. Atualizar Posicionamento

↓

6. Jogadores percebem ambiente

↓

7. Utility AI calcula ações

↓

8. Escolha da ação

↓

9. Resolver probabilidades

↓

10. Executar ação

↓

11. Gerar eventos

↓

12. Atualizar estatísticas

↓

13. Verificar regras do jogo

↓

Próximo Tick
```

Essa sequência deve permanecer fixa durante toda a vida do projeto.

---

# 3.5 Atualização do Relógio

O relógio nunca é responsável pela simulação.

Ele apenas informa quanto tempo passou.

O sistema suporta três velocidades:

| Velocidade  | Tempo real por partida |
| ----------- | ---------------------: |
| 15 segundos |       ~22 a 25 minutos |
| 20 segundos |            ~30 minutos |
| 30 segundos |            ~45 minutos |

A velocidade é definida pelo dono da sala antes do início da temporada.

Todos os participantes utilizam exatamente a mesma velocidade.

---

# 3.6 World State

Antes de qualquer decisão, a Match Engine gera um snapshot completo da partida.

Exemplo:

```yaml
WorldState

Tempo:
37:15

Placar:
1 x 0

Posse:
Mandante

Zona da bola:
Entrada da área

Linha defensiva:
X = 41

Linha ofensiva:
X = 73

Jogadores:
22

Eventos recentes:
Passe
Passe
Passe
Interceptação
```

Esse estado é considerado imutável durante o Tick.

---

# 3.7 Percepção

Cada jogador observa apenas o World State.

Ele não consulta diretamente outros jogadores.

Cada jogador identifica:

* posição da bola;
* companheiros livres;
* adversários próximos;
* espaços livres;
* linhas de passe;
* distância ao gol;
* pressão;
* contexto da partida.

Essa percepção alimenta a Utility AI.

---

# 3.8 Tomada de Decisão

Cada jogador monta uma lista de ações possíveis.

Exemplo:

```text
Passe curto

Passe longo

Condução

Drible

Finalização

Cruzamento

Proteção da bola
```

Nem todas estarão disponíveis em todos os momentos.

---

# 3.9 Utility Score

Cada ação recebe uma pontuação.

Exemplo:

| Ação        | Score |
| ----------- | ----: |
| Passe       |    83 |
| Drible      |    69 |
| Finalização |    78 |
| Cruzamento  |    44 |

A maior pontuação normalmente será escolhida.

Entretanto, será aplicada uma pequena aleatoriedade controlada para evitar repetição excessiva.

---

# 3.10 Resolução da Ação

Escolher uma ação não significa executá-la com sucesso.

Após a escolha:

```text
Escolha

↓

Sistema de Probabilidades

↓

Resultado

↓

Evento
```

Exemplo:

```text
Passe

↓

Chance de sucesso

89%

↓

Resultado

Erro

↓

Interceptação
```

---

# 3.11 Conflitos

Muitas ações ocorrem simultaneamente.

Exemplo:

O atacante decide finalizar.

Ao mesmo tempo:

* o zagueiro tenta bloquear;
* o goleiro tenta defender.

Todos executam suas ações.

O Sistema de Probabilidades resolve o conflito.

---

# 3.12 Atualização da Bola

Após cada ação, a bola pode mudar de estado.

Estados possíveis:

* em posse;
* em passe;
* em cruzamento;
* em lançamento;
* em chute;
* livre.

A posição da bola é sempre atualizada antes do próximo Tick.

---

# 3.13 Sistema de Eventos

Toda ação gera um evento.

Exemplo:

```text
Passe

↓

Passe Certo

↓

Jogador Recebe

↓

Condução

↓

Finalização

↓

Defesa

↓

Escanteio
```

Os eventos alimentam:

* estatísticas;
* narração;
* modo 2D;
* replay;
* multiplayer.

---

# 3.14 Atualização das Estatísticas

Ao final de cada Tick, a Match Engine atualiza:

Equipe:

* posse;
* passes;
* finalizações;
* gols;
* escanteios.

Jogadores:

* passes;
* assistências;
* desarmes;
* interceptações;
* nota.

---

# 3.15 Verificação das Regras

Antes do próximo Tick, a Match Engine verifica:

* gol;
* bola fora;
* escanteio;
* tiro de meta;
* lateral;
* falta;
* impedimento;
* fim do tempo.

Caso alguma regra seja acionada, o fluxo da partida muda temporariamente.

---

# 3.16 Intervalo

Ao final do primeiro tempo:

```text
Apito

↓

Encerrar Tick

↓

Trocar lados

↓

Reposicionar jogadores

↓

Novo pontapé inicial

↓

Segundo tempo
```

Nenhuma informação é perdida.

---

# 3.17 Fim da Partida

Quando o tempo regulamentar termina:

```text
Apito Final

↓

Encerrar Match Loop

↓

Salvar Estatísticas

↓

Atualizar Competição

↓

Atualizar Tabela

↓

Atualizar Artilharia

↓

Atualizar Calendário

↓

Liberar próxima rodada
```

---

# 3.18 Independência da Visualização

A Match Engine nunca sabe se a partida está sendo exibida em:

* modo texto;
* modo 2D;
* resultado instantâneo.

Ela apenas produz eventos.

Cada modo interpreta esses eventos de maneira diferente.

---

# 3.19 Determinismo Controlado

A Match Engine deve ser reproduzível.

Se a mesma partida for executada utilizando:

* mesmos jogadores;
* mesmos atributos;
* mesma seed aleatória;
* mesmas decisões;

o resultado deverá ser exatamente igual.

Isso permitirá:

* replay;
* debug;
* testes automatizados.

---

# 3.20 Performance

O Match Loop deve ser otimizado para suportar múltiplas partidas simultâneas.

Objetivos da V1:

* dezenas de partidas simultâneas por servidor;
* baixa utilização de CPU;
* baixo consumo de memória;
* sincronização eficiente para multiplayer.

---

# 3.21 Fluxo Completo

```text
Início da Partida

↓

Pontapé Inicial

↓

Atualizar Relógio

↓

Atualizar World State

↓

Atualizar Campo

↓

Percepção

↓

Utility AI

↓

Escolha da Ação

↓

Probabilidade

↓

Executar Ação

↓

Atualizar Bola

↓

Gerar Eventos

↓

Atualizar Estatísticas

↓

Verificar Regras

↓

Próximo Tick

↓

...

↓

Fim da Partida
```

---

# 3.22 Regras Arquiteturais

Durante toda a implementação:

* A ordem do Match Loop nunca poderá ser alterada.
* O World State é imutável durante um Tick.
* Todas as decisões acontecem antes da execução das ações.
* Toda ação gera um evento.
* Todo evento pode alterar o World State do próximo Tick.
* A visualização nunca interfere na simulação.

---

# 3.23 Checklist de Implementação

## Match Loop

* [ ] Criar loop principal da partida.
* [ ] Implementar controle de Tick.
* [ ] Implementar atualização do relógio.

## World State

* [ ] Gerar snapshot por Tick.
* [ ] Atualizar informações espaciais.

## IA

* [ ] Implementar fase de percepção.
* [ ] Integrar Utility AI.
* [ ] Selecionar ação.

## Sistema de Probabilidades

* [ ] Resolver conflitos entre ações.
* [ ] Atualizar estados da bola.

## Eventos

* [ ] Gerar eventos por ação.
* [ ] Registrar histórico da partida.

## Estatísticas

* [ ] Atualizar estatísticas individuais.
* [ ] Atualizar estatísticas coletivas.

## Encerramento

* [ ] Implementar intervalo.
* [ ] Implementar fim de partida.
* [ ] Atualizar competição.

---

# 3.24 Conclusão

O Match Loop é o núcleo operacional do Fut Simulator. Todos os jogadores, sistemas e regras convergem para esse ciclo contínuo de percepção, decisão, execução e atualização.

Com este capítulo concluído, a arquitetura básica da Match Engine está estabelecida. O próximo documento (**Capítulo 004 — Utility AI**) aprofundará o processo de tomada de decisão dos jogadores, detalhando como cada ação é avaliada, pontuada e escolhida com base nos atributos, na função tática e no contexto da partida.

---

## 📌 Minha sugestão de melhoria

A partir daqui, eu faria uma pequena mudança no plano inicial. O **Capítulo 004 (Utility AI)** será o documento mais importante de toda a GDS, porque ele define a "inteligência" do jogo.

Eu não faria um capítulo de 20 páginas. Faria um documento de **60 a 100 páginas**, especificando:

* arquitetura da IA;
* cálculo completo do Utility Score;
* pesos de cada atributo;
* influência das funções táticas;
* influência da visão tática;
* contexto da partida;
* comportamento ofensivo e defensivo;
* resolução de empates entre ações;
* exemplos numéricos;
* pseudocódigo;
* casos de teste.

Na minha opinião, esse será o documento que realmente diferenciará o Fut Simulator de outros simuladores e servirá como a principal referência para implementar a Match Engine no Claude Sonnet.

