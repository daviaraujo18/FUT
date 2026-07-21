Perfeito. Agora entramos no lado defensivo da Match Engine.

Até aqui documentamos quase tudo relacionado à posse de bola. Agora precisamos definir como um time recupera essa posse.

Na minha visão, o **Capítulo 13** deve ser um dos mais importantes do projeto, porque ele vai determinar se a IA realmente parece "inteligente" defendendo ou se apenas corre atrás da bola.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 013

**Título:** Sistema de Marcação (Defensive Marking System)

---

# 13.1 Objetivo

Este documento define como os jogadores defendem sem a posse da bola.

O Sistema de Marcação controla:

* ocupação defensiva;
* marcação individual;
* marcação por zona;
* cobertura;
* contenção;
* perseguição;
* troca de marcação.

Seu objetivo é fazer com que a defesa funcione como um bloco organizado, e não como onze jogadores agindo de forma independente.

---

# 13.2 Filosofia

No Fut Simulator, defender não significa correr atrás da bola.

A prioridade da IA é:

* proteger espaços;
* fechar linhas de passe;
* impedir progressão;
* recuperar a posse quando houver oportunidade.

O desarme é consequência de uma boa marcação, não o objetivo principal.

---

# 13.3 Fluxo Geral

```text
Time perde a posse

↓

Atualizar bloco defensivo

↓

Definir responsabilidades

↓

Escolher comportamento individual

↓

Movement Engine

↓

Nova organização defensiva

↓

Recuperação da posse
```

---

# 13.4 Estados Defensivos

Todo jogador sem a bola estará em um estado.

```text
MARCAR

↓

COBRIR

↓

PRESSIONAR

↓

RECOMPOR

↓

FECHAR LINHA

↓

DISPUTAR BOLA
```

A Utility AI escolhe qual estado faz mais sentido a cada Tick.

---

# 13.5 Princípios da Marcação

A defesa sempre respeita cinco prioridades:

1. Proteger o gol.
2. Impedir finalizações.
3. Fechar linhas de passe.
4. Retardar o ataque adversário.
5. Recuperar a posse.

Se houver conflito entre duas ações, vence a prioridade mais alta.

---

# 13.6 Marcação por Zona

Por padrão, todas as equipes utilizam marcação zonal.

Cada jogador possui uma área de responsabilidade que varia conforme:

* formação;
* função tática;
* visão tática;
* posição da bola.

Quando a bola muda de setor, toda a estrutura defensiva se desloca.

---

# 13.7 Marcação Individual Temporária

Em algumas situações, um jogador abandona sua zona para acompanhar um adversário.

Exemplos:

* atacante recebendo entre linhas;
* ponta iniciando infiltração;
* jogador entrando na área.

Após o perigo passar, ele retorna à sua zona.

---

# 13.8 Troca de Marcação

Quando dois atacantes cruzam suas trajetórias, os defensores avaliam se vale a pena trocar a marcação.

Critérios:

* distância;
* tempo estimado;
* risco da troca;
* organização da linha.

Essa decisão evita perseguições irreais por todo o campo.

---

# 13.9 Fechamento de Linhas de Passe

Antes de tentar um desarme, o defensor procura bloquear opções do adversário.

A IA calcula:

* linhas de passe abertas;
* jogadores livres;
* direção provável da jogada.

O defensor posiciona-se para reduzir essas opções.

---

# 13.10 Contenção

Quando o desarme imediato é arriscado, o defensor contém o adversário.

Objetivos:

* reduzir velocidade;
* empurrar para zonas menos perigosas;
* esperar ajuda dos companheiros.

A contenção é preferível a um bote precipitado.

---

# 13.11 Cobertura

Sempre que um defensor sai para pressionar, outro jogador assume sua cobertura.

Exemplo:

```text
Zagueiro pressiona

↓

Volante cobre

↓

Lateral fecha corredor

↓

Linha permanece organizada
```

Esse comportamento evita espaços excessivos.

---

# 13.12 Linha Defensiva

A linha defensiva ajusta continuamente:

* profundidade;
* largura;
* distância entre jogadores.

Esses parâmetros são definidos pela Visão Tática.

Exemplos:

* Linha Alta
* Linha Média
* Linha Baixa

---

# 13.13 Influência dos Atributos

Os principais atributos utilizados são:

### Defensivos

* Defensive Awareness
* Standing Tackle
* Sliding Tackle
* Interceptions

### Mentais

* Positioning
* Reactions
* Composure

