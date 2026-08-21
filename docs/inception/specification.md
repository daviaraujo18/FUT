# Specification — Fut Simulator

Documento de requisitos oficiais. Fonte de verdade para RF (Requisitos Funcionais), RN (Regras de Negócio invioláveis) e NFR (Requisitos Não-Funcionais).

---

## 1. Requisitos Funcionais (RF)

### 1.1 Ciclo de temporada

- **RF-01** O sistema permite iniciar uma **nova temporada** a qualquer momento.
- **RF-02** Antes do Draft, o usuário escolhe a **formação** do seu clube. Essa formação é permanente até o fim da temporada.
- **RF-03** O sistema executa um **Draft global e simultâneo** para todos os `ClubeParticipante` da temporada.
- **RF-04** Após o Draft, o usuário configura a **escalação inicial** (11 titulares + 9 reservas) respeitando a formação escolhida.
- **RF-05** Após o Draft, o usuário define a **TeamIdentity** inicial do seu clube.
- **RF-06** O sistema gera automaticamente o **calendário da temporada** contendo Brasileirão (38 rodadas), Copa do Brasil (todas as fases regulamentares) e Libertadores (fase de grupos + mata-mata).
- **RF-07** O usuário pode iniciar a temporada e o sistema avança partida a partida seguindo o calendário.
- **RF-08** Ao fim da temporada, o sistema apresenta **campeões, classificações finais, estatísticas individuais e coletivas, e SeasonRecords**.

### 1.2 Draft

- **RF-09** O pool do Draft é composto por todos os jogadores dos clubes participantes da temporada (Série A + estrangeiros da Libertadores).
- **RF-10** Para cada slot posicional pendente, o sistema **sorteia 5 candidatos daquela posição** e apresenta ao escolhedor (usuário ou IA).
- **RF-11** O usuário escolhe 1 entre os 5 candidatos apresentados.
- **RF-12** A IA dos demais clubes escolhe 1 aleatoriamente entre os 5 candidatos apresentados.
- **RF-13** O Draft termina quando todos os clubes têm exatamente 20 jogadores (11 posições titulares + 9 reservas), compatíveis com sua formação.

### 1.3 Preparação da partida

- **RF-14** Antes de cada partida, o usuário pode ajustar **escalação** (dentro do próprio elenco) e **TeamIdentity**.
- **RF-15** O sistema valida que a escalação corresponde à formação e que a TeamIdentity está definida antes de permitir o início da partida.

### 1.4 Simulação da partida

- **RF-16** O usuário escolhe entre **assistir a partida** (2D ou texto, 1x/2x/4x/8x) ou **simular sem renderização**.
- **RF-17** Durante a partida assistida, o usuário pode realizar **substituições** e **ajustes táticos** previstos pelas regras.
- **RF-18** A Match Engine simula a partida em 2 tempos de 45 min + acréscimos, aplicando todas as regras: faltas, cartões (amarelo/vermelho), impedimento, laterais, escanteios, tiros de meta, pênaltis durante o jogo.
- **RF-19** Em mata-mata, se houver empate no agregado, aplica-se o `KnockoutRules` da competição (prorrogação e/ou pênaltis).
- **RF-20** Ao fim de cada partida, o sistema persiste: placar, log de eventos, estatísticas dos jogadores, atualização da classificação.

### 1.5 Rodada

- **RF-21** Uma rodada agrupa todas as partidas simultâneas daquele momento. As partidas do usuário e as demais rodam a mesma Match Engine.
- **RF-22** Após o fim da rodada, o sistema atualiza classificações, artilharia, estatísticas e disponibiliza o resumo.

### 1.6 Persistência

- **RF-23** O usuário pode **salvar a temporada entre partidas**.
- **RF-24** O save contém: temporada, competições, calendário, classificações, estatísticas, elencos, TeamIdentity, escalações. **Não** contém MatchState.
- **RF-25** O usuário pode carregar um save e retomar a temporada exatamente no ponto entre partidas em que salvou.

### 1.7 Dados

- **RF-26** O sistema carrega clubes, jogadores, estádios e configurações de competição a partir de **arquivos externos** (JSON/CSV).
- **RF-27** O sistema valida a integridade dos dados na inicialização. Se dados obrigatórios estiverem ausentes, a temporada não pode iniciar (fail-fast).

### 1.8 Debug e explicabilidade

- **RF-28** O sistema oferece um **modo debug** que permite inspecionar qualquer decisão da Utility AI, mostrando os candidatos avaliados, seus scores e a ação escolhida.
- **RF-29** O log de eventos de cada partida é acessível e legível pelo usuário.

