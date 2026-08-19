# Relatório Bug Finder — Sprint 10 (Presentation.Text: Modo Texto + Input do Usuário) v1

> **Branch:** main (working tree não commitado)
> **Data:** 2026-08-19
> **Propósito:** Rodada independente de Bug Finder ausente no fechamento original da Sprint 10 (Tarefa 10.15 substituiu por autorrevisão do Code Specialist — débito de processo registrado em `iteration_10.md`/`_context.md`). Esta é a rodada independente que faltou, cobrindo todas as 15 tarefas (10.1-10.15), `src/Presentation.Text/*` e `src/Season/IMatchCommand.cs`/`SubstituicaoCommand.cs`/`AjusteTaticoCommand.cs`.

## Resumo

| Métrica | Valor |
|---------|-------|
| Total de cenários testados | 22 |
| Bugs encontrados | 5 |
| 🔴 Crítico | 1 |
| 🟠 Alto | 1 |
| 🟡 Médio | 1 |
| 🟢 Baixo | 2 |
| ⚪ Info | 0 |

## Bugs por Severidade

## Bug 1 — `Presentation.Text` é estruturalmente inalcançável a partir do processo real (`App/Program.cs`/`dotnet run`)

- Severidade: 🔴 Crítico
- RF/RN violado: RF-07, RF-23, RF-24, RF-25, NFR-08 (débito herdado da Tarefa 8.12/L17), RF-11, RF-14, RF-16
- Passos:
  1. Rodar `dotnet run --project src/App -- --novo-jogo` (ou `--continuar <caminho>`), como um usuário real faria.
  2. Observar a saída do processo.
  3. Inspecionar `src/App/App.csproj` — nenhuma `ProjectReference` para `Presentation.Text.csproj`.
  4. Inspecionar `src/Presentation.Text/Presentation.Text.csproj` — tem `ProjectReference` para `App.csproj` (sentido oposto).
- Atual: `Program.Main` imprime apenas "Mundo carregado: N clubes, M jogadores." (ou a linha equivalente de retomada) e o processo termina imediatamente — nenhum menu, nenhuma seleção de clube, nenhum Draft, nenhuma rodada, nenhum save/load acionável pelo usuário. `App` é o único projeto `OutputType=Exe` da solution e **não pode** referenciar `Presentation.Text` sem criar uma referência de projeto circular (`App` → `Presentation.Text` → `App`), que o `dotnet build` rejeita — confirmado na própria Linha do Tempo da Tarefa 10.3, que removeu duas `ProjectReference` de `App.csproj` justamente por esse motivo. Como consequência, `SeasonLoopConsole` (10.3), `SelecaoDeClubeConsole`/`IniciarFluxoDeTemporada(ComTeamSetup)` (10.6/10.9), `NarrativaDePartidaConsole` (10.7), `ComandoDePartidaConsole` (10.14) e `ResumoDeTemporadaConsole` (10.11) não são chamados por nenhum arquivo de produção — confirmado via `grep` em todo `src/`, retornando zero ocorrências fora dos próprios arquivos que os declaram. O "consumidor real" só existe dentro de `Tests.csproj`, que referencia ambos os projetos livremente e por isso nunca detectou o problema.
- Esperado: `iteration_10.md`/`_context.md` afirmam categoricamente que a Sprint 10 "fecha formalmente o maior débito arquitetural do projeto" (Tarefa 8.12/L17 — loop de temporada pausável + save/load real em produção) e que "`Presentation.Text` [é] o primeiro consumidor real que efetivamente pausa entre rodadas, salva sob demanda e retoma de um save". Rodar o executável real deveria, no mínimo, abrir a tela de seleção de clube (modo `--novo-jogo`) ou retomar diretamente no laço de menu (modo `--continuar`) — não apenas confirmar que os dados foram carregados e encerrar.
- Teste sugerido: um teste de integração de "smoke" que invoca `Program.Main` (ou executa o binário publicado) com stdin/stdout redirecionados para um `TextReader`/`TextWriter` fake, e afirma que o menu interativo (`"Escolha uma opcao:"`) aparece na saída — hoje inexistente; todos os testes de `Presentation.Text` chamam `SeasonLoopConsole`/telas diretamente, nunca via `Program.Main`. Esse teste teria pego o gap imediatamente. Corrigir provavelmente exige mover `Program.cs`/o ponto de entrada para um projeto novo (ex.: `Presentation.Text.Console` ou reestruturar quem referencia quem), não apenas adicionar uma chamada.

