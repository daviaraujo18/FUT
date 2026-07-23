using FutSimulator.Core;

namespace FutSimulator.Tests.Core;

public class ResultTests
{
    [Fact]
    public void Success_CriarComValor_IsSuccessTrue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Failure_CriarComErro_IsFailureTrue()
    {
        var error = new Error("ERR", "mensagem");
        var result = Result<int>.Failure(error);

        Assert.True(result.IsFailure);
        Assert.Equal("ERR", result.Error.Code);
        Assert.Equal("mensagem", result.Error.Message);
    }

    [Fact]
    public void Failure_AcessarValue_LancaExcecao()
    {
        var result = Result<int>.Failure(new Error("ERR", "msg"));

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Success_AcessarError_LancaExcecao()
    {
        var result = Result<int>.Success(42);

        Assert.Throws<InvalidOperationException>(() => result.Error);
    }
}
