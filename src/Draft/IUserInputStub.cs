namespace FutSimulator.Draft;

/// <summary>
/// Stub provisório para captura de input do usuário durante o Draft.
/// A implementação real será substituída na Sprint 10 (integração com UI/Console).
/// </summary>
public interface IUserInputStub
{
    /// <summary>
    /// Solicita que o usuário escolha um índice dentro do intervalo [indiceMin, indiceMax).
    /// </summary>
    int EscolherIndice(int indiceMin, int indiceMax);
}
