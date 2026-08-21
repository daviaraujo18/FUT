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

## Edge Cases — Ainda Pendentes de Decisão

Diferente da seção "Edge Cases" acima (já resolvidos com o dev), os itens abaixo foram identificados durante a sessão mas **não têm decisão registrada ainda**. Ficam aqui explicitamente como lacunas conhecidas (L16 — nunca implícitas), a resolver antes do início da implementação da v2.

- **Empate no limite da sala**: dois jogadores tentam entrar simultaneamente no exato momento em que a sala atinge o limite máximo (~6) — quem fica com a última vaga? (ordem de chegada no servidor? sem garantia, com erro para ambos?)
- **Vagas de torneio não preenchidas por humanos**: se uma sala tem menos jogadores humanos que o total de vagas dos três torneios (ex.: só 3 humanos entraram), como as vagas restantes são preenchidas — todas por CPU (clubes fictícios extras controlados por IA), ou o multiplayer precisa de um `CompetitionConfig` dedicado por sala com número de participantes variável?
- **Jogador cai durante o Draft** (não antes de começar — já decidido que entrada tardia é proibida; e sim *durante* a janela de escolha simultânea): o slot dele fica travado esperando, a IA assume a escolha daquele turno, ou o Draft inteiro trava até ele voltar?
- **Reconexão de jogador ausente**: um jogador cujo clube foi assumido pela CPU (por queda durante partida, ou por nunca confirmar prontidão) consegue retomar o controle do próprio clube ao voltar, no meio da temporada? Ou a CPU assume permanentemente pelo resto da sala?
- **Mecanismo técnico de troca de host**: a decisão já tomada é que "a sala sobrevive à saída do host" (dados não presos à máquina de ninguém) — mas o mecanismo de *como* a coordenação da sala é realocada para outro participante (ou para um serviço central) não foi definido, só o resultado esperado.
- **Ciclo de vida da sala após o fim da temporada**: quando a temporada termina, a sala fecha automaticamente, permite iniciar uma nova temporada com os mesmos participantes (rejogabilidade multiplayer, RF-01), ou expira por inatividade após um tempo?
- **Queda de jogador não-host durante partida**: só foi decidido o caso "host cai durante Player×Player" (CPU assume o lado do host). Falta decidir o comportamento quando quem cai é o jogador não-host em uma partida Player×Player, ou qualquer jogador em uma partida Player×CPU.
- **Espectador virar jogador ativo**: um espectador consegue assumir o controle de um clube hoje controlado por CPU (ex.: substituir um jogador ausente) no meio da temporada, ou o papel de espectador é estritamente passivo?
- **Limite de 6 jogadores é rígido ou configurável por sala**: o PRD registra "até 6, número não fixo" — não ficou claro se isso significa "6 é o teto do MVP mas pode ser configurado por sala" ou "6 é um valor hardcoded nesta versão".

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

## Avaliação de Impacto — CTO, 2026-08-20

Avaliação formal do item `[Atenção — impacta código já entregue]` acima, conforme solicitado pelo dev. Baseada em leitura de `SelecaoDeClubeConsole.cs`, `ClubeParticipante.cs`/`Clube` (World), `SelecaoDeClubeConsoleTests.cs` (7 testes), RN-23 (`specification.md`), e `governance/lessons.md` (L16, L20).

### 1. Escopo real da mudança

