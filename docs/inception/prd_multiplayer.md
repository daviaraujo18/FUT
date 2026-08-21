# PRD — Multiplayer

> Status: **v2** — roadmap atual (Sprint 11 / Presentation.TwoD) fecha primeiro, sem mudança de escopo. Esta feature não é implementada agora; este documento existe para que o design das sprints atuais já saia ciente do que vem depois.
>
> Decisão de reabertura de escopo: `vision.md` (Seção 8) lista explicitamente "Multiplayer (local ou online)" como fora de escopo v1. Confirmado com o dev (2026-08-20) que essa exclusão permanece válida para v1; multiplayer é v2.

## Problema

Hoje o Fut Simulator é estritamente single-player: um único usuário (treinador) assume um `ClubeParticipante` já existente do pool de dados carregados, monta elenco via Draft, e acompanha a temporada sozinho contra clubes controlados por IA. Não há forma de jogar com amigos — nem competindo entre si, nem compartilhando a mesma temporada.

## Solução

Um modo multiplayer online, baseado em salas, onde múltiplos jogadores humanos (até 6, número não fixo) criam clubes fictícios do zero, os draftam a partir do mesmo pool de jogadores usado hoje, e disputam a mesma temporada/competição — com confrontos entre si e contra a CPU, alguns simulados automaticamente e outros jogados ao vivo.

## Usuários Afetados

- Grupos de amigos (até ~6) que querem jogar a mesma temporada juntos, cada um controlando seu próprio clube.
- Usuário single-player: passa a criar um clube fictício do zero (em vez de escolher entre clubes pré-existentes) — ver "Requisitos Novos Identificados" abaixo, pois isso afeta fluxo já entregue (Sprint 10).

## Fluxo Principal

1. **Criação de sala**: um jogador cria uma sala (host) e recebe um código de sala para compartilhar. Os demais jogadores entram na sala usando esse código (sem link de convite).
2. **Criação de clube fictício**: cada jogador humano cria um clube do zero (nome, identidade — sem elenco). Modelo idêntico ao que passa a valer para single-player.
3. **Draft simultâneo**: todos os clubes (humanos e CPU) participam do mesmo Draft global e simultâneo em tempo real, exatamente como hoje (5 candidatos por slot posicional, 1 escolha por vez, 20 jogadores por clube). Não há turnos — todos escolhem ao mesmo tempo.
4. **Calendário e rodadas**: a competição segue o calendário já existente (Brasileirão + Copa do Brasil + Libertadores). ~~Cada rodada tem uma janela de horário agendada~~ **(revogado — ver item 4a)**.
4a. **Ready-check coletivo (substitui janela de horário)**: não há mais horário/janela fixa. Ao final de cada confronto, os jogadores voltam à sala/lobby. A próxima rodada só inicia quando **todos os N jogadores da sala confirmam prontidão coletivamente** — não há confirmação par a par por confronto individual. Assim que todos confirmam, **todos os confrontos daquela rodada disparam juntos, em paralelo** (CPU×CPU, Player×CPU, Player×Player), como já definido no item 5.
5. **Execução de rodada**: dentro de uma rodada, os confrontos podem ser de três tipos, todos potencialmente em paralelo:
   - **CPU × CPU**: simulado automaticamente pela Match Engine, sem interação (como hoje).
   - **Player × CPU**: o jogador humano interage ao vivo (comandos via `IMatchCommand`); a CPU decide pelo outro lado.
   - **Player × Player**: os dois jogadores humanos interagem ao vivo e simultaneamente na mesma partida, cada um enviando comandos **apenas para o próprio clube**. A Match Engine continua sendo a única autoridade que muta o `MatchState` (RN-06) — múltiplas fontes humanas de comando, nenhuma mudança na regra de mutação.
   - **Modo espectador**: jogadores podem assistir partidas de terceiros dentro da mesma sala/rodada.
6. ~~**Ausência na janela agendada**: se um jogador humano não está disponível/online na janela da rodada, sua partida vira automaticamente Player×CPU (CPU assume o lado ausente) ou é simulada sem interação, conforme o tipo de confronto.**~~ **(revogado — substituído pelo modelo de ready-check do item 4a)**. Não há mecanismo de expulsão ou timeout de inatividade: se um jogador nunca confirma prontidão, **a sala fica travada esperando indefinidamente** até todos confirmarem. Isso é uma decisão consciente (não uma lacuna) — risco aceito para esta versão.
7. **Persistência da sala**: os dados da temporada/sala não ficam presos à máquina do host. A sala sobrevive à saída ou queda do jogador que a criou — os dados precisam estar acessíveis a todos os participantes independentemente de quem hospedou a sessão originalmente.
8. Progressão de rodadas, classificações e estatísticas segue as mesmas regras já estabelecidas para o modo single-player (mesma Match Engine, mesmo `RodadaOrquestrador`, mesmo `CompetitionConfig`).

## Critérios de Aceite

