using System.Text;
using System.Text.RegularExpressions;

namespace GF2Learn.Web.Client.Services;

/// <summary>
/// Wraps user playground snippets in a compilable entry point.
/// Supports <c>// gf2-setup:</c> (prepended declarations) and <c>// gf2-input:</c> (simulated stdin).
/// </summary>
public static class PlaygroundSourceBuilder
{
    internal const string EditorPath = "Opgave.cs";

    public sealed record PreparedCode(
        string ExecutableCode,
        IReadOnlyList<string> StdinLines,
        bool UsesReadLine,
        string TypeDeclarations = "",
        string RunBody = "");

    public sealed record SimulatedStdinField(string Value, string? VariableName, string? Prompt);

    public static PreparedCode Prepare(string userCode, bool useDefaultStdinWhenEmpty = true, bool mapEditorLines = false)
    {
        var (setupLines, body) = ExtractSetup(userCode, preserveLines: mapEditorLines);
        var executable = setupLines.Count == 0
            ? body
            : string.Join("\n", setupLines) + "\n" + body;

        var (types, runBody) = SplitTypeDeclarations(executable, mapEditorLines ? setupLines.Count : null);
        var (transformedTypes, _, _) = string.IsNullOrWhiteSpace(types)
            ? (string.Empty, Array.Empty<string>(), false)
            : TransformUserCode(types, useDefaultStdinWhenEmpty);
        // When types were split out, never fall back to the full snippet as Run() body
        // (that would nest `class` declarations inside the method).
        var runSource = !mapEditorLines && string.IsNullOrWhiteSpace(types)
            ? executable
            : runBody;
        var (transformedRun, stdinLines, usesReadLine) = TransformUserCode(
            runSource,
            useDefaultStdinWhenEmpty);
        var combined = string.IsNullOrWhiteSpace(transformedTypes)
            ? transformedRun
            : transformedTypes + "\n\n" + transformedRun;
        return new PreparedCode(combined, stdinLines, usesReadLine, transformedTypes, transformedRun);
    }

    public static string BuildEntryPointSource(string userCode, bool showStdinTraceInOutput = true) =>
        BuildEntryPointSource(Prepare(userCode), showStdinTraceInOutput);

    public static string BuildEntryPointSource(
        PreparedCode prepared,
        bool showStdinTraceInOutput = true,
        bool propagateRuntimeErrors = false) =>
        string.IsNullOrWhiteSpace(prepared.TypeDeclarations)
            ? BuildEntryPointSource(
                prepared.ExecutableCode,
                prepared.StdinLines,
                prepared.UsesReadLine,
                showStdinTraceInOutput,
                propagateRuntimeErrors: propagateRuntimeErrors)
            : BuildEntryPointSourceWithTypes(
                prepared.TypeDeclarations,
                prepared.RunBody,
                prepared.StdinLines,
                prepared.UsesReadLine,
                showStdinTraceInOutput,
                propagateRuntimeErrors: propagateRuntimeErrors);

    public static string BuildInteractiveEntryPointSource(PreparedCode prepared) =>
        string.IsNullOrWhiteSpace(prepared.TypeDeclarations)
            ? BuildEntryPointSource(
                prepared.ExecutableCode,
                prepared.StdinLines,
                prepared.UsesReadLine,
                showStdinTraceInOutput: false,
                useInteractiveStdin: true)
            : BuildEntryPointSourceWithTypes(
                prepared.TypeDeclarations,
                prepared.RunBody,
                prepared.StdinLines,
                prepared.UsesReadLine,
                showStdinTraceInOutput: false,
                useInteractiveStdin: true);

    public static string BuildStepwiseConsoleEntryPointSource(PreparedCode prepared) =>
        string.IsNullOrWhiteSpace(prepared.TypeDeclarations)
            ? BuildStepwiseEntryPointSource(prepared.ExecutableCode)
            : BuildStepwiseEntryPointSourceWithTypes(prepared.TypeDeclarations, prepared.RunBody);