## Bug 2 — Telas da Sprint 10 não estão encadeadas entre si em nenhum ponto de produção (10.6→10.9→10.3 e 10.13/10.14→10.3 nunca se conectam)

- Severidade: 🟠 Alto
- RF/RN violado: RF-11, RF-14, RF-16, RF-17
- Passos:
  1. Buscar por chamadas a `SelecaoDeClubeConsole.IniciarFluxoDeTemporada`/`IniciarFluxoDeTemporadaComTeamSetup` fora de `SelecaoDeClubeConsole.cs` e de testes.
  2. Buscar por chamadas a `ComandoDePartidaConsole.OferecerCapturaDeComando` fora de `ComandoDePartidaConsole.cs` e de testes.
  3. Buscar por chamadas a `NarrativaDePartidaConsole.Exibir`/`ExibirAsync` fora do próprio arquivo e de testes.
  4. Inspecionar `SeasonLoopConsole.ObterComandoDoUsuario` — o único menu de produção que de fato existe.
- Atual: nenhuma das três buscas retorna ocorrência em código de produção — apenas nos próprios arquivos-fonte e em `tests/`. `SeasonLoopConsole.ObterComandoDoUsuario` oferece apenas `Continuar`/`Salvar e continuar`/`Salvar e sair`/`Sair sem salvar`/`Ver classificacao`/`Configurar equipe`/`Ver artilharia` — nenhuma opção para capturar um comando de partida (substituição/ajuste tático, 10.13/10.14) nem para exibir a narrativa de uma partida concluída (10.7). Mesmo assumindo que o Bug 1 seja corrigido e o processo real chame `SeasonLoopConsole.Executar`, o fluxo inicial "seleção de clube → Draft → Team Setup" (10.6/10.9) e a captura de `IMatchCommand` (10.13/10.14) continuariam inacessíveis — cada tela funciona isoladamente (e é testada isoladamente), mas nunca foram unificadas num fluxo real de jogo.
- Esperado: o laço real do jogo deveria, no mínimo, (a) iniciar por `SelecaoDeClubeConsole` num novo jogo, e (b) oferecer, a cada rodada/partida, a opção de acompanhar a narrativa (10.7) e de registrar um comando de partida (10.14) — mesmo que este último apenas exiba a mensagem "será aplicado na Sprint 11", como já faz `ComandoDePartidaConsole`.
- Teste sugerido: teste de integração ponta a ponta que, a partir de `Program.Main`/de um ponto de entrada corrigido, com stdin fake simulando a sequência completa (escolher clube → Draft → Team Setup → ver narrativa da primeira partida → registrar substituição → continuar rodadas → fim de temporada), confirma que cada tela é de fato alcançada em sequência — hoje só existem testes unitários por tela, nenhum cobre a cadeia completa via um único ponto de entrada real.

## Bug 3 — `ComandoDePartidaConsole.CapturarAjusteTatico` pede um índice numérico cru (0-200) mesmo para componentes enumerados, sem listar os valores válidos

- Severidade: 🟡 Médio
- RF/RN violado: RF-17 (estrutural), usabilidade de input do usuário
- Passos:
  1. Chamar `ComandoDePartidaConsole.OferecerCapturaDeComando` e escolher `[2] Ajuste tatico`.
  2. Escolher o componente `VisaoTatica` (ou `Construcao`/`Transicao`).
  3. Observar o prompt seguinte: `"Novo valor para VisaoTatica:"`, aceitando qualquer inteiro em `[0, 200)`.