### Físicos

* Strength
* Sprint Speed
* Acceleration
* Stamina

Esses atributos influenciam posicionamento, leitura de jogo e capacidade de recuperação.

---

# 13.14 Influência da Função Tática

Exemplos:

### Ball Playing Defender

* sobe para encurtar espaços;
* antecipa mais;
* inicia a construção.

---

### Stopper

* sai mais da linha;
* busca antecipações.

---

### Cover Defender

* protege profundidade;
* evita abandonar a última linha.

---

### Holding Midfielder

* protege a frente da zaga;
* fecha o corredor central.

---

# 13.15 Influência da Visão Tática

### Gegenpress

* marcação agressiva;
* bloco alto;
* pressão imediata.

---

### Park the Bus

* bloco baixo;
* pouca perseguição;
* máxima proteção da área.

---

### Balanced

* equilíbrio entre pressão e organização.

---

# 13.16 Recuperação da Posse

Quando surge uma oportunidade, a marcação pode evoluir para:

* interceptação;
* bote;
* carrinho;
* disputa física;
* disputa aérea.

Essas ações são documentadas em capítulos específicos, mas sempre se originam da organização defensiva descrita aqui.

---

# 13.17 Estatísticas

O sistema registra:

* duelos defensivos;
* interceptações;
* desarmes;
* recuperações de posse;
* linhas de passe bloqueadas;
* erros defensivos;
* bolas recuperadas no campo ofensivo.

---

# 13.18 Integração

O Sistema de Marcação interage diretamente com:

* Utility AI;
* Movement Engine;
* Perception System;
* Probability Engine;
* Action Engine.

---

# 13.19 Regras Arquiteturais

* A marcação é prioritariamente zonal.
* Marcação individual é temporária.
* Nenhum defensor abandona sua posição sem justificativa.
* Toda pressão deve gerar cobertura.
* Toda movimentação defensiva considera o bloco coletivo.
* A organização da equipe tem prioridade sobre ações individuais.

---

# 13.20 Eventos

O sistema pode gerar:

```text
MARK_START

MARK_SWITCH

LINE_SHIFT

PASS_LANE_BLOCKED

CONTAIN

DEFENSIVE_RECOVERY

MARK_LOST

DEFENSIVE_ERROR
```

Esses eventos alimentam a Match Engine e auxiliam no modo de visualização 2D.

---

# 13.21 Checklist de Implementação

## Organização

* [ ] Criar sistema de zonas defensivas.
* [ ] Implementar responsabilidades por posição.
* [ ] Implementar atualização dinâmica do bloco.

## Marcação

* [ ] Implementar marcação zonal.
* [ ] Implementar marcação individual temporária.
* [ ] Implementar troca automática de marcação.

## Cobertura

* [ ] Implementar cobertura defensiva.
* [ ] Implementar fechamento de linhas de passe.
* [ ] Integrar com o Movement Engine.

## Estatísticas

* [ ] Registrar recuperações de posse.
* [ ] Registrar erros defensivos.
* [ ] Registrar bloqueios de linha de passe.

## Debug

* [ ] Exibir zona de responsabilidade de cada jogador.
* [ ] Exibir motivo da troca de marcação.
* [ ] Registrar decisões defensivas da Utility AI.

---

# 13.22 Conclusão

O Sistema de Marcação é responsável por transformar onze jogadores em uma unidade defensiva organizada. Em vez de perseguirem a bola de forma caótica, os atletas ocupam espaços, protegem zonas perigosas, realizam coberturas e fecham linhas de passe. A recuperação da posse surge como consequência dessa organização coletiva.

---

# 📌 Decisão arquitetural importante

Há uma decisão que considero essencial para o Fut Simulator: **o defensor nunca deve "marcar um jogador"; ele deve marcar uma ameaça**.

Isso significa que a IA sempre avalia qual é o maior perigo naquele instante:

* um atacante atacando a profundidade;
* um meia livre entre as linhas;
* um ponta prestes a receber aberto;
* um centroavante ocupando a área.

Assim, o defensor ajusta seu posicionamento de acordo com a ameaça mais relevante, e não simplesmente seguindo um adversário pelo campo inteiro. Essa abordagem gera uma defesa muito mais inteligente, evita comportamentos artificiais e se adapta naturalmente às diferentes formações e visões táticas sem necessidade de scripts específicos. É uma das decisões arquiteturais que mais contribuirá para a sensação de "futebol real" na Match Engine.

