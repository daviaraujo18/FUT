Excelente. O capítulo seguinte complementa o de marcação.

A diferença é importante:

* **Capítulo 13** → *Onde cada defensor deve estar?*
* **Capítulo 14** → *Quando e como a equipe decide pressionar?*

A pressão é um comportamento coletivo que muda completamente o ritmo de uma partida. Ela determina se um time espera o adversário, pressiona apenas em determinados setores ou sufoca a saída de bola.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 014

**Título:** Sistema de Pressão (Pressing System)

---

# 14.1 Objetivo

Este documento define como uma equipe exerce pressão sobre o adversário durante a fase defensiva.

O Pressing System controla:

* intensidade da pressão;
* gatilhos para iniciar a pressão;
* coordenação entre jogadores;
* recuperação da posse;
* desgaste físico causado pela pressão.

Seu objetivo é criar comportamentos coletivos inteligentes, evitando que apenas um jogador pressione enquanto o restante da equipe permanece desorganizado.

---

# 14.2 Filosofia

No Fut Simulator, pressionar não significa correr desesperadamente atrás da bola.

Pressionar significa:

* reduzir o tempo de decisão do adversário;
* limitar opções de passe;
* induzir erros;
* recuperar a posse em zonas vantajosas.

Uma boa pressão é organizada.

---

# 14.3 Fluxo Geral

```text
Time perde a posse
        ↓
Analisar contexto
        ↓
Existe gatilho de pressão?
        ↓
      Sim
        ↓
Selecionar jogadores participantes
        ↓
Coordenar movimentação coletiva
        ↓
Executar pressão
        ↓
Recuperação ou reorganização
```

---

# 14.4 Estados de Pressão

Cada jogador pode assumir um dos seguintes estados:

```text
SEM PRESSÃO

↓

PREPARANDO PRESSÃO

↓

PRESSIONANDO

↓

CORTANDO LINHA DE PASSE

↓

RECUANDO

↓

REORGANIZANDO
```

---

# 14.5 Gatilhos de Pressão

A pressão só começa quando existe um motivo.

Principais gatilhos:

### Passe para trás

O adversário perde progressão.

↓

Excelente momento para subir.

---

### Domínio ruim

O receptor demorou para controlar.

↓

Pressão imediata.

---

### Bola próxima à lateral

Menos opções de fuga.

↓

Pressão intensa.

---

### Passe lento

A bola demora para chegar.

↓

Maior chance de interceptação.

---

### Goleiro em posse

Dependendo da visão tática.

↓

Pressão alta.

---

### Recuperação após perda

Nos primeiros segundos após perder a bola.

↓

Gegenpress.

---

# 14.6 Intensidade da Pressão

A equipe pode atuar em diferentes níveis.

### Baixa

* prioriza organização;
* pouco desgaste físico.

---

### Média

* equilíbrio entre pressão e recomposição.

---

### Alta

* tenta recuperar rapidamente;
* aumenta o desgaste.

---

### Máxima

* utilizada apenas em situações específicas.

Exemplo:

* fim do jogo;
* necessidade de empate;
* desvantagem no placar.

---

# 14.7 Participantes

Nem todos os jogadores pressionam ao mesmo tempo.

A IA seleciona:

* primeiro pressionador;
* segundo pressionador;
* jogadores que fecham linhas de passe;
* jogadores responsáveis pela cobertura.

Isso evita que a equipe fique completamente exposta.

---

# 14.8 Fechamento de Linhas

Enquanto um jogador pressiona a bola, outros fecham opções de passe.

Prioridade:

1. Passe para o meio.
2. Passe em profundidade.
3. Passe lateral.
4. Recuo.

---

# 14.9 Pressão por Setor

A intensidade varia conforme a região do campo.

### Campo ofensivo

Maior pressão.

---

### Meio-campo

Pressão equilibrada.

---

### Próximo da própria área

Mais contenção do que pressão.

---

# 14.10 Influência dos Atributos

Principais atributos:

### Mentais

* Reactions
* Aggression
* Defensive Awareness

### Físicos

* Sprint Speed
* Acceleration
* Stamina
* Strength

Jogadores cansados pressionam menos e recuperam a posição mais lentamente.

---

# 14.11 Influência da Função Tática

Exemplos:

### Advanced Forward

Primeiro a pressionar zagueiros e goleiro.

