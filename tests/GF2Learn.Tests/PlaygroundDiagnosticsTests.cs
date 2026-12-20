using System.Runtime.InteropServices;
using GF2Learn.Web.Client.Services;

namespace GF2Learn.Tests;

public sealed class PlaygroundDiagnosticsTests
{
    private static readonly CSharpRunnerService Runner = new(new PlaygroundReferenceResolver(new RuntimeReferences()));

    [Theory]
    [InlineData("\r\n\r\nint number = 1", 3, "CS1002", "semikolon")]
    [InlineData("// gf2-setup: int start = 2;\n\nConsole.WriteLine(missing);", 3, "CS0103", "stavning")]
    [InlineData("int number = \"hej\";", 1, "CS0029", "typen")]
    [InlineData("class Person\n{\n    public int Age = missing;\n}", 3, "CS0103", "stavning")]
    [InlineData("var n = 0;\n\nclass Person {}\n\nConsole.WriteLine(missing);", 5, "CS0103", "stavning")]
    [InlineData("var s = Console.ReadLine(\n);\nConsole.WriteLine(missing);", 3, "CS0103", "stavning")]
    public async Task Maps_errors_to_the_original_editor_line(string code, int line, string id, string hint)
    {
        var result = await Run(code);
        Assert.False(result.Success);
        var parts = Assert.IsType<string>(result.Error).Split('\n');
        Assert.Equal(2, parts.Length);
        Assert.StartsWith($"Linje {line} · ", parts[0]);
        Assert.Contains(hint, parts[0]);
        Assert.StartsWith(id, parts[1]);
    }

    [Fact]
    public async Task First_error_follows_editor_order_even_when_types_move()
    {
        var result = await Run("Console.WriteLine(first);\nclass Person { public int Age = second; }");
        Assert.StartsWith("Linje 1 · ", result.Error);
        Assert.Contains("first", result.Error);
        Assert.DoesNotContain("second", result.Error);
    }

    [Fact]
    public async Task Generated_setup_has_no_invented_editor_line()
    {
        var result = await Run("// gf2-setup: int start = missing;\nConsole.WriteLine(1);");
        Assert.Contains("CS0103", result.Error);
        Assert.DoesNotContain("Linje", result.Error);
    }

    [Theory]
    [InlineData("int n = 0;\nConsole.WriteLine(1 / n);", "nul")]
    [InlineData("// gf2-input: abc\nint.Parse(Console.ReadLine());", "input")]
    [InlineData("class Person {}\nvar items = new Person[0];\nConsole.WriteLine(items[0]);", "indeks")]
    public async Task Unhandled_exceptions_are_errors_instead_of_program_output(string code, string hint)
    {
        var result = await Run(code);
        Assert.False(result.Success);
        Assert.Contains(hint, result.Error);
        Assert.Empty(result.Output);
    }

    [Fact]
    public async Task Student_output_is_never_mistaken_for_a_runtime_exception()
    {
        var result = await Run("Console.WriteLine(\"Fejl: prøv igen\");");
        Assert.True(result.Success, result.Error);
        Assert.Equal("Fejl: prøv igen", result.Output);
    }

    [Fact]
    public async Task Regular_playground_keeps_its_existing_output()
    {
        var result = await Runner.RunAsync("int n = 0;\nConsole.WriteLine(1 / n);", null, []);
        Assert.True(result.Success, result.Error);
        Assert.StartsWith("Fejl: ", result.Output);
    }

    private static Task<GF2Learn.Web.Client.Models.RunResult> Run(string code) =>
        Runner.RunAsync(code, null, [], stdinOverride: null, showStdinTraceInOutput: false,
            wrapExerciseMethod: false, exerciseDiagnostics: true);

    // Serve the test runtime's BCL through the same resolver used by the browser.
    private sealed class RuntimeReferences : HttpMessageHandler, IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(this, disposeHandler: false) { BaseAddress = new Uri("https://playground.invalid/") };

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var file = Path.GetFileName(request.RequestUri!.LocalPath);
            var path = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), file);
            return Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent(File.ReadAllBytes(path)) });
        }
    }
}
