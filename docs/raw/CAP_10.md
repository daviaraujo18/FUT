Perfeito. A partir daqui entramos na camada de **mecânicas específicas do futebol**.

O primeiro sistema que merece um documento exclusivo é justamente o **Sistema de Passe**, porque ele será a ação mais executada em uma partida (cerca de 70% a 80% de todas as ações com bola).

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 010

**Título:** Sistema de Passe (Passing System)

---

# 10.1 Objetivo

Este documento define como todos os passes são identificados, escolhidos, executados e resolvidos durante uma partida.

O Sistema de Passe é responsável por conectar jogadores, criar jogadas ofensivas, manter a posse de bola e iniciar transições.

Ele trabalha em conjunto com:

* Utility AI
* Perception System
* Movement Engine
* Probability Engine
* Ball Engine

---

# 10.2 Filosofia

No Fut Simulator, um passe **não é apenas "passar a bola"**.

Cada passe representa uma decisão estratégica baseada em:

* contexto da partida;
* posição dos companheiros;
* pressão adversária;
* visão tática;
* função tática;
* atributos do jogador.

O melhor passe nem sempre será o mais seguro.

---

# 10.3 Fluxo Geral

```text
Jogador recebe a bola
        │
        ▼
Perception System identifica opções
        │
        ▼
Utility AI avalia todos os passes possíveis
        │
        ▼
Escolhe o melhor alvo
        │
        ▼
Passing System define o tipo de passe
        │
        ▼
Probability Engine calcula sucesso
        │
        ▼
Ball Engine executa a trajetória
        │
        ▼
Novo estado da partida
```

---

# 10.4 Tipos de Passe

O Fut Simulator utilizará um único sistema parametrizado de passe.

Os principais tipos são:

### Passe Curto

Características:

* rasteiro;
* até aproximadamente 15 metros;
* menor risco;
* maior precisão.

---

### Passe Médio

Características:

* rasteiro;
* entre 15 e 30 metros;
* risco moderado.

---

### Passe Longo

Características:

* aéreo;
* acima de 30 metros;
* maior risco;
* útil para inversões e ligações diretas.

---

### Bola Enfiada

Características:

* enviada ao espaço;
* não necessariamente para onde o companheiro está;
* busca romper linhas defensivas.

---

### Virada de Jogo

Características:

* troca o corredor da jogada;
* normalmente longa;
* reduz pressão.

---

### Cruzamento Alto

Características:

* destino na área;
* trajetória aérea;
* prioriza disputa de cabeça.

---

### Cruzamento Rasteiro

Características:

* bola forte na pequena área;
* prioriza finalização de primeira.

---

### Passe para o Pé

Objetivo:

A bola termina exatamente na posição prevista do companheiro.

---

### Passe para o Espaço

Objetivo:

A bola termina à frente do companheiro.

Ideal para:

* atacantes rápidos;
* contra-ataques;
* bolas enfiadas.

---

# 10.5 Escolha do Alvo

Antes do passe, todos os companheiros recebem uma pontuação.

Critérios avaliados:

* distância;
* ângulo;
* pressão sobre o receptor;
* função tática;
* direção do ataque;
* risco de interceptação;
* proximidade do gol adversário.

Exemplo:

| Jogador      | Score |
| ------------ | ----: |
| Volante      |    88 |
| Lateral      |    74 |
| Centroavante |    91 |
| Meia         |    83 |

A Utility AI normalmente escolherá o maior score.

---

# 10.6 Escolha do Tipo de Passe

Após escolher o alvo, o sistema define qual passe faz mais sentido.

Exemplo:

Centroavante atacando profundidade.

↓

Bola enfiada.

---

Ponta aberto.

↓

Passe diagonal.

---

Volante livre.

↓

Passe curto.

---

Lateral isolado.

↓

Virada de jogo.

---

# 10.7 Influência dos Atributos

Os principais atributos utilizados são:

### Técnicos

* Short Passing
* Long Passing
* Vision
* Crossing
* Curve
* Ball Control

### Mentais

* Composure
* Positioning

### Físicos

* Balance (em movimento)
* Strength (sob pressão)

Cada atributo possui um peso diferente dependendo do tipo de passe.

---

# 10.8 Influência da Função Tática

A função tática altera a preferência por determinados passes.

Exemplos:

### Wide Playmaker

Maior tendência para:

* cruzamentos;
* passes diagonais;
* inversões.

---

### Inside Forward

Maior tendência para:

* bolas enfiadas;
* passes curtos;
* tabelas.

---

### Holding Midfielder

Maior tendência para:

* passes seguros;
* viradas de jogo;
* distribuição longa.