- Atual: diferente de `TeamSetupConsole.CapturarEnum<TEnum>` (Tarefa 10.9), que lista cada valor do enum com um índice amigável (`[0] Ofensiva`, `[1] Equilibrada`, ...) antes de capturar a escolha, `ComandoDePartidaConsole.CapturarAjusteTatico` sempre pede um inteiro cru via `EscolherIndice(0, 200)` — para um componente enumerado, o usuário precisa adivinhar o valor inteiro subjacente do enum (`Enum.IsDefined(typeof(VisaoTatica), novoValor)`) sem nenhuma pista na tela. Sem crash — `AjusteTaticoCommand.Criar` rejeita valores inválidos com `"VALOR_FORA_DO_DOMINIO"` e o loop pede para tentar de novo — mas o usuário nunca é informado de quais são os valores válidos, podendo entrar em loop de tentativa-e-erro indefinido sem uma pista sequer.
- Esperado: para componentes enumerados (`VisaoTatica`/`Construcao`/`Transicao`), a tela deveria listar os valores nomeados com índice (mesmo padrão já usado em `TeamSetupConsole.CapturarEnum<TEnum>`), e só usar `EscolherIndice(0, 101)` cru para os componentes numéricos (`Pressao`/`LinhaDefensiva`/`Amplitude`/`Ritmo`).
- Teste sugerido: teste que verifica que, ao escolher um componente enumerado, a saída (`TextWriter`) contém a listagem nomeada dos valores do enum correspondente antes do prompt de escolha — hoje ausente em `ComandoDePartidaConsoleTests.cs`.

## Bug 4 — `EOF` na entrada do usuário propaga `InvalidOperationException` não tratada, sem captura em nenhum ponto de produção

- Severidade: 🟢 Baixo
- RF/RN violado: robustez de input do usuário (edge case de fluxo alternativo)
- Passos:
  1. Executar qualquer tela que use `ConsoleUserInput.EscolherIndice` (ex.: `SeasonLoopConsole.ObterComandoDoUsuario`) com uma entrada (`TextReader`) que atinja EOF antes de fornecer um valor válido (ex.: pipe fechado, `Ctrl+D`, arquivo de input truncado).
  2. Observar a exceção lançada.
  3. Buscar por `try`/`catch` em torno de qualquer chamada a `EscolherIndice` em código de produção.
- Atual: `ConsoleUserInput.EscolherIndice` lança `InvalidOperationException` deliberadamente documentada ("Entrada do usuario encerrada inesperadamente (EOF)..."), mas nenhuma tela de `Presentation.Text` nem `Program.cs` captura essa exceção — se/quando o Bug 1 for corrigido e o processo real vier a usar `ConsoleUserInput`, um EOF de stdin faria o processo terminar com uma stack trace crua exibida ao usuário, em vez de uma mensagem amigável de encerramento.
- Esperado: pelo menos um ponto de captura (idealmente no ponto de entrada real, uma vez corrigido o Bug 1) que transforme essa exceção numa mensagem de saída limpa ("Entrada encerrada, encerrando o jogo.") em vez de propagar a stack trace ao usuário final.
- Teste sugerido: teste que simula EOF (via `StringReader` vazio) em qualquer tela que dependa de `IUserInputStub` e confirma que a exceção resultante é tratada de forma amigável no nível mais alto do fluxo, não apenas documentada como comportamento esperado do método isolado.

## Bug 5 — `TeamSetupConsole.CapturarJogadores` não exclui jogadores já escolhidos, obrigando o usuário a refazer as 20 escolhas do zero em caso de duplicidade