Mudança é **localizada**, não estrutural. `ClubeParticipante` (Season) já é desacoplado de `Clube` (World) — seu construtor aceita qualquer `Clube`, vindo de onde for. O domínio nunca assumiu que todo `Clube` precisa vir do pool carregado; quem assume isso hoje é só `SelecaoDeClubeConsole.IniciarFluxoDeTemporada`, que itera `WorldData.Clubes` para montar a lista de escolha. Trocar "escolher da lista" por "criar do zero" significa:
- Reescrever `SelecaoDeClubeConsole.cs` (a função `SelecionarClube` vira `CriarClube`/similar: captura nome via `IUserInputStub`/novo método de leitura de texto; `Cores`/`Sigla`/`EstadioId` precisam de uma decisão de produto separada — default gerado, ou também capturado do usuário; PRD não especifica esse detalhe, ficará para a sessão de sprint-planning que implementar).
- Reescrever a suíte `SelecaoDeClubeConsoleTests.cs` (7 testes) quase por completo — o fluxo ponta a ponta muda de "escolher índice" para "criar entidade nova".
- **Não toca** `Season/ClubeParticipante.cs`, `Draft/*`, `App/SeasonLoopOrquestrador.cs` nem `App/CompositionRoot.cs` — todos já operam sobre `ClubeParticipante`/`Clube` de forma agnóstica a como o `Clube` foi originado.

Estimativa: comparável a uma tarefa **M** (3 pontos), mesmo porte da Tarefa 10.6 original.

### 2. RN-23 — sem conflito

RN-23 veda o sistema gerar dados (jogadores) silenciosamente para preencher lacunas — não veda o usuário criar explicitamente uma entidade via input direto. Um clube fictício nomeado pelo usuário é uma ação autoral explícita, não uma lacuna preenchida às escondidas; o elenco continua vindo exclusivamente do pool carregado via Draft (RN-23 permanece intacta para jogadores). Nota explicativa já registrada em `specification.md`, RN-23, para eliminar qualquer ambiguidade futura.

### 3. Decisão de timing — recomendação: ADIAR para o início da v2 (não fazer agora)

**Prós de adiar:**
- O próprio PRD já identifica que este é o **mesmo modelo exato** que o multiplayer precisa ("Dependências" acima) — implementar agora para single-player e depois estender para sala/multiplayer (código de sala, N clubes humanos simultâneos) é retrabalho: a versão single-player teria que ser revisitada de qualquer forma quando a v2 começar.
- Sprint 11 (`Presentation.TwoD`) já está planejada e pronta (`iteration_11.md`, status `📋 Planejada`) — não há trabalho em andamento que essa mudança bloqueie tecnicamente, mas inserir uma tarefa não planejada agora empurra o início da Sprint 11 sem ganho real (o dev ainda não pode jogar como clube fictício com valor completo até o Team Setup/fluxo de v2 amadurecer junto).
- Dataset atual (22 clubes de fixture) já é insuficiente para uma temporada completa mesmo hoje (ver "Dependências" do PRD) — não há urgência de produto em mudar o fluxo de seleção de clube antes de resolver isso, que é pré-requisito para ambos os modos.

**Contras de adiar (riscos aceitos):**
- `SelecaoDeClubeConsole.cs`/testes ficam "obsoletos por decisão" por um período indeterminado (até a v2 começar) — mitigado pela nota registrada em `iteration_10.md`, Tarefa 10.6, que torna esse estado explícito e rastreável (não um esquecimento).
- Se v2 demorar a começar, o single-player convive com um fluxo que o próprio dev já decidiu substituir — aceitável para projeto pessoal solo, sem pressão de usuários externos.

**Recomendação:** adiar. Tratar "criar clube fictício + draftar" como a **primeira tarefa técnica da sprint de abertura da v2** (antes de sala/rede, que dependem dela) — não uma mini-sprint isolada antes da Sprint 11. Quando essa sprint for planejada (`sprint-planner`), ela deve nascer já contemplando: (a) esta tarefa como pré-requisito compartilhado single-player/multiplayer, (b) expansão de dataset (também listada como dependência do PRD) como possível corequisito, e (c) reescrita completa de `SelecaoDeClubeConsole.cs`/testes como parte do escopo, não como débito herdado.

**Registro formal (L16):** esta não é uma lacuna esquecida — é uma decisão de sequenciamento consciente, documentada aqui, em `iteration_10.md` (Tarefa 10.6) e no `_context.md` de `progress/`. Sprint 11 segue sem alteração de escopo.