    public static string BuildExerciseMethodEntryPointSource(string userCode, bool showStdinTraceInOutput = true)
    {
        var prepared = Prepare(userCode);
        var methodCall = ExtractExerciseMethodCall(prepared.ExecutableCode);
        if (methodCall is null)
            return BuildEntryPointSource(prepared, showStdinTraceInOutput);

        return BuildExerciseMethodEntryPointSource(
            prepared.ExecutableCode,
            methodCall,
            prepared.StdinLines,
            prepared.UsesReadLine,
            showStdinTraceInOutput);
    }

    internal static string BuildExerciseMethodEntryPointSource(
        string transformedCode,
        string methodCall,
        IReadOnlyList<string> stdinLines,
        bool usesReadLine,
        bool showStdinTraceInOutput = true)
    {
        var stdinInit = stdinLines.Count == 0
            ? "Array.Empty<string>()"
            : $"new string[] {{ {string.Join(", ", stdinLines.Select(l => $"\"{EscapeCSharpString(l)}\""))} }}";
        var stdinNote = usesReadLine && showStdinTraceInOutput
            ? """
                    if (__stdinIdx > 0)
                        __sb.AppendLine("(Simuleret input: " + string.Join(", ", __stdin.Take(__stdinIdx)) + ")");
"""
            : string.Empty;

        // Exercise methods must live in __PlaygroundEntry so transformed __EmitLine calls resolve.
        var methodBody = string.Join("\n", transformedCode.Split('\n').Select(l => "    " + l));
        return $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Text;

            public static class __PlaygroundEntry
            {
                private static readonly StringBuilder __sb = new StringBuilder();
                private static readonly string[] __stdin = {{stdinInit}};
                private static int __stdinIdx;

                private static void __Emit(object? value) =>
                    __sb.Append(__Str(value));

                private static void __Emit(string format, params object?[] args) =>
                    __sb.Append(args.Length == 0 ? format : __Format(format, args));

                private static void __EmitLine() => __sb.AppendLine();

                private static void __EmitLine(object? value) =>
                    __sb.AppendLine(__Str(value));

                private static void __EmitLine(string format, params object?[] args) =>
                    __sb.AppendLine(args.Length == 0 ? format : __Format(format, args));

            {{PlaygroundRuntimeHelpers.Source}}

            {{methodBody}}

                private static string? __ReadLine()
                {
                    if (__stdinIdx >= __stdin.Length)
                        return string.Empty;
                    return __stdin[__stdinIdx++];
                }

                public static string Run()
                {
                    __sb.Clear();
                    __stdinIdx = 0;
                    try
                    {
                        {{methodCall}}
                    }
                    catch (global::System.Exception __ex)
                    {
                        __sb.AppendLine("Fejl: " + __ex.Message);
                    }
            {{stdinNote}}
                    return __sb.ToString();
                }
            }
            """;
    }

    private static string? ExtractExerciseMethodCall(string code)
    {
        var match = Regex.Match(code, @"public\s+static\s+void\s+(\w+)\s*\(");
        return match.Success ? $"{match.Groups[1].Value}();" : null;
    }

    public static IReadOnlyList<string> GetSimulatedStdinLines(string userCode) =>
        ParseSimulatedInputFields(userCode).Select(f => f.Value).ToList();

    public static IReadOnlyList<SimulatedStdinField> GetSimulatedStdinFields(string userCode)
    {
        var (_, body) = ExtractSetup(userCode);
        var promptsByVar = BuildPromptMap(body);
        return ParseSimulatedInputFields(userCode)
            .Select(f =>
            {
                if (f.VariableName is null || f.Prompt is not null)
                    return f;
                return promptsByVar.TryGetValue(f.VariableName, out var prompt)
                    ? f with { Prompt = prompt }
                    : f;
            })
            .ToList();
    }

    internal static string BuildEntryPointSourceWithTypes(
        string transformedTypes,
        string transformedRunBody,
        IReadOnlyList<string> stdinLines,
        bool usesReadLine,
        bool showStdinTraceInOutput = true,
        bool useInteractiveStdin = false,
        bool propagateRuntimeErrors = false)
    {
        var stdinInit = stdinLines.Count == 0
            ? "Array.Empty<string>()"
            : $"new string[] {{ {string.Join(", ", stdinLines.Select(l => $"\"{EscapeCSharpString(l)}\""))} }}";
        var stdinNote = usesReadLine && showStdinTraceInOutput && !useInteractiveStdin
            ? """
                    if (__stdinIdx > 0)
                        __sb.AppendLine("(Simuleret input: " + string.Join(", ", __stdin.Take(__stdinIdx)) + ")");
