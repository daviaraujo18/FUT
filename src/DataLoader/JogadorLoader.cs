using System.Text.Json;
using FutSimulator.Core;
using FutSimulator.World;
using static FutSimulator.DataLoader.JsonHelpers;

namespace FutSimulator.DataLoader;

public static class JogadorLoader
{
    /// <summary>Sentinel value used when clubeOrigem is not provided in JSON.</summary>
    public static readonly ClubeId EmptyClubeId = ClubeId.From(Guid.Empty.ToString());

    public static Result<IReadOnlyList<Jogador>> Load(string filePath)
    {
        if (!File.Exists(filePath))
            return Error.From("FILE_NOT_FOUND", $"Arquivo nao encontrado: {filePath}");

        JsonDocument doc;
        try
        {
            var json = File.ReadAllText(filePath);
            doc = JsonDocument.Parse(json);
        }
        catch (Exception ex)
        {
            return Error.From("LOAD_ERROR", $"Erro ao ler arquivo: {ex.Message}");
        }

        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            return Error.From("INVALID_JSON", "Raiz do JSON deve ser um array");

        var jogadores = new List<Jogador>();
        var ids = new HashSet<string>();

        int index = 0;
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            if (!element.TryGetProperty("id", out var idProp) || !TryGetString(idProp, out var idStr) || string.IsNullOrWhiteSpace(idStr))
                return Error.From("MISSING_FIELD", $"Jogador[{index}]: campo 'id' e obrigatorio");

            if (!ids.Add(idStr))
                return Error.From("DUPLICATE_ID", $"Jogador[{index}]: id '{idStr}' duplicado");

            if (!element.TryGetProperty("nome", out var nomeProp) || !TryGetString(nomeProp, out var nome) || string.IsNullOrWhiteSpace(nome))
                return Error.From("MISSING_FIELD", $"Jogador[{index}]: campo 'nome' e obrigatorio");

            if (!element.TryGetProperty("posicaoPrincipal", out var posProp) || !TryGetString(posProp, out var posStr))
                return Error.From("MISSING_FIELD", $"Jogador[{index}]: campo 'posicaoPrincipal' e obrigatorio");

            if (!Enum.TryParse<Posicao>(posStr, true, out var posicao) || !Enum.IsDefined(typeof(Posicao), posicao))
                return Error.From("INVALID_POSICAO", $"Jogador[{index}]: posicao '{posStr}' invalida");

            // Bug 5: Case-insensitive check for 'overall' (RN-03)
            if (PossuiPropriedadeOverall(element))
                return Error.From("OVERALL_NOT_ALLOWED", $"Jogador[{index}]: campo 'overall' nao e permitido (RN-03)");

            var tecnicos = LoadAtributosTecnicos(element, index);
            if (tecnicos.IsFailure) return Result<IReadOnlyList<Jogador>>.Failure(tecnicos.Error);

            var fisicos = LoadAtributosFisicos(element, index);
            if (fisicos.IsFailure) return Result<IReadOnlyList<Jogador>>.Failure(fisicos.Error);

            var mentais = LoadAtributosMentais(element, index);
            if (mentais.IsFailure) return Result<IReadOnlyList<Jogador>>.Failure(mentais.Error);

            // Bug 3 + Bug 10: Idade null/range validation (RN-23: nao gerar dados ficticios)
            var idadeResult = TryLoadIdade(element, index);
            if (idadeResult.IsFailure) return Result<IReadOnlyList<Jogador>>.Failure(idadeResult.Error);
            var idade = idadeResult.Value;

            if (!element.TryGetProperty("nacionalidade", out var nacProp) || !TryGetString(nacProp, out var nac) || string.IsNullOrWhiteSpace(nac))
                return Error.From("MISSING_FIELD", $"Jogador[{index}]: campo 'nacionalidade' e obrigatorio");
            var nacionalidade = nac;

            if (!element.TryGetProperty("clubeOrigem", out var coProp) || !TryGetString(coProp, out var clubeStr) || string.IsNullOrWhiteSpace(clubeStr))
                return Error.From("MISSING_FIELD", $"Jogador[{index}]: campo 'clubeOrigem' e obrigatorio");
            var clubeOrigem = ClubeId.From(clubeStr);

            // Bug 7: posicoesSecundarias invalidas agora geram erro (RF-27)
            var posicoesSecResult = LoadPosicoesSecundarias(element, index);
            if (posicoesSecResult.IsFailure) return Result<IReadOnlyList<Jogador>>.Failure(posicoesSecResult.Error);

            jogadores.Add(new Jogador(
                JogadorId.From(idStr),
                nome,
                idade,
                nacionalidade,
                posicao,
                posicoesSecResult.Value,
                tecnicos.Value,
                fisicos.Value,
                mentais.Value,
                clubeOrigem
            ));

            index++;
        }