---

# 10.9 Influência da Visão Tática

Cada visão modifica o comportamento coletivo.

### Tiki-Taka

* muitos passes curtos;
* circulação da bola;
* poucas bolas longas.

---

### Gegenpress

* passes verticais rápidos;
* aceleração das jogadas.

---

### Wing Play

* prioridade para laterais;
* muitos cruzamentos.

---

### Long Ball

* lançamentos constantes;
* menor posse;
* busca profundidade.

---

# 10.10 Influência do Contexto

O contexto modifica a decisão.

Exemplo:

Minuto 88.

Time vencendo.

↓

Maior prioridade para passes seguros.

---

Minuto 88.

Time perdendo.

↓

Maior prioridade para passes de risco.

---

# 10.11 Linhas de Passe

Cada linha recebe uma classificação.

* Excelente
* Boa
* Arriscada
* Bloqueada

A classificação depende de:

* posição dos defensores;
* velocidade da bola;
* tempo estimado;
* distância.

---

# 10.12 Interceptações

Durante a trajetória, defensores podem:

* interceptar;
* cortar;
* desviar.

O sucesso depende dos atributos defensivos e do posicionamento.

---

# 10.13 Domínio da Bola

Quando o passe chega ao destino, o receptor pode:

* dominar perfeitamente;
* dominar com dificuldade;
* perder o controle;
* deixar escapar.

A resolução utiliza:

* Ball Control;
* First Touch (caso seja incluído futuramente);
* Balance;
* pressão adversária.

---

# 10.14 Estatísticas da Partida

Cada passe atualiza as estatísticas individuais e coletivas.

Exemplos:

* passes tentados;
* passes certos;
* aproveitamento;
* assistências potenciais;
* passes progressivos;
* bolas enfiadas;
* cruzamentos;
* inversões.

Esses dados serão utilizados na tela de estatísticas da partida e da temporada.

---

# 10.15 Integração

O Passing System conversa diretamente com:

* Utility AI;
* Probability Engine;
* Ball Engine;
* Movement Engine;
* Sistema de Eventos.

---

# 10.16 Regras Arquiteturais

* Todo passe possui um alvo.
* Todo passe possui uma trajetória.
* Todo passe gera um evento.
* Nenhum passe ignora o contexto.
* A escolha do passe é independente da execução.
* A execução é independente do resultado.

---

# 10.17 Eventos

O Sistema de Passe pode gerar:

```text
PASS_START

PASS_SUCCESS

PASS_INTERCEPTED

PASS_BLOCKED

ASSIST

KEY_PASS

TURNOVER

OUT_OF_PLAY
```

Esses eventos alimentam o Match Engine e o sistema de estatísticas.

---

# 10.18 Checklist de Implementação

## Estrutura

* [ ] Criar classe `PassAction`.
* [ ] Definir parâmetros de trajetória e alvo.

## IA

* [ ] Avaliar todos os companheiros elegíveis.
* [ ] Calcular score de cada opção.
* [ ] Selecionar o melhor tipo de passe.

## Resolução

* [ ] Integrar com Probability Engine.
* [ ] Integrar com Ball Engine.
* [ ] Detectar interceptações.

## Estatísticas

* [ ] Registrar passes certos e errados.
* [ ] Registrar assistências e passes decisivos.
* [ ] Atualizar estatísticas da temporada.

## Debug

* [ ] Exibir score de cada opção de passe.
* [ ] Registrar motivo da escolha.
* [ ] Registrar motivo do sucesso ou erro.

---

# 10.19 Conclusão

O Sistema de Passe é o principal mecanismo de progressão ofensiva do Fut Simulator. Ele combina inteligência tática, atributos individuais e contexto da partida para produzir decisões variadas e realistas, mantendo a imprevisibilidade característica do futebol sem recorrer a scripts.

---

# 📌 Decisão arquitetural importante

Para manter a engine escalável, **os passes não devem escolher apenas um jogador como destino**. Em vez disso, cada passe deve mirar um **Target Point** (ponto-alvo no campo). O receptor ideal é então determinado dinamicamente pela Match Engine.

Isso traz várias vantagens:

* permite bolas enfiadas em profundidade sem depender da posição exata do atacante;
* possibilita que um defensor intercepte a bola antes do destino;
* permite que outro companheiro aproveite um passe originalmente destinado a alguém;
* simplifica cruzamentos, inversões e lançamentos;
* mantém toda a lógica consistente, pois a Ball Engine sempre trabalha com coordenadas, não com jogadores.

Essa decisão aproxima o simulador do comportamento observado em partidas reais e deixa o sistema muito mais flexível para evoluções futuras.