---

### Inside Forward

Fecha o lateral e o volante.

---

### Holding Midfielder

Protege a entrada da área.

---

### Ball Playing Defender

Mantém a linha e coordena a cobertura.

---

# 14.12 Influência da Visão Tática

### Gegenpress

* pressão imediata após perder a bola;
* bloco alto;
* alta intensidade.

---

### Tiki-Taka

* pressão moderada;
* foco na recuperação rápida para manter a posse.

---

### Long Ball

* pouca pressão alta;
* reorganização rápida.

---

### Park the Bus

* praticamente nenhuma pressão alta;
* prioridade absoluta para o bloco defensivo.

---

# 14.13 Desgaste Físico

Cada ação de pressão consome stamina.

O custo depende de:

* intensidade;
* distância percorrida;
* duração da pressão;
* número de sprints.

Quando a stamina diminui:

* velocidade de pressão reduz;
* recuperação fica mais lenta;
* erros aumentam.

---

# 14.14 Resultado da Pressão

Uma pressão pode resultar em:

* recuperação da posse;
* passe forçado;
* erro técnico;
* lançamento precipitado;
* reorganização defensiva.

Nem toda pressão termina com a bola recuperada.

---

# 14.15 Estatísticas

O sistema registra:

* pressões realizadas;
* pressões bem-sucedidas;
* recuperações no campo ofensivo;
* erros forçados;
* distância percorrida pressionando;
* tempo médio de pressão.

---

# 14.16 Integração

O Pressing System utiliza:

* Utility AI;
* Movement Engine;
* Perception System;
* Probability Engine;
* Marking System;
* Stamina System.

---

# 14.17 Regras Arquiteturais

* A pressão sempre é coletiva.
* Nunca mais de um pequeno grupo abandona a estrutura defensiva simultaneamente.
* Toda pressão deve manter cobertura.
* Pressionar consome stamina.
* A intensidade depende do contexto da partida.

---

# 14.18 Eventos

O sistema pode gerar:

```text
PRESS_START

PRESS_TRIGGER

DOUBLE_PRESS

PASS_FORCED

TURNOVER_FORCED

PRESS_BROKEN

PRESS_END

DEFENSIVE_RESET
```

---

# 14.19 Checklist de Implementação

## Estrutura

* [ ] Criar classe `PressingController`.
* [ ] Definir estados de pressão.
* [ ] Implementar gatilhos automáticos.

## IA

* [ ] Selecionar jogadores participantes.
* [ ] Avaliar intensidade.
* [ ] Coordenar coberturas.

## Movimento

* [ ] Integrar com Movement Engine.
* [ ] Sincronizar deslocamentos coletivos.

## Fadiga

* [ ] Consumir stamina conforme intensidade.
* [ ] Reduzir eficiência com o cansaço.

## Estatísticas

* [ ] Registrar pressões.
* [ ] Registrar recuperações.
* [ ] Registrar erros forçados.

## Debug

* [ ] Exibir gatilho que iniciou a pressão.
* [ ] Exibir jogadores participantes.
* [ ] Mostrar intensidade aplicada.

---

# 14.20 Conclusão

O Sistema de Pressão determina a identidade defensiva da equipe. Ele coordena jogadores para reduzir o tempo e o espaço do adversário, criando recuperações de posse mais naturais e estilos de jogo distintos. Combinado ao Sistema de Marcação, ele faz com que equipes diferentes defendam de formas realmente diferentes, mesmo utilizando os mesmos atributos básicos.

---

# 📌 Decisão arquitetural importante

Eu faria uma diferença em relação ao EA FC: **a pressão não será um comando permanente**, mas um comportamento emergente.

Em vez de "ligar" uma pressão constante durante toda a partida, a IA calculará continuamente um **Press Opportunity Score** para a equipe. Esse score levará em conta:

* visão tática;
* stamina coletiva;
* placar;
* minuto da partida;
* posição da bola;
* qualidade técnica do adversário;
* densidade de jogadores na região da bola.

Quando o score ultrapassar um determinado limite, a equipe inicia uma sequência de pressão coordenada. Quando cair abaixo desse limite, ela retorna automaticamente à organização defensiva.

Isso faz com que a pressão pareça muito mais inteligente e dinâmica, evitando comportamentos mecânicos e tornando cada partida diferente da outra.