"""
            : string.Empty;

        var typesIndented = string.Join("\n", transformedTypes.Split('\n').Select(l => "    " + l));
        var runIndented = string.Join("\n", transformedRunBody.Split('\n').Select(l => "            " + l));
        return $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Text;

            public static class __PlaygroundEntry
            {
                private static readonly StringBuilder __sb = new StringBuilder();
                private static readonly string[] __stdin = {{stdinInit}};
                private static int __stdinIdx;

            {{ConsoleEmitMethods(useInteractiveStdin)}}

            {{PlaygroundRuntimeHelpers.Source}}

            {{typesIndented}}

                private static string? __ReadLine()
                {
            {{ReadLineBody(useInteractiveStdin)}}
                }

                public static string Run()
                {
                    __sb.Clear();
                    __stdinIdx = 0;
                    try
                    {
            {{runIndented}}
                    }
                    {{RuntimeErrorHandler(propagateRuntimeErrors)}}
            {{stdinNote}}
                    return __sb.ToString();
                }
            }
            {{StdinHookSource(useInteractiveStdin)}}
            """;
    }

    internal static string BuildEntryPointSource(
        string transformedCode,
        IReadOnlyList<string> stdinLines,
        bool usesReadLine,
        bool showStdinTraceInOutput = true,
        bool useInteractiveStdin = false,
        bool propagateRuntimeErrors = false)
    {
        var stdinInit = stdinLines.Count == 0
            ? "Array.Empty<string>()"
            : $"new string[] {{ {string.Join(", ", stdinLines.Select(l => $"\"{EscapeCSharpString(l)}\""))} }}";
        var stdinNote = usesReadLine && showStdinTraceInOutput && !useInteractiveStdin
            ? """
                    if (__stdinIdx > 0)
                        __sb.AppendLine("(Simuleret input: " + string.Join(", ", __stdin.Take(__stdinIdx)) + ")");
"""
            : string.Empty;

        var indented = string.Join("\n", transformedCode.Split('\n').Select(l => "            " + l));
        return $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Text;

            public static class __PlaygroundEntry
            {
                private static readonly StringBuilder __sb = new StringBuilder();
                private static readonly string[] __stdin = {{stdinInit}};
                private static int __stdinIdx;

            {{ConsoleEmitMethods(useInteractiveStdin)}}

            {{PlaygroundRuntimeHelpers.Source}}

                private static string? __ReadLine()
                {
            {{ReadLineBody(useInteractiveStdin)}}
                }

                public static string Run()
                {
                    __sb.Clear();
                    __stdinIdx = 0;
                    try
                    {
            {{indented}}
                    }
                    {{RuntimeErrorHandler(propagateRuntimeErrors)}}
            {{stdinNote}}
                    return __sb.ToString();
                }
            }
            {{StdinHookSource(useInteractiveStdin)}}
            """;
    }

    private static string RuntimeErrorHandler(bool propagate) => propagate
        ? "catch { throw; }"
        : """catch (global::System.Exception __ex) { __sb.AppendLine("Fejl: " + __ex.Message); }""";

    private static string BuildStepwiseEntryPointSourceWithTypes(string transformedTypes, string transformedRunBody)
    {
        var typesIndented = string.Join("\n", transformedTypes.Split('\n').Select(l => "    " + l));
        var runIndented = string.Join("\n", transformedRunBody.Split('\n').Select(l => "            " + l));
        return $$"""
            using System;
            using System.Collections.Generic;
            using System.IO;
            using System.Linq;
            using System.Text;

            public static class __PlaygroundEntry
            {
                public static bool Paused;

                private static readonly StringBuilder __sb = new StringBuilder();

            {{ConsoleEmitMethods(useInteractiveStdout: false)}}

            {{PlaygroundRuntimeHelpers.Source}}

            {{typesIndented}}

                private static string? __ReadLine()
                {
                    if (__StdinFeed.Index >= __StdinFeed.Lines.Length)
                        throw new __StdinPauseException();
                    return __StdinFeed.Lines[__StdinFeed.Index++];
                }

                public static string Run()
                {
                    __sb.Clear();
                    Paused = false;
                    __StdinFeed.Index = 0;
                    try
                    {
            {{runIndented}}
                    }
                    catch (__StdinPauseException)
                    {
                        Paused = true;
                    }
                    catch (global::System.Exception __ex)
                    {
                        __sb.AppendLine("Fejl: " + __ex.Message);
                    }
                    return __sb.ToString();
                }
            }
            {{StepwiseStdinSupportSource}}
            """;
    }

    private static string BuildStepwiseEntryPointSource(string transformedCode)
    {
        var indented = string.Join("\n", transformedCode.Split('\n').Select(l => "            " + l));
        return $$"""
            using System;
            using System.Collections.Generic;
            using System.IO;
            using System.Linq;
            using System.Text;

            public static class __PlaygroundEntry
            {
                public static bool Paused;

                private static readonly StringBuilder __sb = new StringBuilder();

            {{ConsoleEmitMethods(useInteractiveStdout: false)}}

            {{PlaygroundRuntimeHelpers.Source}}

                private static string? __ReadLine()
                {
                    if (__StdinFeed.Index >= __StdinFeed.Lines.Length)
                        throw new __StdinPauseException();
                    return __StdinFeed.Lines[__StdinFeed.Index++];
                }

                public static string Run()
                {
                    __sb.Clear();
                    Paused = false;
                    __StdinFeed.Index = 0;
                    try
                    {
            {{indented}}
                    }
                    catch (__StdinPauseException)
                    {
                        Paused = true;
                    }
                    catch (global::System.Exception __ex)
                    {
                        __sb.AppendLine("Fejl: " + __ex.Message);
                    }
                    return __sb.ToString();
                }
            }
            {{StepwiseStdinSupportSource}}
            """;
    }

    private const string StepwiseStdinSupportSource = """

            public static class __StdinFeed
            {
                public static string[] Lines = Array.Empty<string>();
                public static int Index;
            }

            public sealed class __StdinPauseException : Exception { }
            """;

    private static string ReadLineBody(bool useInteractiveStdin) =>
        useInteractiveStdin
            ? "return __StdinHook.ReadLine();"
            : """
                    if (__stdinIdx >= __stdin.Length)
                        return string.Empty;
                    return __stdin[__stdinIdx++];
            """;

    private static string StdinHookSource(bool useInteractiveStdin) =>
        useInteractiveStdin
            ? """

            public static class __StdinHook
            {
                public static Func<string?>? Provider;
                public static string ReadLine() => Provider?.Invoke() ?? string.Empty;
            }

            public static class __StdoutHook
            {
                public static Action<string>? OnWrite;
                public static Action<string>? OnWriteLine;

                public static void Write(string text) => OnWrite?.Invoke(text);

                public static void WriteLine(string text) => OnWriteLine?.Invoke(text);
            }
            """
            : string.Empty;

    private static string ConsoleEmitMethods(bool useInteractiveStdout) =>
        useInteractiveStdout
            ? """
                private static void __Emit(object? value)
                {
                    var text = __Str(value);
                    __sb.Append(text);
                    __StdoutHook.Write(text);
                }

                private static void __Emit(string format, params object?[] args)
                {
                    var text = args.Length == 0 ? format : __Format(format, args);
                    __sb.Append(text);
                    __StdoutHook.Write(text);
                }

                private static void __EmitLine()
                {
                    __sb.AppendLine();
                    __StdoutHook.WriteLine(string.Empty);
                }

                private static void __EmitLine(object? value)
                {
                    var text = __Str(value);
                    __sb.AppendLine(text);
                    __StdoutHook.WriteLine(text);
                }

                private static void __EmitLine(string format, params object?[] args)
                {
                    var text = args.Length == 0 ? format : __Format(format, args);
                    __sb.AppendLine(text);
                    __StdoutHook.WriteLine(text);
                }
            """
            : """
                private static void __Emit(object? value) =>
                    __sb.Append(__Str(value));

                private static void __Emit(string format, params object?[] args) =>
                    __sb.Append(args.Length == 0 ? format : __Format(format, args));

                private static void __EmitLine() => __sb.AppendLine();

                private static void __EmitLine(object? value) =>
                    __sb.AppendLine(__Str(value));

                private static void __EmitLine(string format, params object?[] args) =>
                    __sb.AppendLine(args.Length == 0 ? format : __Format(format, args));
            """;

    /// <summary>
    /// Strips playground directives and returns setup lines plus the visible snippet body.
    /// </summary>
    public static (IReadOnlyList<string> SetupLines, string Body) ExtractSetup(string userCode, bool preserveLines = false)
    {
        var setupLines = new List<string>();
        var bodyLines = new List<string>();

        foreach (var line in userCode.Replace("\r\n", "\n").Split('\n'))
        {
            var setupMatch = Regex.Match(line, @"^\s*//\s*gf2-setup:\s*(.*)$", RegexOptions.IgnoreCase);
            if (setupMatch.Success)
            {
                var setup = setupMatch.Groups[1].Value.Trim();
                if (setup.Length > 0)
                    setupLines.Add(setup);
                if (preserveLines)
                    bodyLines.Add(string.Empty);
                continue;
            }

            bodyLines.Add(line);
        }

        var body = string.Join("\n", bodyLines);
        return (setupLines, preserveLines ? body : body.Trim());
    }

    private static (string Code, IReadOnlyList<string> StdinLines, bool UsesReadLine) TransformUserCode(
        string userCode,
        bool useDefaultStdinWhenEmpty = true)
    {
        var stdinLines = ParseSimulatedInput(userCode);
        var usesReadLine = Regex.IsMatch(userCode, @"Console\.ReadLine\s*\(");

        if (useDefaultStdinWhenEmpty && usesReadLine && stdinLines.Count == 0)
            stdinLines = ["15"];

        // Keep whitespace in multiline calls so diagnostics after the call stay aligned.
        var code = userCode;
        code = Regex.Replace(code, @"Console\.WriteLine", "__EmitLine");
        code = Regex.Replace(code, @"Console\.Write(?=\s*\()", "__Emit");
        code = Regex.Replace(code, @"Console\.ReadLine(?=\s*\(\s*\))", "__ReadLine");

        code = Regex.Replace(code, @"\bDateTime\.TryParse(\s*\([^,]+,\s*out\s+)DateTime(?=\s+\w+\s*\))",
            "__TryParseDate$1__Date");
        code = Regex.Replace(code, @"\bDateTime\.Parse(?=\s*\()", "__ParseDate");
        code = Regex.Replace(code, @"\bint\.TryParse(?=\s*\()", "__TryParseInt");
        code = Regex.Replace(code, @"\bint\.Parse(?=\s*\()", "__ParseInt");
        code = Regex.Replace(code, @"\bdouble\.TryParse(?=\s*\()", "__TryParseDouble");
        code = Regex.Replace(code, @"\bdouble\.Parse(?=\s*\()", "__ParseDouble");
        code = Regex.Replace(code, @"\bbool\.TryParse(?=\s*\()", "__TryParseBool");
        code = Regex.Replace(code, @"\bbool\.Parse(?=\s*\()", "__ParseBool");
        code = Regex.Replace(
            code,
            @"([^()\r\n]+?)\.PadLeft(\s*)\((\s*\d+\s*)\)",
            "__PadLeft($1, $2$3)");

        return (code, stdinLines, usesReadLine);
    }

    private static List<string> ParseSimulatedInput(string userCode) =>
        ParseSimulatedInputFields(userCode).Select(f => f.Value).ToList();

    private static List<SimulatedStdinField> ParseSimulatedInputFields(string userCode)
    {
        var fields = new List<SimulatedStdinField>();
        foreach (Match match in Regex.Matches(
                     userCode,
                     @"(?m)^\s*//\s*gf2-input:\s*(.+)$",
                     RegexOptions.IgnoreCase))
        {
            var raw = match.Groups[1].Value.Trim();
            if (raw.Length == 0)
                continue;

            var named = Regex.Match(raw, @"^(\w+)\s*:\s*(.+)$");
            if (named.Success)
            {
                fields.Add(new SimulatedStdinField(
                    named.Groups[2].Value.Trim().Trim('"', '\''),
                    named.Groups[1].Value.Trim(),
                    null));
                continue;
            }

            if (raw.Contains(','))
            {
                fields.AddRange(raw.Split(',')
                    .Select(s => s.Trim().Trim('"', '\''))
                    .Where(s => s.Length > 0)
                    .Select(v => new SimulatedStdinField(v, null, null)));
            }
            else
            {
                fields.Add(new SimulatedStdinField(raw.Trim('"', '\''), null, null));
            }
        }

        return fields;
    }

    private static Dictionary<string, string> BuildPromptMap(string body)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? pendingPrompt = null;

        foreach (var line in body.Replace("\r\n", "\n").Split('\n'))
        {
            if (Regex.IsMatch(line, @"^\s*//"))
                continue;

            var write = Regex.Match(line, @"Console\.Write\s*\(\s*""([^""]*)""\s*\)");
            if (write.Success)
                pendingPrompt = write.Groups[1].Value.Trim();

            var writeLine = Regex.Match(line, @"Console\.WriteLine\s*\(\s*""([^""]*)""\s*\)\s*;?");
            if (writeLine.Success)
                pendingPrompt = writeLine.Groups[1].Value.Trim();

            if (!Regex.IsMatch(line, @"Console\.ReadLine\s*\("))
                continue;

            var varRead = Regex.Match(line, @"var\s+(\w+)\s*=\s*Console\.ReadLine");
            if (!varRead.Success)
            {
                pendingPrompt = null;
                continue;
            }

            var name = varRead.Groups[1].Value;
            if (pendingPrompt is not null && !map.ContainsKey(name))
                map[name] = pendingPrompt;

            pendingPrompt = null;
        }

        return map;
    }

    private static string EscapeCSharpString(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");

    /// <summary>
    /// Splits top-level type declarations (class, struct, record, …) from executable statements
    /// so types compile inside <see cref="__PlaygroundEntry"/> instead of inside <c>Run()</c>.
    /// </summary>
    internal static (string Types, string Body) SplitTypeDeclarations(string code, int? editorOffset = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            return (string.Empty, string.Empty);

        var lines = code.Replace("\r\n", "\n").Split('\n');
        var typeLines = new List<string>();
        var bodyLines = new List<string>();
        // Setup is generated. Every time a type moves out of Run(), both regions
        // need a new mapping back to their original position in the editor.
        var nextBodyStart = editorOffset;
        string MapLine(int index) => $"#line {index - editorOffset + 1} \"{EditorPath}\"";
        var i = 0;

        while (i < lines.Length)
        {
            var line = lines[i];
            if (IsTypeDeclarationStart(line.TrimStart()))
            {
                if (typeLines.Count > 0)
                    typeLines.Add(string.Empty);
                if (i >= editorOffset)
                    typeLines.Add(MapLine(i));
                typeLines.AddRange(ExtractTypeBlock(lines, ref i));
                if (i > editorOffset)
                    nextBodyStart = i;
                continue;
            }

            if (i == nextBodyStart)
                bodyLines.Add(MapLine(i));
            if (editorOffset is null && typeLines.Count == 0 && string.IsNullOrWhiteSpace(line))
            {
                i++;
                continue;
            }

            bodyLines.Add(line);
            i++;
        }

        if (editorOffset is not null)
        {
            if (typeLines.Count > 0)
                typeLines.Add("#line default");
            if (bodyLines.Count > 0)
                bodyLines.Add("#line default");
        }

        return (string.Join("\n", typeLines).Trim(), string.Join("\n", bodyLines).Trim());
    }

    private static bool IsTypeDeclarationStart(string trimmedLine) =>
        Regex.IsMatch(
            trimmedLine,
            @"^(?:(?:public|private|internal|protected)\s+)*(?:class|record|struct|enum|interface)\s+\w+",
            RegexOptions.CultureInvariant);

    private static List<string> ExtractTypeBlock(string[] lines, ref int index)
    {
        var block = new List<string>();
        var braceDepth = 0;
        var started = false;

        for (; index < lines.Length; index++)
        {
            var line = lines[index];
            block.Add(line);
            UpdateBraceDepth(line, ref braceDepth, ref started);

            if (started && braceDepth <= 0)
            {
                index++;
                break;
            }
        }

        return block;
    }

    /// <summary>
    /// Counts structural <c>{</c>/<c>}</c> while ignoring string/char/comment contents
    /// (including interpolation holes like <c>$"{Navn}"</c>).
    /// </summary>
    private static void UpdateBraceDepth(string line, ref int braceDepth, ref bool started)
    {
        var inString = false;
        var inChar = false;
        var inLineComment = false;
        var inBlockComment = false;
        var verbatim = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            var next = i + 1 < line.Length ? line[i + 1] : '\0';

            if (inLineComment)
                break;

            if (inBlockComment)
            {
                if (ch == '*' && next == '/')
                {
                    inBlockComment = false;
                    i++;
                }
                continue;
            }

            if (inString)
            {
                if (verbatim)
                {
                    if (ch == '"')
                    {
                        if (next == '"')
                        {
                            i++;
                            continue;
                        }
                        inString = false;
                        verbatim = false;
                    }
                }
                else if (ch == '\\')
                {
                    i++;
                }
                else if (ch == '"')
                {
                    inString = false;
                }
                continue;
            }

            if (inChar)
            {
                if (ch == '\\')
                {
                    i++;
                    continue;
                }
                if (ch == '\'')
                    inChar = false;
                continue;
            }

            if (ch == '/' && next == '/')
                break;

            if (ch == '/' && next == '*')
            {
                inBlockComment = true;
                i++;
                continue;
            }

            if (ch == '\'')
            {
                inChar = true;
                continue;
            }

            // @"...", $"...", $@"...", @$"..."
            if (ch == '@' && next == '"')
            {
                inString = true;
                verbatim = true;
                i++;
                continue;
            }

            if (ch == '$' && next == '"')
            {
                inString = true;
                i++;
                continue;
            }

            if (ch == '$' && next == '@' && i + 2 < line.Length && line[i + 2] == '"')
            {
                inString = true;
                verbatim = true;
                i += 2;
                continue;
            }

            if (ch == '@' && next == '$' && i + 2 < line.Length && line[i + 2] == '"')
            {
                inString = true;
                verbatim = true;
                i += 2;
                continue;
            }

            if (ch == '"')
            {
                inString = true;
                continue;
            }

            if (ch == '{')
            {
                braceDepth++;
                started = true;
            }
            else if (ch == '}')
            {
                braceDepth--;
            }
        }
    }
}
