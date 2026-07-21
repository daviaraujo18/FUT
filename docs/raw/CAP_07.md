Perfeito. Agora finalmente chegamos na parte que vai dar "vida" ao jogo.

Até aqui definimos:

* **Cap. 0** — Filosofia
* **Cap. 1** — Modelo de Dados
* **Cap. 2** — Campo
* **Cap. 3** — Match Loop
* **Cap. 4** — Utility AI
* **Cap. 5** — Sistema de Percepção
* **Cap. 6** — Sistema de Probabilidades

Mas ainda falta responder uma pergunta:

> **Como exatamente um jogador se movimenta pelo campo?**

A IA pode decidir **conduzir**, mas para onde?

Pode decidir **marcar**, mas qual adversário?

Pode decidir **atacar o espaço**, mas qual espaço?

Esse é o trabalho do próximo sistema.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 007

**Título:** Sistema de Movimentação (Movement Engine)

---

# 7.1 Objetivo

Este documento define como todos os jogadores se movimentam durante uma partida.

A movimentação é responsável por transformar decisões abstratas da Utility AI em deslocamentos reais dentro do campo.

Nenhum jogador permanece parado.

Mesmo sem a bola, todos estão constantemente ajustando seu posicionamento.

---

# 7.2 Filosofia

No futebol, jogadores não correm aleatoriamente.

Eles ocupam espaços.

Criam linhas de passe.

Fecham linhas.

Atacam profundidade.

Recuam.

Compactam.

Pressionam.

A Movement Engine deve reproduzir exatamente esse comportamento.

---

# 7.3 Fluxo Geral

```text
World State

↓

Utility AI

↓

Objetivo Tático

↓

Movement Engine

↓

Destino

↓

Trajetória

↓

Nova posição

↓

Atualizar World State
```

A IA decide **o objetivo**.

A Movement Engine decide **como chegar lá**.

---

# 7.4 Objetivo de Movimento

Todo Tick, cada jogador recebe um objetivo.

Exemplos:

* aproximar-se da bola;
* oferecer linha de passe;
* atacar profundidade;
* abrir o campo;
* fechar corredor;
* recompor;
* pressionar;
* marcar adversário;
* cobrir companheiro;
* proteger área.

O objetivo nunca é uma coordenada.

É uma intenção.

---

# 7.5 Destino

A Movement Engine converte essa intenção em um ponto do campo.

Exemplo.

Objetivo:

"Abrir pela direita"

↓

Destino:

```text
X = 74

Y = 91
```

Outro exemplo.

Objetivo:

"Atacar espaço entre zagueiro e lateral."

↓

O sistema identifica automaticamente esse espaço.

---

# 7.6 Trajetória

Depois de definido o destino, calcula-se a melhor rota.

Critérios:

* menor distância;
* evitar congestionamentos;
* evitar impedimento;
* respeitar limites do campo;
* respeitar velocidade do jogador.

O jogador nunca se teletransporta.

---

# 7.7 Velocidade

A velocidade depende dos atributos.

Principalmente:

* Acceleration;
* Sprint Speed;
* Agility;
* Balance;
* Stamina.

Exemplo.

Jogador parado.

↓

Aceleração.

↓

Velocidade máxima.

↓

Desaceleração.

---

# 7.8 Mudança de Direção

Alterar direção possui custo.

Jogadores com:

* Agility alta;
* Balance alto;

mudam de direção mais rapidamente.

Jogadores pesados demoram mais para girar.

---

# 7.9 Ocupação de Espaços

Cada função tática possui zonas preferenciais.

Exemplo.

Inside Forward.

↓

Ataca meio-espaço.

---

Wide Playmaker.

↓

Permanece aberto.

---

False 9.

↓

Recua para criar superioridade.

---

Holding Midfielder.

↓

Protege a frente da zaga.

A Movement Engine respeita essas preferências.

---

# 7.10 Compactação

O sistema controla automaticamente:

* distância entre linhas;
* largura da equipe;
* profundidade.

Esses parâmetros vêm da Visão Tática.

Exemplo.

Gegenpress.

↓

Equipe curta.

---

Ligação Direta.

↓

Equipe longa.

---

Park the Bus.

↓

Bloco extremamente compacto.

---

# 7.11 Movimento com a Bola

Quem possui a bola pode:

* conduzir;
* proteger;
* acelerar;
* desacelerar;
* mudar direção.

Esses movimentos são influenciados por:

* Dribbling;
* Ball Control;
* Agility;
* Sprint Speed.

---

# 7.12 Movimento Sem a Bola

Jogadores sem posse procuram constantemente:

* criar linhas de passe;
* atacar espaços;
* gerar superioridade;
* ocupar corredor correto;
* oferecer apoio.

