using CompilerLib.Nodes;
using CompilerLib.Nodes.Functions;
using CompilerLib.Nodes.Operators;
using CompilerLib.Nodes.Punctuation;
using CompilerLib.Nodes.Scopes;
using CompilerLib.Nodes.Statements;
using CompilerLib.Nodes.Statements.Controls;
using CompilerLib.Nodes.Types;

namespace Compiler;

/// <summary>
/// Prints a short, colored summary of each stage of the compiler. The full output is available with --log.
/// </summary>
internal static class StageView
{
    private const int Width = 80;
    private const string Indent = "  ";

    public static void WriteHeading(string title, string description)
    {
        Write($"\n{title}", ConsoleColor.White);
        Write($"  {description}\n", ConsoleColor.DarkGray);
    }

    public static void WriteError(string message) => Write($"\n{message}\n", ConsoleColor.Red);

    public static void WriteSource(string source)
    {
        foreach (string line in source.TrimEnd().Split('\n'))
        {
            Console.WriteLine($"{Indent}{line.TrimEnd()}");
        }
    }

    public static void WriteTokens(List<LeafNode> tokens)
    {
        Console.Write(Indent);
        int column = Indent.Length;

        foreach (LeafNode token in tokens.Where(token => token is not WhitespaceLeaf))
        {
            int blockWidth = token.Value.Length + 3; // the space on either side, and the gap after it
            if (column + blockWidth > Width)
            {
                Console.Write($"\n{Indent}");
                column = Indent.Length;
            }

            Console.BackgroundColor = GetColor(token);
            Write($" {token.Value} ", ConsoleColor.Black);
            Console.Write(' ');
            column += blockWidth;
        }
        Console.WriteLine();
    }

    public static void WriteTree(SyntaxNode node, string prefix = Indent, string childPrefix = Indent)
    {
        (string label, List<SyntaxNode> children) = Describe(node);

        Write(prefix, ConsoleColor.DarkGray);
        Write($"{label}\n", GetColor(node));

        for (int i = 0; i < children.Count; i++)
        {
            bool isLast = i == children.Count - 1;
            WriteTree(
                children[i],
                prefix: childPrefix + (isLast ? "└── " : "├── "),
                childPrefix: childPrefix + (isLast ? "    " : "│   "));
        }
    }

    public static void WriteAnalyzerMessages(string analyzerMessage)
    {
        // Only messages about a specific place in the code start with a [line.column] range
        List<string> messages = [.. analyzerMessage.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith('['))];
        foreach (string message in messages)
        {
            Write($"{Indent}{message}\n", ConsoleColor.Yellow);
        }
        if (messages.Count == 0)
        {
            Write($"{Indent}No problems found\n", ConsoleColor.Green);
        }
    }

    public static void WriteGeneratedMethods(string generatedIL)
    {
        // Skip everything that's the same for every program
        IEnumerable<string> lines = generatedIL.TrimEnd().Split('\n')
            .Select(line => line.TrimEnd())
            .SkipWhile(line => !line.StartsWith("////"))
            .Skip(2)
            .SkipLast(1);

        foreach (string line in lines)
        {
            // Methods are indented by 4 spaces since they're inside of a class
            Console.WriteLine(line.Length > 4 ? $"{Indent}{line[4..]}" : line);
        }
    }

    private static (string label, List<SyntaxNode> children) Describe(SyntaxNode node)
        => node switch
        {
            NamespaceDefinitionNode definition => ($"namespace {definition.Name}", definition.Block.Children),
            FunctionDefinitionNode definition => ($"function {definition.Name}({string.Join(", ", definition.ParameterListNode.Parameters.Select(p => $"{p.Name}: {p.Type}"))}) -> {definition.ReturnTypeName}", definition.Block.Children),
            VariableDefinitionNode definition => ($"let {definition.NameTypeNode.Name}: {definition.NameTypeNode.Type}", [definition.AssignedValue]),
            AssignmentStatementNode assignment => ($"set {assignment.Identifier.Value}", [assignment.AssignedValue]),
            FunctionCallStatementNode call => Describe(call.FunctionCallExpression),
            FunctionCallExpressionNode call => ($"call {call.Identifier.Value}", call.ArgumentList.Children),
            ReturnStatementNode statement => ("return", statement.Children),
            WhileStatementNode loop => ("while", loop.Children),
            BlockNode block => ("block", block.Children),
            EmptyStatementNode => ("(empty statement)", []),
            NotOperationNode operation => ("!", operation.Children),
            BinaryOperationNode operation => (operation.Operator, operation.Children),
            LeafNode leaf => (leaf.Value, leaf.Children),
            _ => (node.GetType().Name, node.Children)
        };

    private static ConsoleColor GetColor(SyntaxNode node)
        => node switch
        {
            KeywordLeaf => ConsoleColor.Magenta,
            PrimitiveLeaf => ConsoleColor.Cyan,
            LiteralLeaf => ConsoleColor.Yellow,
            OperatorLeaf or ValueOperationNode => ConsoleColor.Green,
            PunctuationLeaf => ConsoleColor.DarkGray,
            _ => ConsoleColor.Gray
        };

    private static void Write(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ResetColor();
    }
}
