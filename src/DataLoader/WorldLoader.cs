using FutSimulator.Core;

namespace FutSimulator.DataLoader;

public static class WorldLoader
{
    public static Result<WorldData> Load(WorldDataPaths paths)
    {
        var erros = new List<string>();

        var clubesResult = ClubeLoader.Load(paths.Clubes);
        if (clubesResult.IsFailure)
            erros.Add(clubesResult.Error.Message);

        var jogadoresResult = JogadorLoader.Load(paths.Jogadores);
        if (jogadoresResult.IsFailure)
            erros.Add(jogadoresResult.Error.Message);

        var estadiosResult = EstadioLoader.Load(paths.Estadios);
        if (estadiosResult.IsFailure)
            erros.Add(estadiosResult.Error.Message);

        var configsResult = CompetitionConfigLoader.Load(paths.CompetitionConfigs);
        if (configsResult.IsFailure)
            erros.Add(configsResult.Error.Message);

        if (erros.Count > 0)
            return Error.From("LOAD_FAILED", string.Join("; ", erros));

        var clubes = clubesResult.Value;
        var jogadores = jogadoresResult.Value;
        var estadios = estadiosResult.Value;
        var configs = configsResult.Value;

        var estadioIds = estadios.Select(e => e.Id).ToHashSet();
        foreach (var clube in clubes)
        {
            if (!estadioIds.Contains(clube.EstadioId))
                erros.Add($"Clube '{clube.Nome}': referencia a estadio inexistente '{clube.EstadioId}'");
        }

        var clubeIds = clubes.Select(c => c.Id).ToHashSet();
        foreach (var jogador in jogadores)
        {
            if (jogador.ClubeOrigem == JogadorLoader.EmptyClubeId)
                continue;
            if (!clubeIds.Contains(jogador.ClubeOrigem))
                erros.Add($"Jogador '{jogador.Nome}': referencia a clube inexistente '{jogador.ClubeOrigem}'");
        }

        if (clubes.Count < 20)
            erros.Add($"Pool insuficiente de clubes: {clubes.Count} (minimo 20)");

        if (jogadores.Count < 400)
            erros.Add($"Pool insuficiente de jogadores: {jogadores.Count} (minimo 400)");

        if (configs.Count == 0)
            erros.Add("Nenhuma configuracao de competicao carregada (minimo 1)");

        if (erros.Count > 0)
            return Error.From("VALIDATION_FAILED", string.Join("; ", erros));

        return new WorldData(clubes, jogadores, estadios, configs);
    }
}