Eles nunca ficam esperando a bola.

---

# 7.13 Pressão

Sem posse.

Caso a equipe pressione.

Os jogadores avaliam:

* distância da bola;
* energia;
* posição;
* risco.

Nem todos pressionam.

Apenas quem faz sentido.

---

# 7.14 Cobertura

Enquanto um jogador pressiona.

Outro cobre.

Outro fecha linha.

Outro protege profundidade.

A equipe funciona como um sistema.

Nunca como 11 indivíduos independentes.

---

# 7.15 Ataque à Profundidade

Quando existe espaço atrás da defesa.

A Movement Engine identifica.

Jogadores com funções ofensivas podem iniciar corrida.

Exemplos:

* Advanced Forward
* Poacher
* Inside Forward

A decisão vem da Utility AI.

A execução vem da Movement Engine.

---

# 7.16 Retorno Defensivo

Após perder a posse.

Todos recebem novos objetivos.

Exemplo.

Pontas.

↓

Recompor.

---

Laterais.

↓

Retornar à linha defensiva.

---

Volantes.

↓

Fechar centro.

---

Atacante.

↓

Primeira pressão.

---

# 7.17 Sincronização Coletiva

A equipe nunca muda de posição individualmente.

Quando a bola muda de lado.

Todo o bloco desliza.

Exemplo.

```text
Bola

↓

Lado esquerdo

↓

Toda equipe desloca alguns metros para a esquerda.
```

Esse comportamento é essencial para parecer futebol real.

---

# 7.18 Conflitos de Espaço

Dois jogadores nunca devem buscar exatamente o mesmo ponto.

A Movement Engine resolve conflitos.

Exemplo.

Dois meias.

↓

Mesmo espaço.

↓

Sistema desloca um deles automaticamente.

---

# 7.19 Limites

Nenhum jogador pode:

* sair do campo;
* atravessar o gol;
* ocupar posição impossível;
* correr através de outros jogadores.

As colisões são evitadas.

---

# 7.20 Integração com a Match Engine

A cada Tick:

```text
Utility AI

↓

Objetivo

↓

Movement Engine

↓

Nova posição

↓

World State

↓

Perception

↓

Novo Tick
```

A movimentação altera diretamente a percepção do Tick seguinte.

---

# 7.21 Regras Arquiteturais

* Toda movimentação nasce de um objetivo.
* Nenhum jogador se move aleatoriamente.
* Toda função tática influencia a ocupação dos espaços.
* A equipe se movimenta coletivamente.
* A bola altera constantemente o posicionamento de todos.
* O sistema deve produzir movimentações suaves e naturais.

---

# 7.22 Checklist de Implementação

## Destinos

* [ ] Gerar objetivos de movimento.
* [ ] Converter intenções em coordenadas.

## Trajetórias

* [ ] Calcular rota.
* [ ] Evitar colisões.
* [ ] Respeitar limites do campo.

## Movimento

* [ ] Implementar aceleração.
* [ ] Implementar desaceleração.
* [ ] Implementar mudança de direção.

## Coletivo

* [ ] Implementar compactação.
* [ ] Implementar deslizamento do bloco.
* [ ] Implementar coberturas.

## Integração

* [ ] Atualizar World State.
* [ ] Integrar com Perception.

---

# 7.23 Conclusão

A Movement Engine é o sistema que transforma inteligência em comportamento visível. Enquanto a Utility AI decide *o que* fazer e o Probability Engine define *o resultado* das ações, a Movement Engine garante que todos os 22 jogadores ocupem o campo de forma coerente, dinâmica e taticamente consistente.

---

# 📌 Decisão arquitetural importante

Quero propor uma mudança que acredito elevar bastante o nível da simulação.

Em vez de os jogadores se moverem diretamente para uma coordenada, cada um deve manter um **Mapa de Influência Dinâmico**. A cada Tick, a IA atribui uma pontuação para as zonas próximas com base em fatores como:

* proximidade da bola;
* espaço livre;
* função tática;
* visão tática;
* companheiros próximos;
* adversários próximos;
* risco de impedimento;
* distância ao gol;
* momento da partida.

O jogador então escolhe **a melhor zona** para ocupar, e só depois a Movement Engine calcula a trajetória até ela.

Isso faz com que o posicionamento emerja naturalmente da situação de jogo, em vez de depender de coordenadas pré-definidas. É uma abordagem utilizada em diversas IAs modernas de jogos e se encaixa perfeitamente na filosofia do Fut Simulator de evitar scripts e privilegiar comportamento emergente. Acho que esse será um dos diferenciais mais fortes da nossa Match Engine.