---

## 2. Regras de Negócio Invioláveis (RN)

### 2.1 Match Engine — Princípios

- **RN-01** Nenhuma jogada, gol, erro ou evento dramático pode ser produzido por script fixo. Todo evento emerge da Utility AI + Probability Engine.
- **RN-02** A IA não conhece identidade de jogador. Conhece apenas atributos, posição, função tática e contexto. É proibida qualquer lógica do tipo "se jogador X, então Y".
- **RN-03** Overall é atributo derivado exclusivamente para apresentação. Proibido usá-lo em qualquer cálculo da Match Engine, Utility AI, Probability Engine, Draft ou Competition System.
- **RN-04** Nenhum clube ou jogador recebe favorecimento artificial em nenhuma competição.
- **RN-05** Toda decisão da IA deve ser justificável pelo sistema de debug (explicabilidade).
- **RN-06** A Match Engine é a única responsável por alterar o MatchState. Nenhum sistema externo pode modificar diretamente o estado da partida.

### 2.2 Engine única

- **RN-07** Existe uma e apenas uma Match Engine. É proibido criar simulador estatístico paralelo, motor "rápido" ou versão simplificada para partidas da CPU.
- **RN-08** Partida assistida e partida não assistida executam a mesma engine com as mesmas regras. A única diferença permitida é a camada de renderização.
- **RN-09** Estatísticas (artilharia, assistências, cartões, minutos) são derivadas exclusivamente do log de `EventoDePartida`. Nunca calculadas por fórmula agregada.

### 2.3 Temporada

- **RN-10** Toda temporada começa obrigatoriamente com um Draft global. Não existe temporada sem Draft.
- **RN-11** O `Elenco` de um `ClubeParticipante` é imutável do fim do Draft até o fim da temporada. Sem transferências, contratações, vendas, empréstimos ou dispensas.
- **RN-12** Atributos de jogador são estáticos durante a temporada. Sem evolução, regressão, lesão de longo prazo ou variação de forma entre partidas.
- **RN-13** Fadiga existe somente intra-partida e é totalmente restaurada entre partidas (full recovery).

### 2.4 Draft

- **RN-14** O Draft é global e simultâneo: todos os `ClubeParticipante` da temporada montam elenco pelo mesmo mecanismo, no mesmo momento.
- **RN-15** Para cada slot posicional, o sistema sorteia 5 candidatos da posição a partir do pool disponível; a escolha (usuário ou IA) seleciona 1. Nenhum mecanismo pode oferecer vantagem informacional a qualquer parte.
- **RN-16** A IA do Draft escolhe aleatoriamente entre os 5 sorteados. Proibido enviesar por atributo/overall.
- **RN-17** Elenco final da temporada tem exatamente 20 jogadores. A escalação (11 titulares + reservas) não faz parte do Draft; após o Draft, o usuário define a escalação e pode alterá-la entre partidas usando somente jogadores do próprio elenco.
- **RN-18** A formação escolhida **antes** do Draft é permanente durante toda a temporada. Proibido alterar formação após o início da temporada. A formação determina o Draft e a montagem do elenco.
- **RN-19** Um jogador do pool pertence a um único elenco na temporada. Zero duplicação.

### 2.5 Competições

- **RN-20** Toda regra de competição (número de rodadas, critérios de desempate, prorrogação, pênaltis, número de classificados, formato de fases) é declarada em `CompetitionConfig`. Proibido codificar regra específica de competição dentro da Match Engine ou do Competition System.
- **RN-21** Um clube estrangeiro (não Série A) participa somente da Libertadores. Nunca aparece em Brasileirão ou Copa do Brasil.
- **RN-22** Gol fora de casa não é critério de desempate em nenhuma competição do MVP.

### 2.6 Dados

- **RN-23** Dados de clubes, jogadores, estádios e configurações são carregados exclusivamente de arquivos externos. A arquitetura não depende de dados embutidos no código. O sistema não gera jogadores fictícios silenciosamente para preencher lacunas.
  - **Nota (2026-08-20, avaliação CTO — ver `prd_multiplayer.md`):** um clube fictício criado explicitamente pelo usuário (nome/identidade, sem elenco) via input direto — modelo confirmado para single-player (substituindo `SelecaoDeClubeConsole`, Sprint 10) e multiplayer v2 — **não viola RN-23**. A regra veda o sistema preencher lacunas de dados silenciosamente (ex.: gerar jogadores fictícios sem o usuário pedir); não veda o usuário criar explicitamente uma entidade nova via interação direta. Jogadores continuam vindo exclusivamente do pool carregado (Draft); apenas a "casca" do clube (nome/identidade) passa a poder ser autoral do usuário.