- Severidade: 🟢 Baixo
- RF/RN violado: RF-14/RF-15 (usabilidade de captura de escalação)
- Passos:
  1. Chamar `TeamSetupConsole.Executar` para um clube com elenco suficiente.
  2. Ao capturar os 11 titulares, escolher o mesmo índice de elenco em dois slots titulares diferentes (ex.: índice 3 duas vezes).
  3. Completar as 20 escolhas (11 titulares + 9 reservas).
  4. Observar o resultado de `Escalacao.Criar`.
- Atual: `CapturarJogadores` não remove/marca jogadores já escolhidos em slots anteriores — o mesmo índice do elenco pode ser escolhido para múltiplos slots. A duplicidade só é detectada ao final de todas as 20 escolhas, por `Escalacao.Criar` (`"JOGADOR_REPETIDO"`), o que reinicia o laço `while (true)` de `CapturarEscalacaoValida` inteiro — o usuário precisa refazer as 20 escolhas (11 titulares + 9 reservas + capitão + 3 cobradores opcionais) do zero por causa de um único erro de digitação.
- Esperado: a tela poderia (a) excluir dinamicamente jogadores já escolhidos das opções seguintes, ou (b) ao menos avisar/rejeitar a escolha duplicada no momento em que ela ocorre, em vez de só no fim de todo o fluxo. Não é bug funcional — a validação de negócio existe e é corretamente reaproveitada (RN respeitada) — é puramente usabilidade.
- Teste sugerido: teste que simula uma fila de comandos com um índice repetido entre titular e reserva e confirma quantas interações o usuário precisa repetir até uma escalação válida — hoje `TeamSetupConsoleTests.cs` (4 testes) não cobre esse cenário.

## Cenários Testados (sem bugs)

- `ConsoleUserInput.EscolherIndice`: rejeita índice fora do intervalo `[min, max)` com nova tentativa; rejeita entrada não numérica com nova tentativa; aceita espaços em branco ao redor do número (`Trim()`); nunca lança exceção para entrada inválida (apenas para EOF, ver Bug 4).
- `SelecaoDeClubeConsole.SelecionarClube`: lança `ArgumentException` explícita para lista de clubes vazia (nunca índice fora de faixa silencioso); `ArgumentNullException` para todos os parâmetros obrigatórios.
- `SelecaoDeClubeConsole.IniciarFluxoDeTemporada`: encaminha corretamente o `InvalidOperationException` de falha de Draft; localiza o clube do usuário por `Id`, não por índice posicional (resistente a reordenação de `WorldData.Clubes`).
- `Escalacao.Criar` (via `TeamSetupConsole`): detecta corretamente jogador repetido entre titulares+reservas, capitão fora dos titulares, e cobradores fora da escalação combinada — todos com mensagem de erro e nova tentativa, nunca exceção não tratada.
- `TeamIdentity.Criar` (via `TeamSetupConsole.CapturarValorPercentual`): clamp 0-100 correto, nunca lança exceção para valores fora do range (mas `EscolherIndice(0, 101)` já impede valores >100 na captura via console, então o clamp nunca é exercitado por essa tela especificamente — comportamento coerente).
- `ClassificacaoConsole.Formatar`/`ArtilhariaConsole.Formatar`/`ResumoDeTemporadaConsole.Formatar`: lidam corretamente com listas/rankings vazios (cabeçalhos sem linhas, sem exceção); nomes de clube/jogador caem para o `Guid`/Id quando o dicionário de nomes não contém a entrada, nunca lançam `KeyNotFoundException`.
- `EventLogFormatter.Formatar` (BF9-2, Tarefa 10.5): desempate canônico compartilhado com `EstatisticaAggregator.EmOrdemCanonica` confirmado — múltiplas permutações de entrada com mesmo `TimestampTick` produzem sempre a mesma string de saída.
- `NarrativaDePartidaConsole.Exibir`/`ExibirAsync`: modo sem renderização (RF-16) omite corretamente o log linha a linha, mantendo apenas o placar final; velocidades 1x/2x/4x/8x dividem corretamente o intervalo base sem alterar conteúdo/ordem das linhas.
- `SubstituicaoCommand.Criar`: rejeita corretamente `JogadorQueSai`/`JogadorQueEntra` default, iguais entre si, fora de titulares/reservas respectivamente, e minuto fora de `[0, 120]` (domínio já corrigido pela autorrevisão do Code Specialist, confirmado).
- `AjusteTaticoCommand.Criar`: rejeita corretamente valores numéricos fora de `[0, 100]` para componentes numéricos e valores não definidos do enum para componentes enumerados (`Enum.IsDefined`); `default`/`ComponenteTatico` inválido cai no `default` do `switch` (`COMPONENTE_DESCONHECIDO`), nunca lança exceção não tratada.
- `SeasonLoopConsole.Executar`: guarda defensiva contra loop infinito (`if (!passo.AlgumTorneioProgrediu) break;`) mesmo que a premissa de "todo passo progride algo" deixe de valer no futuro; opções "Ver classificação"/"Configurar equipe"/"Ver artilharia" corretamente reexibem o menu sem avançar a temporada (não consomem um `ExecutarProximoPasso`); menu com/sem `usuarioClubeId` oferece o conjunto de opções correto em cada caso.
- Cadeia de DI (L19) `CompositionRoot` → `AppHost` → `SeasonLoopOrquestrador` → `Presentation.Text`: `Assert.Same` confirmado nos testes existentes (`CompositionRootSaveLoadTests`) antes e depois de save/load — nenhuma violação encontrada nesta rodada (mas ver Bug 1: essa cadeia só é exercitada em teste, nunca no processo real).
- Encapsulamento RN-06: nenhum tipo público de `Presentation.Text` referencia tipo `internal` de `MatchEngine` (confirmado por leitura de código — `NarrativaDePartidaConsole`/`SeasonLoopConsole` só tocam `MatchResult`/`EventoDePartida`, API pública).
- `PersistenceEncapsulamentoTests`/`PresentationTextEncapsulamentoTests`: varredura por reflexão não encontrou violação nova.

