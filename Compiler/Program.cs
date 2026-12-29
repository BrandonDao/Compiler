using System.Text;
using CompilerLib.CodeGen;
using CompilerLib.Lexer;
using CompilerLib.Nodes;
using CompilerLib.Parser;
using CompilerLib.SemanticAnalysis;

namespace Compiler;

internal class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        bool isLogging = args.Contains("--log");
        string sourcePath = args.FirstOrDefault(arg => !arg.StartsWith("--"))
            ?? Path.Combine(AppContext.BaseDirectory, "SampleCode", "Demo.txt");

        // Always Compiler/GeneratedIL.txt, regardless of where this is run from
        string outputPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "GeneratedIL.txt"));

        if (!File.Exists(sourcePath))
        {
            StageView.WriteError($"Could not find '{sourcePath}'!");
            return 1;
        }

        File.Delete(outputPath); // so that a failed compile can't be mistaken for the last successful one

        try
        {
            string source = File.ReadAllText(sourcePath);
            string? generatedIL = isLogging ? CompileWithLog(source) : CompileWithStageView(source);
            if (generatedIL == null)
            {
                StageView.WriteError("Compilation failed!");
                return 1;
            }

            File.WriteAllText(outputPath, generatedIL);
            Console.WriteLine($"Saved to {Path.GetRelativePath(Environment.CurrentDirectory, outputPath)}");
            return 0;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotImplementedException)
        {
            // The lexer and parser stop at the first error, and code generation stops at the first unsupported feature
            StageView.WriteError($"Compilation failed! {exception.Message}");
            return 1;
        }
    }

    private static string? CompileWithStageView(string source)
    {
        StageView.WriteHeading("1. SOURCE CODE", "what the programmer writes");
        StageView.WriteSource(source);

        List<LeafNode> tokens = new RegexLexer().Tokenize(source);
        StageView.WriteHeading("2. TOKENS", "the text, split into words and symbols");
        StageView.WriteTokens(tokens);

        RecursiveDescentParser parser = RecursiveDescentParser.Instance;
        ParserEntrypointNode astRoot = parser.ParseCSTToAST(parser.ParseTokensToCST(tokens));
        StageView.WriteHeading("3. SYNTAX TREE", "how the words fit together");
        StageView.WriteTree(astRoot.Children[0]);

        SemanticAnalyzer analyzer = new();
        bool isValid = analyzer.Analyze(astRoot, out string analyzerMessage);
        StageView.WriteHeading("4. CHECKS", "do all of the names and types make sense?");
        StageView.WriteAnalyzerMessages(analyzerMessage);
        if (!isValid)
        {
            return null;
        }

        string generatedIL = GenerateIL(astRoot, analyzer);
        StageView.WriteHeading("5. GENERATED CODE", "instructions for the .NET virtual machine");
        StageView.WriteGeneratedMethods(generatedIL);
        return generatedIL;
    }

    private static string? CompileWithLog(string source)
    {
        List<LeafNode> tokens = new RegexLexer().Tokenize(source);

        Console.WriteLine("TOKENIZATION");
        foreach (LeafNode token in tokens)
        {
            Console.Write(token.GetPrintable());
        }

        Console.WriteLine("\nDETOKENIZATION");
        Console.WriteLine(RegexLexer.Detokenize(tokens));

        Console.WriteLine("\nCONCRETE SYNTAX TREE");
        RecursiveDescentParser parser = RecursiveDescentParser.Instance;
        ParserEntrypointNode cstRoot = parser.ParseTokensToCST(tokens);
        Console.WriteLine(cstRoot.GetPrintable());

        Console.WriteLine("CST -> ORIGINAL INPUT");
        StringBuilder builder = new();
        cstRoot.FlattenBackToInput(builder);
        Console.WriteLine(builder.ToString());

        Console.WriteLine("\nCST -> AST");
        ParserEntrypointNode astRoot = parser.ParseCSTToAST(cstRoot);
        Console.WriteLine(astRoot.GetPrintable());

        SemanticAnalyzer analyzer = new();
        bool isValid = analyzer.Analyze(astRoot, out string semanticAnalyzerCompletionMessage);

        Console.WriteLine("\nSYMBOL TABLE");
        Console.WriteLine(semanticAnalyzerCompletionMessage);
        Console.WriteLine();
        Console.WriteLine(analyzer.GetPrintable());
        if (!isValid)
        {
            return null;
        }

        Console.WriteLine("\nCODE GENERATION");
        string generatedIL = GenerateIL(astRoot, analyzer);
        Console.WriteLine(generatedIL);
        return generatedIL;
    }

    private static string GenerateIL(ParserEntrypointNode astRoot, SemanticAnalyzer analyzer)
    {
        StringBuilder codeBuilder = new();
        astRoot.GenerateILCode(new ILGenerator(), analyzer.SymbolTable, codeBuilder, indentLevel: 0);
        return codeBuilder.ToString();
    }
}
