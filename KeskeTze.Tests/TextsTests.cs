using KeskeTze.Core;

namespace KeskeTze.Tests;

public sealed class TextsTests
{
    private static readonly TaskItem Notepad = FakeSystem.Process(1234, "notepad");

    [Fact]
    public void TheMessagesAreTheAgreedOnes()
    {
        Assert.True(Local.TryUse("es"));
        Assert.Equal("Proceso terminado", Texts.Of(new StopResult(Notepad, StopOutcome.Stopped)));
        Assert.Equal("Acción bloqueada: proceso vital", Texts.Of(new StopResult(Notepad, StopOutcome.Protected)));
        Assert.Equal("Error: Acceso denegado", Texts.Of(new StopResult(Notepad, StopOutcome.AccessDenied)));
        Assert.True(Local.TryUse("en"));
        Assert.Equal("Process ended", Texts.Of(new StopResult(Notepad, StopOutcome.Stopped)));
        Assert.False(Local.TryUse("fr"));
    }

    [Theory]
    [InlineData("es")]
    [InlineData("en")]
    public void EveryOutcomeAndStateHasItsText(string language)
    {
        Local.TryUse(language);
        foreach (var item in new[] { Notepad, FakeSystem.Service("Fax", "Fax") })
        {
            var texts = Enum.GetValues<StopOutcome>().Select(outcome => Texts.Of(new StopResult(item, outcome, "x"))).ToList();
            Assert.Equal(texts.Count, texts.Distinct().Count());
        }

        Assert.Equal(4, Enum.GetValues<TaskState>().Select(Texts.Of).Distinct().Count());
    }

    [Fact]
    public void TheSummaryNamesTheFirstFailure()
    {
        Local.TryUse("es");
        StopResult[] results = [new(Notepad, StopOutcome.Stopped), new(FakeSystem.Process(9, "calc"), StopOutcome.AccessDenied)];
        Assert.Equal("Terminados: 1 de 2. calc: Error: Acceso denegado.", Texts.Summary(results));
        Assert.Equal("Proceso terminado (notepad).", Texts.Summary(results[..1]));
    }

    [Fact]
    public void TheExplanationSaysWhatIsNotKnown()
    {
        Local.TryUse("es");
        var text = Texts.Of(new TaskDetails(Notepad with { IsCritical = true }, null, null, null, ["Fax"]));
        Assert.Contains("Su autor no explica para qué sirve.", text, StringComparison.Ordinal);
        Assert.Contains("Fabricante: No se sabe", text, StringComparison.Ordinal);
        Assert.Contains("Servicios que contiene: Fax", text, StringComparison.Ordinal);
        Assert.Contains("Windows lo necesita", text, StringComparison.Ordinal);
    }
}
