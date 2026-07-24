namespace FutSimulator.Draft;

/// <summary>
/// Stub provisório para captura de input do usuário durante o Draft.
/// Sempre retorna 0 (primeiro candidato) — implementação real será na Sprint 10
/// (integração com UI/Console).
/// </summary>
public sealed class UserInputStubConsole : IUserInputStub
{
    public int EscolherIndice(int indiceMin, int indiceMax)
    {
        // Stub: sempre retorna 0 (primeiro candidato).
        // Implementação real na Sprint 10 consultará o usuário via console.
        return 0;
    }
}
