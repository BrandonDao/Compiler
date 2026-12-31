using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using CompilerLib.CodeGen;
using CompilerLib.Lexer;
using CompilerLib.Nodes;
using CompilerLib.Parser;
using CompilerLib.SemanticAnalysis;

namespace CompilerTests;

/// <summary>
/// Compiles source code the same way that the command line program does, and runs the result.
/// </summary>
internal static class TestCompiler
{
    /// <summary>
    /// Puts statements inside of a Main function. They start at line 5, column 9, and the functions start at line 7, column 5.
    /// </summary>
    public static string InMain(string statements, string functions = "")
        => $$"""
        namespace Test
        {
            func Main()
            {
                {{statements}}
            }
            {{functions}}
        }
        """;

    public static string ReadSample(string fileName)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SampleCode", fileName));

    public static ParserEntrypointNode ParseToCST(string source)
        => RecursiveDescentParser.Instance.ParseTokensToCST(new RegexLexer().Tokenize(source));

    public static ParserEntrypointNode ParseToAST(string source)
        => RecursiveDescentParser.Instance.ParseCSTToAST(ParseToCST(source));

    /// <returns>Every message about a specific place in the code, which all start with a [line.column] range</returns>
    public static List<string> Analyze(string source, out bool isValid)
    {
        isValid = new SemanticAnalyzer().Analyze(ParseToAST(source), out string message);
        return [.. message.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith('['))];
    }

    public static string CompileToIL(string source)
    {
        ParserEntrypointNode astRoot = ParseToAST(source);

        SemanticAnalyzer analyzer = new();
        Assert.True(analyzer.Analyze(astRoot, out string message), message);

        StringBuilder codeBuilder = new();
        astRoot.GenerateILCode(new ILGenerator(), analyzer.SymbolTable, codeBuilder, indentLevel: 0);
        return codeBuilder.ToString();
    }

    /// <returns>Every line that the program printed</returns>
    public static string[] CompileAndRun(string source)
    {
        byte[] assemblyBytes = Assemble(CompileToIL(source));

        AssemblyLoadContext loadContext = new(name: null, isCollectible: true);
        TextWriter originalOutput = Console.Out;
        StringWriter output = new();
        try
        {
            Assembly assembly = loadContext.LoadFromStream(new MemoryStream(assemblyBytes));
            Assert.NotNull(assembly.EntryPoint);

            Console.SetOut(output);
            assembly.EntryPoint.Invoke(null, BindingFlags.DoNotWrapExceptions, binder: null, parameters: null, culture: null);
        }
        finally
        {
            Console.SetOut(originalOutput);
            loadContext.Unload();
        }
        return output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    }

    private static byte[] Assemble(string il)
    {
        string assemblerPath = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "runtimes"), "ilasm*", SearchOption.AllDirectories).Single();

        DirectoryInfo directory = Directory.CreateTempSubdirectory("CompilerTests");
        try
        {
            string ilPath = Path.Combine(directory.FullName, "Program.il");
            string assemblyPath = Path.Combine(directory.FullName, "Program.dll");
            File.WriteAllText(ilPath, il);

            ProcessStartInfo startInfo = new(assemblerPath, ["-NOLOGO", "-QUIET", "-EXE", $"-OUTPUT={assemblyPath}", ilPath])
            {
                RedirectStandardOutput = true
            };
            using Process assembler = Process.Start(startInfo)!;
            string messages = assembler.StandardOutput.ReadToEnd();
            assembler.WaitForExit();

            Assert.True(assembler.ExitCode == 0, $"The generated code couldn't be assembled!\n{messages}\n{il}");
            return File.ReadAllBytes(assemblyPath);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
