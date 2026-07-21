Perfeito. Agora chegamos a um sistema que vai influenciar todos os anteriores.

Até agora nós definimos **o que um jogador pode fazer**.

Agora precisamos definir **como ele enxerga o jogo**.

Na minha opinião, esse é um dos cinco capítulos mais importantes da Match Engine. Sem ele, a IA teria "informação perfeita", o que gera decisões irreais. Com ele, os jogadores passam a agir como humanos: nem sempre percebem tudo, reagem com atraso e podem cometer erros de leitura.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 019

**Título:** Sistema de Percepção e Consciência de Jogo (Perception & Awareness System)

---

# 19.1 Objetivo

Este documento define como um jogador percebe o ambiente ao seu redor antes de tomar qualquer decisão.

O sistema controla:

* campo de visão;
* percepção espacial;
* leitura do jogo;
* tempo de reação;
* atualização das informações.

Nenhuma decisão da Utility AI pode utilizar informações que o jogador ainda não percebeu.

---

# 19.2 Filosofia

No Fut Simulator, jogadores **não possuem informação perfeita**.

Eles não sabem automaticamente:

* onde estão todos os companheiros;
* onde estão todos os adversários;
* para onde a bola irá;
* qual será a próxima ação do adversário.

Eles precisam perceber essas informações.

Isso aproxima a IA do comportamento humano.

---

# 19.3 Fluxo Geral

```text
Tick da Match Engine

↓

Atualizar percepção

↓

Construir visão do ambiente

↓

Identificar ameaças

↓

Identificar oportunidades

↓

Enviar informações para Utility AI

↓

Tomada de decisão
```

---

# 19.4 Campo de Visão

Cada jogador possui um cone de visão.

```text
        120°

          ▲
         / \
        /   \
       /     \
      Jogador
```

Tudo dentro do cone é percebido com maior precisão.

Fora dele:

* percepção reduzida;
* maior atraso de reação;
* possibilidade de erro.

---

# 19.5 Distância de Percepção

A percepção também depende da distância.

Exemplo:

Até 10 metros:

Precisão muito alta.

---

10–25 metros:

Boa percepção.

---

25–40 metros:

Percepção parcial.

---

Acima disso:

Apenas informações gerais.

---

# 19.6 Atualização da Informação

As informações não são contínuas.

Cada jogador atualiza sua percepção em intervalos muito curtos da Match Engine.

Exemplo:

```text
Tick

↓

Atualiza percepção

↓

Processa informações

↓

Decide ação

↓

Novo Tick
```

Isso evita decisões instantâneas e irreais.

---

# 19.7 Consciência Defensiva

Jogadores com alta **Defensive Awareness**:

* percebem infiltrações antes;
* fecham linhas de passe rapidamente;
* identificam ameaças com antecedência.

---

# 19.8 Visão de Jogo

Jogadores com alto atributo **Vision**:

* detectam mais opções de passe;
* enxergam jogadores distantes;
* identificam espaços livres antes.

A Utility AI recebe mais alternativas para avaliar.

---

# 19.9 Reactions

O atributo **Reactions** reduz o tempo entre:

```text
Perceber

↓

Decidir

↓

Executar
```

Ele influencia praticamente todas as ações da Match Engine.

---

# 19.10 Ocultação de Informação

Nem toda informação está disponível.

Exemplos:

Companheiro correndo nas costas do jogador.

↓

Pode não ser percebido imediatamente.

---

Passe inesperado entre linhas.

↓

Pode surpreender a defesa.

---

Mudança rápida de direção.

↓

Tempo de reação influencia a resposta.

---

# 19.11 Antecipação

Jogadores experientes não apenas enxergam.

Eles antecipam.

Isso depende de:

* Vision;
* Defensive Awareness;
* Reactions;
* contexto da jogada.

Exemplo:

O volante percebe que o meia adversário costuma procurar um passe em profundidade.

↓

Fecha a linha antes do passe acontecer.

---

# 19.12 Influência da Função Tática

Cada função altera o foco da percepção.

### Advanced Forward

Prioriza:

* espaço nas costas da defesa;
* linha de impedimento;
* goleiro.

---

### Holding Midfielder

Prioriza:

