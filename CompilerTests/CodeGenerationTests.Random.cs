namespace CompilerTests;

/// <summary>
/// Compiles random expressions and compares the results to C#'s.
/// </summary>
public partial class CodeGenerationTests
{
    private const int ExpressionCount = 300;

    private record struct Expression(string Text, object Value, int Precedence);

    // Higher goes first in the order of operations. Literals and ! never need parentheses around them
    private const int HighestPrecedence = 6;
    private static readonly Dictionary<string, int> precedences = new()
    {
        ["|"] = 1,
        ["&"] = 2,
        ["=="] = 3,
        ["+"] = 4,
        ["-"] = 4,
        ["*"] = 5,
        ["/"] = 5,
        ["%"] = 5
    };

    [Fact]
    public void CompileAndRun_RandomExpressions_MatchesCSharp()
        => AssertMatchesCSharp((expression, _) => $"debugPrint({expression.Text});");

    [Fact]
    public void CompileAndRun_RandomExpressionsInVariables_MatchesCSharp()
        => AssertMatchesCSharp((expression, i) => $"let v{i}: {(expression.Value is bool ? "bool" : "i32")} = {expression.Text}; debugPrint(v{i});");

    private static void AssertMatchesCSharp(Func<Expression, int, string> toStatement)
    {
        Random random = new(Seed: 7); // the same expressions every time
        List<Expression> expressions = [.. Enumerable.Range(0, ExpressionCount)
            .Select(_ => CreateExpression(random, isBool: random.Next(2) == 0, depth: random.Next(1, 6)))];

        string[] output = TestCompiler.CompileAndRun(TestCompiler.InMain(string.Join("\n", expressions.Select(toStatement))));

        Assert.Equal(
            expressions.Select(expression => $"{expression.Text} = {expression.Value}"),
            expressions.Zip(output, (expression, value) => $"{expression.Text} = {value}"));
    }

    private static Expression CreateExpression(Random random, bool isBool, int depth)
    {
        if (depth == 0 || random.Next(7) == 0)
        {
            object literal = isBool ? random.Next(2) == 0 : random.Next(31);
            return new Expression(literal.ToString()!.ToLowerInvariant(), literal, HighestPrecedence);
        }

        if (isBool && random.Next(5) == 0)
        {
            Expression operand = CreateExpression(random, isBool: true, depth - 1);
            return new Expression($"!{Parenthesize(operand, HighestPrecedence)}", !(bool)operand.Value, HighestPrecedence);
        }

        string[] operators = isBool ? ["|", "&", "=="] : ["+", "-", "*", "/", "%"];
        string op = operators[random.Next(operators.Length)];
        bool areOperandsBool = isBool && (op != "==" || random.Next(2) == 0);

        Expression left = CreateExpression(random, areOperandsBool, depth - 1);
        Expression right = CreateExpression(random, areOperandsBool, depth - 1);
        while (op is "/" or "%" && right.Value is 0 or -1) // dividing by these can crash
        {
            right = CreateExpression(random, areOperandsBool, depth - 1);
        }

        // Only add the parentheses that are necessary, so that the order of operations gets tested.
        // Operators with the same precedence go from left to right, so only the right side needs them
        int precedence = precedences[op];
        string text = $"{Parenthesize(left, precedence)} {op} {Parenthesize(right, precedence + 1)}";
        return new Expression(text, Calculate(left.Value, op, right.Value), precedence);
    }

    private static string Parenthesize(Expression expression, int minPrecedence)
        => expression.Precedence < minPrecedence ? $"({expression.Text})" : expression.Text;

    private static object Calculate(object left, string op, object right)
        => (left, op, right) switch
        {
            (int a, "+", int b) => unchecked(a + b),
            (int a, "-", int b) => unchecked(a - b),
            (int a, "*", int b) => unchecked(a * b),
            (int a, "/", int b) => a / b,
            (int a, "%", int b) => a % b,
            (bool a, "|", bool b) => a | b,
            (bool a, "&", bool b) => a & b,
            (_, "==", _) => left.Equals(right),
            _ => throw new ArgumentException($"Unknown operation: {left} {op} {right}")
        };
}
