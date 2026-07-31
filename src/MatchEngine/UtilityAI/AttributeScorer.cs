namespace FutSimulator.MatchEngine;

internal sealed class AttributeScorer : IUtilityFactor
{
    public double Calcular(ScoringContext contexto, TipoAcao acao)
    {
        return acao switch
        {
            TipoAcao.Passe => Normalizar(contexto.Tecnicos.Passe),
            TipoAcao.Finalizar => Normalizar(contexto.Tecnicos.Finalizacao),
            TipoAcao.Conduzir => Normalizar(contexto.Tecnicos.Drible),
            TipoAcao.Cruzar => Normalizar(contexto.Tecnicos.Cruzamento),
            TipoAcao.BaterEscanteio => Normalizar(contexto.Tecnicos.Cruzamento),
            TipoAcao.BaterFalta => (Normalizar(contexto.Tecnicos.Passe) + Normalizar(contexto.Tecnicos.Finalizacao)) * 0.5,
            TipoAcao.Virar => Normalizar(contexto.Mentais.Decisao),
            TipoAcao.MoverBola => Normalizar(contexto.Fisicos.Velocidade),
            TipoAcao.OcuparEspaco => Normalizar(contexto.Mentais.Posicionamento),
            TipoAcao.Marcar => (Normalizar(contexto.Mentais.Posicionamento) + Normalizar(contexto.Mentais.Agressividade)) * 0.5,
            TipoAcao.Recuar => Normalizar(contexto.Mentais.Decisao),
            TipoAcao.Desarmar => (Normalizar(contexto.Mentais.Agressividade) + Normalizar(contexto.Fisicos.Forca)) * 0.5,
            TipoAcao.Cortar => (Normalizar(contexto.Tecnicos.Cabeceio) + Normalizar(contexto.Fisicos.Forca)) * 0.5,
            TipoAcao.CobrirLinhaPasse => (Normalizar(contexto.Mentais.Posicionamento) + Normalizar(contexto.Mentais.Decisao)) * 0.5,
            TipoAcao.DefenderPenalti => (Normalizar(contexto.Mentais.Decisao) + Normalizar(contexto.Mentais.Posicionamento)) * 0.5,
            TipoAcao.DefenderFinalizacao => (Normalizar(contexto.Mentais.Decisao) + Normalizar(contexto.Mentais.Posicionamento)) * 0.5,
            TipoAcao.SairGol => (Normalizar(contexto.Fisicos.Velocidade) + Normalizar(contexto.Mentais.Decisao)) * 0.5,
            TipoAcao.ReporBola => Normalizar(contexto.Tecnicos.Passe),
            _ => 0.0
        };
    }

    private static double Normalizar(int atributo) => atributo / 99.0;
}