* linhas de passe;
* movimentação dos meias adversários;
* cobertura da defesa.

---

### Ball Playing Defender

Prioriza:

* atacantes;
* profundidade;
* opções para iniciar a construção.

---

### Wide Playmaker

Prioriza:

* corredores laterais;
* cruzamentos;
* inversões.

---

# 19.13 Influência da Visão Tática

### Gegenpress

Maior atenção à perda da posse.

---

### Tiki-Taka

Maior atenção aos companheiros livres.

---

### Wing Play

Maior atenção aos corredores.

---

### Long Ball

Maior atenção às corridas em profundidade.

---

# 19.14 Erros de Percepção

Mesmo jogadores de elite podem errar.

Possíveis falhas:

* não perceber um companheiro livre;
* reagir tarde;
* calcular mal a velocidade da bola;
* perder um atacante infiltrando.

Esses erros tornam as partidas mais naturais.

---

# 19.15 Estatísticas

O sistema registra:

* tempo médio de reação;
* oportunidades percebidas;
* oportunidades ignoradas;
* interceptações antecipadas;
* erros de percepção.

Esses dados são úteis para balanceamento da IA.

---

# 19.16 Integração

O Sistema de Percepção alimenta diretamente:

* Utility AI;
* Movement Engine;
* Passing System;
* Shooting System;
* Marking System;
* Pressing System;
* Dribbling System.

Praticamente toda decisão passa por ele.

---

# 19.17 Regras Arquiteturais

* Nenhuma IA possui visão completa do campo.
* Toda decisão depende da percepção disponível.
* Campo de visão influencia a qualidade da informação.
* Distância reduz precisão.
* Reactions diminui o tempo entre perceber e agir.
* Vision aumenta as oportunidades identificadas.

---

# 19.18 Eventos

```text
PERCEPTION_UPDATE

PLAYER_SPOTTED

THREAT_DETECTED

SPACE_DETECTED

PASS_OPTION_FOUND

REACTION_DELAY

PERCEPTION_ERROR

ANTICIPATION_SUCCESS
```

---

# 19.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `PerceptionSystem`.
* [ ] Criar componente de campo de visão.
* [ ] Implementar atualização periódica da percepção.

## IA

* [ ] Alimentar Utility AI apenas com informações percebidas.
* [ ] Implementar atrasos de reação.

## Movimento

* [ ] Atualizar percepção conforme orientação corporal.
* [ ] Ajustar percepção durante deslocamentos.

## Estatísticas

* [ ] Registrar oportunidades percebidas.
* [ ] Registrar erros de leitura.
* [ ] Registrar tempo de reação.

## Debug

* [ ] Exibir cone de visão de cada jogador.
* [ ] Exibir objetos percebidos.
* [ ] Exibir motivo de falhas de percepção.

---

# 19.20 Conclusão

O Sistema de Percepção elimina a "onisciência" da IA e transforma a tomada de decisão em um processo baseado nas informações realmente disponíveis para cada jogador. Isso torna as ações mais humanas, cria erros naturais e valoriza atributos como **Vision**, **Reactions** e **Defensive Awareness**, enriquecendo toda a Match Engine.

---

# 📌 Decisão arquitetural importante

Aqui eu faria uma mudança que poucos simuladores implementam: **cada jogador terá sua própria "World State" (Visão de Mundo)**.

Em vez de existir um estado global perfeito da partida para toda a IA, cada jogador manterá uma cópia simplificada e temporária das informações que conseguiu perceber.

Exemplo:

```text
Jogador A

Vê:
✓ Companheiro livre na esquerda
✓ Zagueiro à frente
✓ Espaço para condução

Não vê:
✗ Ponta infiltrando nas suas costas
✗ Volante adversário chegando por trás
```

Enquanto isso, outro jogador pode possuir uma percepção completamente diferente da mesma jogada.

Essa arquitetura traz três vantagens enormes:

* **Realismo:** jogadores deixam de tomar decisões "sobrenaturais".
* **Escalabilidade:** novos atributos e mecânicas podem afetar apenas a percepção, sem alterar a IA principal.
* **Debug:** será possível inspecionar exatamente o que cada jogador "sabia" no momento de uma decisão, facilitando muito o desenvolvimento e o balanceamento da Match Engine.