        return Result<IReadOnlyList<Jogador>>.Success(jogadores);
    }

    /// <summary>Verifica se o elemento JSON possui uma propriedade 'overall' (case-insensitive).</summary>
    private static bool PossuiPropriedadeOverall(JsonElement element)
    {
        foreach (var prop in element.EnumerateObject())
        {
            if (string.Equals(prop.Name, "overall", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>Tenta carregar idade com validação de null e range (15-50).</summary>
    private static Result<int> TryLoadIdade(JsonElement element, int index)
    {
        if (!element.TryGetProperty("idade", out var idadeProp))
            return Error.From("IDADE_OBRIGATORIA", $"Jogador[{index}]: campo 'idade' e obrigatorio"); // RN-23: sem default ficticio

        if (!TryGetInt32(idadeProp, out int idade))
            return Error.From("IDADE_INVALIDA", $"Jogador[{index}]: campo 'idade' deve ser um numero inteiro");
        if (idade < 15 || idade > 50)
            return Error.From("IDADE_INVALIDA", $"Jogador[{index}]: idade '{idade}' fora do intervalo permitido (15-50)");

        return Result<int>.Success(idade);
    }

    /// <summary>Carrega lista de posicoes secundarias, retornando erro se alguma for invalida (RF-27).</summary>
    private static Result<IReadOnlyList<Posicao>> LoadPosicoesSecundarias(JsonElement element, int index)
    {
        var posicoesSec = new List<Posicao>();
        if (!element.TryGetProperty("posicoesSecundarias", out var posSecProp))
            return Result<IReadOnlyList<Posicao>>.Success(posicoesSec);

        if (posSecProp.ValueKind != JsonValueKind.Array)
            return Error.From("INVALID_FIELD", $"Jogador[{index}]: campo 'posicoesSecundarias' deve ser um array");

        foreach (var p in posSecProp.EnumerateArray())
        {
            if (!TryGetString(p, out var ps))
                return Error.From("POSICAO_SECUNDARIA_INVALIDA",
                    $"Jogador[{index}]: posicao secundaria invalida (nao e uma string)");

            if (!Enum.TryParse<Posicao>(ps, true, out var posSec) || !Enum.IsDefined(typeof(Posicao), posSec))
                return Error.From("POSICAO_SECUNDARIA_INVALIDA",
                    $"Jogador[{index}]: posicao secundaria '{ps}' invalida");

            posicoesSec.Add(posSec);
        }

        return Result<IReadOnlyList<Posicao>>.Success(posicoesSec);
    }

    /// <summary>Lê um atributo numérico de um objeto JSON, validando presença, tipo e range 1-99.</summary>
    private static Result<int> LerAtributo(JsonElement obj, string prop, int index, string categoria)
    {
        if (!obj.TryGetProperty(prop, out var p))
            return Error.From("ATRIBUTO_INVALIDO", $"Jogador[{index}]: campo '{categoria}.{prop}' ausente");

        if (!TryGetInt32(p, out var val))
            return Error.From("ATRIBUTO_INVALIDO", $"Jogador[{index}]: campo '{categoria}.{prop}' deve ser um numero");

        if (val < 1 || val > 99)
            return Error.From("ATRIBUTO_INVALIDO", $"Jogador[{index}]: campo '{categoria}.{prop}' deve estar entre 1 e 99");

        return Result<int>.Success(val);
    }

    private static Result<AtributosTecnicos> LoadAtributosTecnicos(JsonElement element, int index)
    {
        if (!element.TryGetProperty("tecnicos", out var tec))
            return Error.From("MISSING_FIELD", $"Jogador[{index}]: campo 'tecnicos' e obrigatorio");

        var passe = LerAtributo(tec, "passe", index, "tecnicos");
        if (passe.IsFailure) return Result<AtributosTecnicos>.Failure(passe.Error);
        var finalizacao = LerAtributo(tec, "finalizacao", index, "tecnicos");
        if (finalizacao.IsFailure) return Result<AtributosTecnicos>.Failure(finalizacao.Error);
        var drible = LerAtributo(tec, "drible", index, "tecnicos");
        if (drible.IsFailure) return Result<AtributosTecnicos>.Failure(drible.Error);
        var cruzamento = LerAtributo(tec, "cruzamento", index, "tecnicos");
        if (cruzamento.IsFailure) return Result<AtributosTecnicos>.Failure(cruzamento.Error);
        var chuteDeLonge = LerAtributo(tec, "chuteDeLonge", index, "tecnicos");
        if (chuteDeLonge.IsFailure) return Result<AtributosTecnicos>.Failure(chuteDeLonge.Error);
        var cabeceio = LerAtributo(tec, "cabeceio", index, "tecnicos");
        if (cabeceio.IsFailure) return Result<AtributosTecnicos>.Failure(cabeceio.Error);

        return new AtributosTecnicos(
            passe.Value, finalizacao.Value, drible.Value,
            cruzamento.Value, chuteDeLonge.Value, cabeceio.Value
        );
    }

    private static Result<AtributosFisicos> LoadAtributosFisicos(JsonElement element, int index)
    {
        if (!element.TryGetProperty("fisicos", out var fis))
            return Error.From("MISSING_FIELD", $"Jogador[{index}]: campo 'fisicos' e obrigatorio");

        var velocidade = LerAtributo(fis, "velocidade", index, "fisicos");
        if (velocidade.IsFailure) return Result<AtributosFisicos>.Failure(velocidade.Error);
        var forca = LerAtributo(fis, "forca", index, "fisicos");
        if (forca.IsFailure) return Result<AtributosFisicos>.Failure(forca.Error);
        var resistencia = LerAtributo(fis, "resistencia", index, "fisicos");
        if (resistencia.IsFailure) return Result<AtributosFisicos>.Failure(resistencia.Error);
        var agilidade = LerAtributo(fis, "agilidade", index, "fisicos");
        if (agilidade.IsFailure) return Result<AtributosFisicos>.Failure(agilidade.Error);

        return new AtributosFisicos(
            velocidade.Value, forca.Value, resistencia.Value, agilidade.Value
        );
    }

    private static Result<AtributosMentais> LoadAtributosMentais(JsonElement element, int index)
    {
        if (!element.TryGetProperty("mentais", out var men))
            return Error.From("MISSING_FIELD", $"Jogador[{index}]: campo 'mentais' e obrigatorio");

        var decisao = LerAtributo(men, "decisao", index, "mentais");
        if (decisao.IsFailure) return Result<AtributosMentais>.Failure(decisao.Error);
        var posicionamento = LerAtributo(men, "posicionamento", index, "mentais");
        if (posicionamento.IsFailure) return Result<AtributosMentais>.Failure(posicionamento.Error);
        var lideranca = LerAtributo(men, "lideranca", index, "mentais");
        if (lideranca.IsFailure) return Result<AtributosMentais>.Failure(lideranca.Error);
        var agressividade = LerAtributo(men, "agressividade", index, "mentais");
        if (agressividade.IsFailure) return Result<AtributosMentais>.Failure(agressividade.Error);

        return new AtributosMentais(
            decisao.Value, posicionamento.Value, lideranca.Value, agressividade.Value
        );
    }
}