- Um jogador consegue criar uma sala e obter um código de sala compartilhável.
- Outros jogadores (até o limite acordado, ~6) conseguem entrar na sala usando o código.
- Cada jogador humano cria um clube fictício do zero (sem elenco pré-existente) antes do Draft.
- O Draft é simultâneo em tempo real para todos os participantes (humanos e CPU), sem mudança nas regras de Draft já estabelecidas (RN-14–19).
- Ao final de cada confronto, jogadores retornam à sala e confirmam prontidão coletivamente; a próxima rodada só inicia (com todos os confrontos disparando juntos, em paralelo) quando todos os N jogadores da sala confirmarem.
- Se um jogador nunca confirma prontidão, a sala aguarda indefinidamente (sem timeout de inatividade nem expulsão) — risco aceito nesta versão.
- Confrontos Player×Player permitem comandos ao vivo simultâneos de ambos os lados, cada jogador restrito ao próprio clube.
- RN-06 permanece intacta: apenas a Match Engine muta o `MatchState`, independentemente de quantas fontes humanas de comando existam.
- Um jogador pode assistir (modo espectador) a uma partida de outros dois participantes da mesma sala.
- A sala e os dados da temporada persistem mesmo se o jogador que a criou (host) sair ou ficar offline.
- Não há chat entre jogadores nem replay de partidas passadas nesta versão.

## Edge Cases

- Jogador tenta entrar na sala depois que o Draft já começou — **não permitido**. O Draft trava a lista de participantes no momento em que começa; entradas tardias são rejeitadas.
- Dois jogadores tentam entrar simultaneamente e a sala atinge o limite máximo.
- Host cai no meio de uma partida Player×Player ao vivo — a CPU assume o controle do lado do host (mesmo fallback já definido para ausência em início de rodada); a sala **não quebra/encerra** por causa disso, consistente com a decisão de que a sala sobrevive à saída do host.
- Jogador nunca confirma prontidão no ready-check — sala trava indefinidamente (decisão consciente, ver Critérios de Aceite).
- Jogador tenta enviar `IMatchCommand` para o clube do adversário — deve ser rejeitado; apenas comandos para o próprio clube são aceitos.

## Dependências

- Modelo de "clube fictício criado do zero + Draft" precisa existir antes do multiplayer poder ser implementado — e esse modelo também é o requisito novo identificado para o single-player (ver abaixo), portanto há uma dependência de ordem entre esse requisito e a implementação de ambos os modos.
- Infraestrutura de rede online (salas, sincronização em tempo real de Draft e partidas Player×Player, persistência de sala independente de host) — decisão técnica de arquitetura ainda não tomada, fora do escopo desta sessão de descoberta.
- Mecanismo de ready-check coletivo por rodada (confirmação de prontidão de todos os N jogadores antes de disparar os confrontos) — não existe hoje na arquitetura (`SeasonLoopOrquestrador`/`CompositionRoot` foram desenhados para um único usuário síncrono, sem noção de espera/confirmação entre participantes).
- Extensão de `IMatchCommand`/roteamento de comandos para múltiplas fontes humanas simultâneas na mesma partida, mantendo RN-06 intacta.
- **Dataset de produção com clubes/jogadores suficientes.** Hoje o projeto não possui um dataset "de produção" — apenas os fixtures de teste (`tests/Fixtures/`), com 22 clubes no total. Os `CompetitionConfig` já declarados (`numeroParticipantes`) exigem 20 clubes para o Brasileirão, 64 para a Copa do Brasil e 32 para a Libertadores — volume muito maior que os 22 clubes de fixture cobrem, mesmo somando participações duplicadas entre competições. Isso já impede rodar uma temporada completa em v1 hoje (fora do escopo deste PRD corrigir), e passa a ser um pré-requisito ainda mais crítico para o multiplayer: com até 6 clubes fictícios adicionais por sala (jogadores humanos) competindo pelo mesmo pool, o dataset de jogadores/clubes precisa ser expandido para um volume real antes de qualquer sala poder ser jogada de ponta a ponta. **Expansão do dataset (clubes, jogadores, estádios, e ajuste de `competition_configs.json` para os volumes reais) deve ser tratada como tarefa de conteúdo a ser implementada no início da v2**, antes ou em paralelo à primeira sprint técnica do multiplayer.

## Fora do Escopo

- Chat entre jogadores.
- Replay de partidas passadas.
- Convite por link (apenas código de sala).
- Qualquer implementação nesta sessão — este é um PRD de exploração para v2; o roadmap atual (Sprint 11, Presentation.TwoD) segue sem alteração.
- Hot-seat local / multiplayer offline na mesma máquina (escopo definido como exclusivamente online).

## Requisitos Novos Identificados

- **[Atenção — impacta código já entregue]** O modo single-player deve migrar do modelo atual (usuário escolhe um `ClubeParticipante` já existente, `SelecaoDeClubeConsole`, Sprint 10) para o mesmo modelo do multiplayer: **criar um clube fictício do zero e draftá-lo**. Esta é uma decisão de produto confirmada pelo dev, mas sua implementação **não faz parte desta sessão de brainstorm nem do escopo v2 do multiplayer em si** — é uma mudança de escopo retroativa sobre a Sprint 10 já implementada e testada, e deve ser tratada como tarefa separada (avaliação de impacto via CTO/sprint-planner) fora deste fluxo.
- Modo espectador (assistir partidas de terceiros dentro da sala) é um requisito novo, sem equivalente hoje no single-player.
- Sistema de código de sala (geração, validação, entrada) é um requisito novo de infraestrutura, sem equivalente no domínio atual.