## Veredito Final

**Não recomendado fechar a Sprint 10 como está** sem, no mínimo, triagem explícita do Bug 1 pelo CTO. Diferente dos achados típicos de bug encontrados em sprints anteriores (regressões pontuais, edge cases de validação), o Bug 1 invalida a alegação central de fechamento da sprint: a Sprint 10 foi planejada e documentada precisamente para "fechar o maior débito arquitetural do projeto" (loop pausável + save/load real em produção, herdado da Tarefa 8.12/L17), mas o resultado real é que **nenhum usuário consegue, hoje, rodar o jogo e chegar a qualquer tela interativa** — o `dotnet test` 100% verde (1319/1319) mediu exclusivamente comportamento exercitado por chamadas diretas de teste, nunca o caminho real do processo (`Program.Main`), e por isso não pegou o problema. Esse é o mesmo padrão de risco identificado pela lição L17 (mecanismo pronto e testado ≠ funcionalidade utilizável) e pelo corolário L19 (consumidor real não basta, é preciso confirmar toda a cadeia) — mas desta vez a lacuna não é "ninguém chama ainda", é uma referência de projeto circular que impede fisicamente `App.csproj` de chamar `Presentation.Text`. Recomenda-se registrar como **prioridade #1 de correção antes de qualquer fechamento formal da Sprint 10**, possivelmente exigindo uma pequena reestruturação de projetos (ex.: mover o ponto de entrada `Program.cs`/`Main` para um projeto novo que referencie tanto `App` quanto `Presentation.Text`, ou inverter a direção de dependência). Os Bugs 2-5 são secundários e não bloqueiam nada isoladamente, mas o Bug 2 (telas não encadeadas) deve ser corrigido junto do Bug 1, já que corrigir apenas a referência de projeto sem também ligar `SelecaoDeClubeConsole`/`ComandoDePartidaConsole`/`NarrativaDePartidaConsole` ao laço real deixaria a sprint parcialmente fechada de novo.
