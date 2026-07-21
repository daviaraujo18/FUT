# Vision — Fut Simulator

## 1. Frase de visão

O **Fut Simulator** é um simulador de futebol onde o jogador monta um elenco através de um **Draft**, define a **identidade tática** da equipe e acompanha uma **temporada completa** (Brasileirão, Copa do Brasil e Libertadores), sendo que **todos os resultados emergem exclusivamente da Match Engine**.

## 2. Filosofia

- A **temporada é o jogo**. A partida é apenas uma unidade dentro dela.
- **Nada é scriptado.** Cada gol, erro, virada ou momento dramático emerge da interação entre atributos, funções táticas, contexto e probabilidade.
- **Neutralidade absoluta.** A IA não conhece nomes de jogadores; conhece apenas atributos, posição, função tática e contexto.
- **Uma única Match Engine.** O jogo do usuário e os outros 9 jogos da rodada rodam exatamente a mesma engine — a única diferença é a renderização.

## 3. Papel do usuário

O usuário é o **treinador**. Suas responsabilidades:

- Escolher a **formação** antes do Draft (permanente durante a temporada).
- Montar o elenco no **Draft global** (obrigatório a cada temporada).
- Definir a **escalação** (11 titulares + reservas) e trocá-la entre partidas.
- Configurar a **TeamIdentity** (Visão Tática, Funções Individuais, Pressão, Linha Defensiva, Amplitude, Ritmo, Construção, Transição).
- Realizar **substituições e ajustes táticos** durante as partidas.

A partir daí, a Match Engine resolve o resto.

## 4. Público-alvo

- Fãs de simulação tática de futebol (perfil "Football Manager", "Soccer Manager", "PES/FIFA Manager Mode").
- Jogadores que valorizam **rejogabilidade** (elencos diferentes a cada temporada, resultados emergentes).
- Jogadores single-player que preferem experiência offline, sem pressão competitiva online.
- Comunidade interessada em customização (dados editáveis via JSON/CSV).

## 5. Plataforma

- **Single-player offline.**
- Visualização das partidas em **modo 2D** ou **modo texto**, à escolha do usuário.
- Velocidades de reprodução da partida assistida: **1x / 2x / 4x / 8x**.
- Partidas não assistidas (os outros 9 jogos da rodada) rodam sem renderização, o mais rápido possível.
- **Stack técnica**: a decidir na fase de arquitetura. A documentação de produto é intencionalmente agnóstica de tecnologia.

## 6. Marco de valor do MVP

> **Conseguir iniciar uma temporada, montar um elenco por Draft, configurar a equipe e simular toda a temporada até conhecer os campeões e as estatísticas finais.**

O MVP entrega o loop macro completo. A profundidade da Match Engine e da Utility AI evoluem depois, sobre uma arquitetura já validada ponta-a-ponta.

## 7. Roadmap do MVP (ordem oficial)

1. Banco de dados (Brasileirão + estrangeiros da Libertadores).
2. Sistema de Draft.
3. Team Setup (formação e tática).
4. Match Engine.
5. Competition System (Brasileirão + Copa do Brasil + Libertadores).
6. Simulação completa da temporada.
7. Estatísticas finais.

## 8. Fora do escopo (v1)

Explicitamente **não** faz parte do produto nesta primeira versão:

- Multiplayer (local ou online).
- Mercado de transferências, contratações, vendas, empréstimos, dispensas.
- Janela de transferências, agentes, salários, negociações.
- Economia e finanças do clube.
- Gerenciamento de clube fora da esfera esportiva (estádio, marketing, patrocínio).
- Evolução, regressão, formação de jogadores ao longo da temporada.
- Lesões de longo prazo, forma, moral inter-partidas.
- Torcida, imprensa, diretoria como sistemas de pressão.
- Seleções nacionais e Copa do Mundo.
- Editor gráfico de kits, estádios ou jogadores (a customização acontece pelos arquivos externos).

## 9. Definição de sucesso

O Fut Simulator é bem-sucedido quando, em qualquer temporada rodada por qualquer usuário, a narrativa que emerge (campeão, artilheiro, sequências de vitória, viradas, zebras) parecer **crível, coerente com o futebol real e livre de scripts** — e essa narrativa puder ser inteiramente explicada olhando o log de eventos da Match Engine.
