using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text;
using GF2Learn.Web.Client.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

namespace GF2Learn.Web.Client.Services;

public sealed class CSharpRunnerService(PlaygroundReferenceResolver referenceResolver)
{
    private StepwiseConsoleHost? _stepwiseHost;
    private string? _stepwiseHostCode;
    /// <summary>First WASM compile loads BCL metadata over the network — needs more than a few seconds.</summary>
    private const int CompileTimeoutMs = 30_000;
    private const int RunTimeoutMs = 5_000;

    public Task<RunResult> RunAsync(
        string code,
        string? expectedOutput,
        IReadOnlyList<string> extraRefs,
        CancellationToken cancellationToken = default) =>
        RunAsync(code, expectedOutput, extraRefs, stdinOverride: null, showStdinTraceInOutput: true, wrapExerciseMethod: false, cancellationToken);

    public Task<RunResult> RunAsync(
        string code,
        string? expectedOutput,
        IReadOnlyList<string> extraRefs,
        IReadOnlyList<string>? stdinOverride,
        bool showStdinTraceInOutput,
        CancellationToken cancellationToken = default) =>
        RunAsync(code, expectedOutput, extraRefs, stdinOverride, showStdinTraceInOutput, wrapExerciseMethod: false, cancellationToken);

    // The WebAssembly linker cannot see the calls compiled from exercise 9 at runtime.
    [DynamicDependency(nameof(string.ToUpper), typeof(string))]
    [DynamicDependency(nameof(string.ToLower), typeof(string))]
    public async Task<RunResult> RunAsync(
        string code,
        string? expectedOutput,
        IReadOnlyList<string> extraRefs,
        IReadOnlyList<string>? stdinOverride,
        bool showStdinTraceInOutput,
        bool wrapExerciseMethod,
        CancellationToken cancellationToken = default,
        bool exerciseDiagnostics = false)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return new RunResult
            {
                Success = false,
                Error = "Ingen kode at køre."
            };
        }

        var sw = Stopwatch.StartNew();
        using var compileCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        compileCts.CancelAfter(CompileTimeoutMs);

        try
        {
            var coreRefs = await referenceResolver.GetCoreReferencesAsync(compileCts.Token);
            var extraMetadata = await referenceResolver.GetExtraReferencesAsync(extraRefs, compileCts.Token);

            if (coreRefs.IsDefaultOrEmpty)
            {
                return new RunResult
                {
                    Success = false,
                    Error = "Kunne ikke indlæse C#-runtime. Genindlæs siden og prøv igen.",
                    Elapsed = sw.Elapsed
                };
            }

            var references = coreRefs.AddRange(extraMetadata);
            var prepared = PlaygroundSourceBuilder.Prepare(code, mapEditorLines: exerciseDiagnostics && !wrapExerciseMethod);
            if (stdinOverride is not null)
                prepared = prepared with { StdinLines = stdinOverride };

            var source = wrapExerciseMethod
                ? PlaygroundSourceBuilder.BuildExerciseMethodEntryPointSource(code, showStdinTraceInOutput)
                : PlaygroundSourceBuilder.BuildEntryPointSource(prepared, showStdinTraceInOutput,
                    propagateRuntimeErrors: exerciseDiagnostics);
            var tree = CSharpSyntaxTree.ParseText(
                source,
                CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp12));

            var compilation = CSharpCompilation.Create(
                $"Playground_{Guid.NewGuid():N}",
                [tree],
                references,
                new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    concurrentBuild: false,
                    optimizationLevel: OptimizationLevel.Release));

            await using var peStream = new MemoryStream();
            var emitResult = compilation.Emit(peStream, cancellationToken: compileCts.Token);

            if (!emitResult.Success)
            {
                sw.Stop();
                return new RunResult
                {
                    Success = false,
                    Error = exerciseDiagnostics
                        ? FormatExerciseDiagnostic(emitResult.Diagnostics, code)
                        : FormatDiagnostics(emitResult.Diagnostics),
                    Elapsed = sw.Elapsed
                };
            }

            peStream.Position = 0;
            var assembly = Assembly.Load(peStream.ToArray());
            var type = assembly.GetType("__PlaygroundEntry")
                ?? throw new InvalidOperationException("Kunne ikke finde entry point.");

            var method = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)
                ?? throw new InvalidOperationException("Kunne ikke finde Run-metoden.");

            using var runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            runCts.CancelAfter(RunTimeoutMs);
            var output = await Task.Run(() => InvokeRun(method, unwrap: !exerciseDiagnostics), runCts.Token);
            sw.Stop();
            var normalizedOutput = NormalizeOutput(output);
            bool? expectedMatch = string.IsNullOrWhiteSpace(expectedOutput)
                ? null
                : normalizedOutput == NormalizeOutput(expectedOutput);

            return new RunResult
            {
                Success = true,
                Output = normalizedOutput,
                ExpectedMatch = expectedMatch,
                Elapsed = sw.Elapsed
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            return new RunResult
            {
                Success = false,
                Error = compileCts.IsCancellationRequested
                    ? "Kompilering tog for lang tid (timeout efter 30 sekunder). Prøv igen — første kørsel kan være langsom."
                    : "Koden kørte for længe (timeout efter 5 sekunder).",
                Elapsed = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new RunResult
            {
                Success = false,
                Error = exerciseDiagnostics && ex is TargetInvocationException { InnerException: { } cause }
                    ? FormatExerciseException(cause)
                    : FormatExceptionMessage(ex),
                Elapsed = sw.Elapsed
            };
        }
    }

    private static string InvokeRun(MethodInfo method, bool unwrap = true)
    {
        try
        {
            return method.Invoke(null, null) as string ?? string.Empty;
        }
        catch (TargetInvocationException ex) when (unwrap)
        {
            throw ex.InnerException ?? ex;
        }
    }

    private static string FormatExceptionMessage(Exception ex)
    {
        var current = ex;
        while (current is TargetInvocationException { InnerException: not null } tie)
            current = tie.InnerException;
        while (current is AggregateException { InnerException: not null } agg)
            current = agg.InnerException;

        return string.IsNullOrWhiteSpace(current?.Message)
            ? current?.GetType().Name ?? "Ukendt fejl"
            : current.Message;
    }

    private static string FormatExerciseException(Exception ex)
    {
        var advice = ex switch
        {
            DivideByZeroException => "Tjek, at du ikke dividerer med nul.",
            FormatException or InvalidOperationException { Message: "Input string was not in a correct format." }
                => "Tjek, at dit input passer til den type, du vil læse.",
            IndexOutOfRangeException or ArgumentOutOfRangeException
                => "Tjek dit indeks. Det første element har indeks 0.",
            NullReferenceException => "Tjek, om en variabel er null, før du bruger den.",
            KeyNotFoundException => "Tjek, om nøglen findes i din Dictionary.",
            OverflowException => "Tjek, om tallet er for stort eller for lille til typen.",
            _ => "Programmet stoppede under kørslen."
        };
        return $"{advice}\n{ex.GetType().Name} · {FormatExceptionMessage(ex)}";
    }

    private static string NormalizeOutput(string value) =>
        string.Join('\n', value.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd())).Trim();

    public async Task<RunResult> RunInteractiveConsoleAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return new RunResult
            {
                Success = false,
                Error = "Ingen kode at køre."
            };
        }

        var sw = Stopwatch.StartNew();
        using var compileCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        compileCts.CancelAfter(CompileTimeoutMs);

        try
        {
            var coreRefs = await referenceResolver.GetCoreReferencesAsync(compileCts.Token);
            if (coreRefs.IsDefaultOrEmpty)
            {
                return new RunResult
                {
                    Success = false,
                    Error = "Kunne ikke indlæse C#-runtime. Genindlæs siden og prøv igen.",
                    Elapsed = sw.Elapsed
                };
            }

            var prepared = PlaygroundSourceBuilder.Prepare(code, useDefaultStdinWhenEmpty: false);
            PlaygroundStdinBridge.Reset();
            PlaygroundStdoutBridge.Reset();

            var entrySource = PlaygroundSourceBuilder.BuildInteractiveEntryPointSource(prepared);
            var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp12);
            var tree = CSharpSyntaxTree.ParseText(entrySource, parseOptions, path: "Program.cs");

            var compilation = CSharpCompilation.Create(
                $"PlaygroundConsole_{Guid.NewGuid():N}",
                [tree],
                coreRefs,
                new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    concurrentBuild: false,
                    optimizationLevel: OptimizationLevel.Release));

            await using var peStream = new MemoryStream();
            var emitResult = compilation.Emit(peStream, cancellationToken: compileCts.Token);

            if (!emitResult.Success)
            {
                sw.Stop();
                return new RunResult
                {
                    Success = false,
                    Error = FormatDiagnostics(emitResult.Diagnostics),
                    Elapsed = sw.Elapsed
                };
            }

            peStream.Position = 0;
            var assembly = Assembly.Load(peStream.ToArray());
            WireStdinHook(assembly);
            WireStdoutHook(assembly);

            var type = assembly.GetType("__PlaygroundEntry")
                ?? throw new InvalidOperationException("Kunne ikke finde entry point.");

            var method = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)
                ?? throw new InvalidOperationException("Kunne ikke finde Run-metoden.");

            using var runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            runCts.CancelAfter(TimeSpan.FromMinutes(2));
            await Task.Yield();
            runCts.Token.ThrowIfCancellationRequested();
            var output = InvokeRun(method);
            sw.Stop();

            return new RunResult
            {
                Success = true,
                Output = NormalizeOutput(output),
                Elapsed = sw.Elapsed
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            return new RunResult
            {
                Success = false,
                Error = compileCts.IsCancellationRequested
                    ? "Kompilering tog for lang tid."
                    : "Koden kørte for længe.",
                Elapsed = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new RunResult
            {
                Success = false,
                Error = FormatExceptionMessage(ex),
                Elapsed = sw.Elapsed
            };
        }
    }

    public async Task<StepwiseConsoleRunResult> RunStepwiseConsoleAsync(
        string code,
        IReadOnlyList<string> stdinLines,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return new StepwiseConsoleRunResult
            {
                Success = false,
                Error = "Ingen kode at køre."
            };
        }

        var sw = Stopwatch.StartNew();
        using var compileCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        compileCts.CancelAfter(CompileTimeoutMs);

        try
        {
            var host = await GetOrCompileStepwiseHostAsync(code, compileCts.Token);
            WireStepwiseStdin(host, stdinLines);

            using var runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            runCts.CancelAfter(TimeSpan.FromMinutes(2));
            var output = await Task.Run(() => InvokeRun(host.RunMethod), runCts.Token);
            var paused = host.PausedField.GetValue(null) as bool? ?? false;
            sw.Stop();

            return new StepwiseConsoleRunResult
            {
                Success = true,
                Output = NormalizeOutput(output),
                NeedsInput = paused,
                Elapsed = sw.Elapsed
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            return new StepwiseConsoleRunResult
            {
                Success = false,
                Error = compileCts.IsCancellationRequested
                    ? "Kompilering tog for lang tid."
                    : "Koden kørte for længe.",
                Elapsed = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new StepwiseConsoleRunResult
            {
                Success = false,
                Error = FormatExceptionMessage(ex),
                Elapsed = sw.Elapsed
            };
        }
    }

    private async Task<StepwiseConsoleHost> GetOrCompileStepwiseHostAsync(
        string code,
        CancellationToken cancellationToken)
    {
        if (_stepwiseHost is not null && _stepwiseHostCode == code)
            return _stepwiseHost;

        var coreRefs = await referenceResolver.GetCoreReferencesAsync(cancellationToken);
        if (coreRefs.IsDefaultOrEmpty)
            throw new InvalidOperationException("Kunne ikke indlæse C#-runtime. Genindlæs siden og prøv igen.");

        var prepared = PlaygroundSourceBuilder.Prepare(code, useDefaultStdinWhenEmpty: false);
        var entrySource = PlaygroundSourceBuilder.BuildStepwiseConsoleEntryPointSource(prepared);
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp12);
        var tree = CSharpSyntaxTree.ParseText(entrySource, parseOptions, path: "Program.cs");

        var compilation = CSharpCompilation.Create(
            $"PlaygroundStepwise_{Guid.NewGuid():N}",
            [tree],
            coreRefs,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                concurrentBuild: false,
                optimizationLevel: OptimizationLevel.Release));

        await using var peStream = new MemoryStream();
        var emitResult = compilation.Emit(peStream, cancellationToken: cancellationToken);
        if (!emitResult.Success)
            throw new InvalidOperationException(FormatDiagnostics(emitResult.Diagnostics));

        peStream.Position = 0;
        var assembly = Assembly.Load(peStream.ToArray());
        var entryType = assembly.GetType("__PlaygroundEntry")
            ?? throw new InvalidOperationException("Kunne ikke finde entry point.");
        var runMethod = entryType.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("Kunne ikke finde Run-metoden.");
        var pausedField = entryType.GetField("Paused", BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("Kunne ikke finde Paused-felt.");
        var feedType = assembly.GetType("__StdinFeed")
            ?? throw new InvalidOperationException("Kunne ikke finde stdin-feed.");

        _stepwiseHost = new StepwiseConsoleHost(runMethod, pausedField, feedType);
        _stepwiseHostCode = code;
        return _stepwiseHost;
    }

    private static void WireStepwiseStdin(StepwiseConsoleHost host, IReadOnlyList<string> stdinLines)
    {
        host.FeedLinesField.SetValue(null, stdinLines.ToArray());
        host.FeedIndexField.SetValue(null, 0);
        host.PausedField.SetValue(null, false);
    }

    private sealed class StepwiseConsoleHost(
        MethodInfo runMethod,
        FieldInfo pausedField,
        Type feedType)
    {
        public MethodInfo RunMethod { get; } = runMethod;
        public FieldInfo PausedField { get; } = pausedField;
        public FieldInfo FeedLinesField { get; } = feedType.GetField("Lines", BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("Manglende Lines på __StdinFeed.");
        public FieldInfo FeedIndexField { get; } = feedType.GetField("Index", BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("Manglende Index på __StdinFeed.");
    }

    public async Task<RunResult> RunProjectAsync(
        IReadOnlyList<ProjectSourceFile> files,
        CancellationToken cancellationToken = default)
    {
        if (files.Count == 0)
        {
            return new RunResult
            {
                Success = false,
                Error = "Projektet har ingen filer."
            };
        }

        var entry = files.FirstOrDefault(f =>
            f.FileName.Equals("Program.cs", StringComparison.OrdinalIgnoreCase))
            ?? files[0];

        var sw = Stopwatch.StartNew();
        using var compileCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        compileCts.CancelAfter(CompileTimeoutMs);

        try
        {
            var coreRefs = await referenceResolver.GetCoreReferencesAsync(compileCts.Token);
            if (coreRefs.IsDefaultOrEmpty)
            {
                return new RunResult
                {
                    Success = false,
                    Error = "Kunne ikke indlæse C#-runtime. Genindlæs siden og prøv igen.",
                    Elapsed = sw.Elapsed
                };
            }

            var prepared = PlaygroundSourceBuilder.Prepare(entry.Content);
            PlaygroundStdinBridge.Reset();
            foreach (var line in prepared.StdinLines)
                PlaygroundStdinBridge.Enqueue(line);

            var entrySource = PlaygroundSourceBuilder.BuildInteractiveEntryPointSource(prepared);
            var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp12);
            var trees = new List<SyntaxTree>
            {
                CSharpSyntaxTree.ParseText(entrySource, parseOptions, path: entry.FileName)
            };

            foreach (var file in files.Where(f => !ReferenceEquals(f, entry)))
            {
                if (string.IsNullOrWhiteSpace(file.Content))
                    continue;

                trees.Add(CSharpSyntaxTree.ParseText(file.Content, parseOptions, path: file.FileName));
            }

            var compilation = CSharpCompilation.Create(
                $"PlaygroundProject_{Guid.NewGuid():N}",
                trees,
                coreRefs,
                new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    concurrentBuild: false,
                    optimizationLevel: OptimizationLevel.Release));

            await using var peStream = new MemoryStream();
            var emitResult = compilation.Emit(peStream, cancellationToken: compileCts.Token);

            if (!emitResult.Success)
            {
                sw.Stop();
                return new RunResult
                {
                    Success = false,
                    Error = FormatDiagnostics(emitResult.Diagnostics),
                    Elapsed = sw.Elapsed
                };
            }

            peStream.Position = 0;
            var assembly = Assembly.Load(peStream.ToArray());
            WireStdinHook(assembly);

            var type = assembly.GetType("__PlaygroundEntry")
                ?? throw new InvalidOperationException("Kunne ikke finde entry point.");

            var method = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)
                ?? throw new InvalidOperationException("Kunne ikke finde Run-metoden.");

            using var runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            runCts.CancelAfter(TimeSpan.FromMinutes(2));
            var output = await Task.Run(() => InvokeRun(method), runCts.Token);
            sw.Stop();

            return new RunResult
            {
                Success = true,
                Output = NormalizeOutput(output),
                Elapsed = sw.Elapsed
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            return new RunResult
            {
                Success = false,
                Error = compileCts.IsCancellationRequested
                    ? "Kompilering tog for lang tid."
                    : "Koden kørte for længe.",
                Elapsed = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new RunResult
            {
                Success = false,
                Error = FormatExceptionMessage(ex),
                Elapsed = sw.Elapsed
            };
        }
    }

    private static void WireStdinHook(Assembly assembly)
    {
        var hook = assembly.GetType("__StdinHook")
            ?? assembly.GetTypes().FirstOrDefault(t => t.Name == "__StdinHook");
        if (hook is null)
            throw new InvalidOperationException("Kunne ikke koble interaktiv stdin (manglende __StdinHook).");

        var field = hook.GetField("Provider", BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("Kunne ikke koble interaktiv stdin (manglende Provider).");
        field.SetValue(null, (Func<string?>)PlaygroundStdinBridge.ReadLineSync);
    }

    private static void WireStdoutHook(Assembly assembly)
    {
        var hook = assembly.GetType("__StdoutHook")
            ?? assembly.GetTypes().FirstOrDefault(t => t.Name == "__StdoutHook");
        if (hook is null)
            return;

        hook.GetField("OnWrite", BindingFlags.Public | BindingFlags.Static)
            ?.SetValue(null, (Action<string>)PlaygroundStdoutBridge.RaiseWrite);
        hook.GetField("OnWriteLine", BindingFlags.Public | BindingFlags.Static)
            ?.SetValue(null, (Action<string>)PlaygroundStdoutBridge.RaiseWriteLine);
    }

    public Task WarmupAsync(CancellationToken cancellationToken = default) =>
        referenceResolver.GetCoreReferencesAsync(cancellationToken);

    private static string FormatExerciseDiagnostic(IEnumerable<Diagnostic> diagnostics, string code)
    {
        var lineCount = code.Count(c => c == '\n') + 1;
        int? EditorLine(Diagnostic diagnostic)
        {
            var span = diagnostic.Location.GetMappedLineSpan();
            var line = span.StartLinePosition.Line + 1;
            return span.Path == PlaygroundSourceBuilder.EditorPath && line <= lineCount ? line : null;
        }

        // Roslyn sees extracted types before the executable code. Prioritise the
        // first error in the editor, and never present a wrapper line as the pupil's.
        var error = diagnostics
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .OrderBy(d => EditorLine(d) ?? int.MaxValue)
            .FirstOrDefault();
        if (error is null)
            return "Ukendt kompileringsfejl.";

        var advice = error.Id switch
        {
            "CS1002" => "Der mangler et semikolon.",
            "CS0103" => "Tjek stavning, store og små bogstaver, og om navnet er erklæret.",
            "CS0029" or "CS0266" => "Værdien passer ikke til typen. Tjek, om du skal konvertere den.",
            "CS0019" => "Tjek, om operatoren kan bruges med de to værdier.",
            "CS1001" => "Der mangler et navn.",
            "CS1010" or "CS1039" => "Luk teksten med et anførselstegn.",
            "CS1026" => "Der mangler en afsluttende parentes ).",
            "CS1513" => "Tjek, om der mangler en afsluttende krølleparentes }.",
            "CS1525" => "Tjek, om der mangler en værdi eller står et ekstra tegn.",
            "CS0128" or "CS0136" => "Navnet er allerede i brug. Vælg et andet, eller brug den eksisterende variabel.",
            "CS0165" => "Giv variablen en værdi, før du bruger den.",
            "CS0246" => "Tjek typens navn og brugen af store og små bogstaver.",
            "CS0117" or "CS1061" => "Tjek, om metoden eller egenskaben findes på typen.",
            "CS1503" => "Tjek, hvilken type metoden forventer som argument.",
            _ => "Se compilerens besked, og ret den første fejl."
        };
        var prefix = EditorLine(error) is { } line ? $"Linje {line} · " : "";
        return $"{prefix}{advice}\n{error.Id} {error.GetMessage()}";
    }

    private static string FormatDiagnostics(IEnumerable<Diagnostic> diagnostics)
    {
        var sb = new StringBuilder();
        foreach (var diagnostic in diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error))
            sb.AppendLine(diagnostic.ToString());
        return sb.Length > 0 ? sb.ToString().Trim() : "Ukendt kompileringsfejl.";
    }
}
