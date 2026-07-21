# Glossary — Fut Simulator

Definições oficiais dos termos usados na documentação. Fonte de verdade para nomenclatura.

---

**MatchState**
Estado completo e único de uma partida em execução. Contém `BallState`, `PlayerStates` (dos 22 jogadores), `Score`, `Clock`, `Possession` e o buffer de `Events` do tick corrente. Somente a Match Engine pode mutá-lo (RN-06). Não é persistido em save (NFR-08).

**TeamIdentity**
Descrição de como uma equipe joga. Passada para a Utility AI antes de cada partida. Contém Visão Tática, Funções Táticas Individuais, Pressão, Linha Defensiva, Amplitude, Ritmo, Construção e Transição. Obrigatória para iniciar qualquer partida (RN-27).

**Elenco**
Conjunto de exatos 20 jogadores de um `ClubeParticipante` naquela temporada. Produzido pelo Draft. Imutável até o fim da temporada (RN-11, RN-17).

**Escalação**
Configuração da equipe para uma partida específica: 11 titulares que respeitam a `Formação`, 9 reservas, capitão e cobradores. Alterável entre partidas, sempre usando jogadores do próprio `Elenco`. Distinta do `Elenco`.

**ClubeParticipante**
Instância de um `Clube` (entidade permanente do mundo) dentro de uma `Temporada` específica. Carrega `Elenco`, `Formação`, `Escalação` e `TeamIdentity` daquela temporada.

**Utility AI**
Sistema de tomada de decisão de cada jogador durante a partida. Avalia todas as ações possíveis a cada tick, atribui uma pontuação (utilidade) baseada em contexto, atributos, função tática, percepção e fadiga, e executa a ação de maior score. Não usa scripts (RN-01). Não conhece identidade de jogador (RN-02).

**Probability Engine**
Sistema que resolve o sucesso ou falha de ações escolhidas pela Utility AI (ex.: um passe é executado, mas sua precisão depende de uma probabilidade calculada). Responsável por injetar variabilidade na simulação. Toda aleatoriedade que consome vem do `RandomEngine` central (RN-29).

**Tick**
Unidade discreta de tempo lógico da Match Engine. A cada tick: atualiza-se World State e Perception, geram-se ações candidatas, calcula-se Utility, escolhe-se a ação, executa-se, atualiza-se MatchState.

**EventoDePartida**
Registro atômico de qualquer acontecimento relevante durante uma partida (passe, gol, cartão, escanteio, substituição etc.). Contém timestamp, jogadores envolvidos, coordenadas e dados específicos. É a **única fonte** das estatísticas (RN-09).

**Overall**
Atributo agregado calculado a partir dos atributos individuais de um jogador. **Somente para apresentação ao usuário**. Proibido usar em qualquer cálculo da Match Engine, Utility AI, Probability Engine, Draft ou Competition System (RN-03).

**Visão Tática**
Componente da `TeamIdentity`. Descreve a filosofia geral da equipe (ex.: posse, contra-ataque, jogo direto, bloco baixo, alta pressão). Modula os pesos da Utility AI.

**Função Tática**
Papel específico atribuído a um jogador dentro da estrutura tática (ex.: falso 9, ala apoiador, volante box-to-box, líbero). Junto com a posição e a `TeamIdentity`, define tendências de decisão da Utility AI para aquele jogador (RN-02 impede que a IA olhe para a identidade do jogador; ela olha para função + atributos + contexto).