### 2.7 Papel do usuário

- **RN-24** O usuário atua exclusivamente como treinador.
- **RN-25** Proibida qualquer funcionalidade de mercado, finanças, negociações, contratações ou evolução de elenco.
- **RN-26** Durante uma partida, o usuário só intervém via substituições, alteração de TeamIdentity (quando permitido pela interface) e ajustes táticos previstos pelas regras do jogo. Nunca pode alterar diretamente o MatchState.

### 2.8 Setup obrigatório

- **RN-27** Toda partida exige TeamIdentity válida para ambos os clubes. Proibido iniciar partida sem TeamIdentity definida.
- **RN-28** Toda partida exige escalação válida de acordo com a formação escolhida na temporada. Proibido iniciar partida com posições inválidas ou jogadores ausentes.

### 2.9 Aleatoriedade e determinismo

- **RN-29** Toda aleatoriedade do jogo deve vir exclusivamente de um `RandomEngine` central. Proibido usar geradores aleatórios diretamente em qualquer outro sistema.
- **RN-30** Dado o mesmo banco de dados, a mesma configuração, a mesma seed e as mesmas entradas do usuário, a Match Engine deve produzir exatamente a mesma sequência de eventos (determinismo total, para replay, reprodução de bugs e debug).

---

## 3. Requisitos Não-Funcionais (NFR)

### 3.1 Performance

- **NFR-01** Uma **rodada completa do Brasileirão (10 partidas)** deve ser simulada em **≤ 5 segundos** sem renderização, em computador de referência (a definir na arquitetura). Meta objetiva de otimização, não contrato.
- **NFR-02** Uma **temporada completa** (Brasileirão 38 rodadas + Copa do Brasil + Libertadores) deve ser simulada em **≤ 3 minutos** sem renderização. Meta objetiva.
- **NFR-03** A partida assistida deve executar em tempo real na velocidade **1x**, com opções **2x / 4x / 8x** disponíveis ao usuário.

### 3.2 Determinismo e reprodutibilidade

- **NFR-04** Toda partida é reproduzível a partir do estado inicial + seed + entradas do usuário (ver RN-30).
- **NFR-05** O log de eventos é suficiente para reconstruir a narrativa completa de qualquer partida.

### 3.3 Modularidade e agnosticismo

- **NFR-06** A arquitetura deve ser modular e desacoplada, permitindo trocar camada de apresentação, persistência e I/O de dados sem tocar na Match Engine.
- **NFR-07** A documentação de produto (inception/analysis) é agnóstica de stack tecnológica.

### 3.4 Persistência

- **NFR-08** Save/load só ocorre **entre partidas**. Nunca durante uma partida em andamento.
- **NFR-09** O save é auto-suficiente: carregar o save + os arquivos de dados originais reconstrói o jogo exatamente onde parou.

### 3.5 Extensibilidade

- **NFR-10** Novas competições devem poder ser adicionadas exclusivamente via `CompetitionConfig`, sem alteração da Match Engine ou do Competition System.
- **NFR-11** Dados de clubes/jogadores devem ser editáveis pela comunidade sem recompilação do jogo.

---

## 4. Casos de uso principais

1. **Iniciar nova temporada** — usuário escolhe clube, escolhe formação, executa Draft, define escalação e TeamIdentity, inicia calendário.
2. **Simular rodada** — usuário avança para a próxima rodada; sistema simula 10 partidas (Brasileirão) ou N partidas (fase de copa) e atualiza classificações.
3. **Assistir partida** — usuário escolhe assistir sua partida em 2D ou texto, na velocidade desejada, com possibilidade de intervir via substituições e ajustes táticos.
4. **Revisar temporada** — usuário consulta classificações, artilharia, estatísticas, SeasonRecords a qualquer momento.
5. **Salvar/Carregar** — entre partidas, usuário salva estado. Ao voltar, carrega e continua do mesmo ponto.
6. **Editar dados** — usuário edita JSON/CSV de clubes/jogadores fora do jogo. Ao iniciar nova temporada, o sistema usa os dados atualizados.
7. **Debug** — usuário inspeciona qualquer decisão da Utility AI de qualquer jogador em qualquer momento da partida.
