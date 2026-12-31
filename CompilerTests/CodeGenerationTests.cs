namespace CompilerTests;

/// <summary>
/// These compile a program, run it, and check what it prints.
/// All of the tests that run programs are in this class because they can't run at the same time (they share the console).
/// </summary>
public partial class CodeGenerationTests
{
    [Theory]
    [InlineData(";")] // empty
    [InlineData("debugPrint(1);", "1")] // no variables
    [InlineData("let a: i32 = 1; debugPrint(a);", "1")]
    [InlineData("debugPrint(2147483647);", "2147483647")] // largest int32
    [InlineData("debugPrint(0 - 5);", "-5")]
    [InlineData("debugPrint(1); return; debugPrint(2);", "1")] // unreachable code
    // Parentheses
    [InlineData("let a: i32 = (1 + 2); debugPrint(a);", "3")]
    [InlineData("let a: bool = !(true & false); debugPrint(a);", "True")]
    [InlineData("let a: bool = !!true; debugPrint(a);", "True")]
    // Order of operations
    [InlineData("debugPrint(2 + 3 * 4);", "14")]
    [InlineData("debugPrint(10 - 3 - 2); debugPrint(100 / 10 / 5);", "5", "2")]
    [InlineData("debugPrint(2 + 3 * 4 == 14 & true | false);", "True")]
    // Needs a stack that's deeper than two values
    [InlineData("debugPrint(1 + (2 + (3 + (4 + 5))));", "15")]
    public void CompileAndRun_Statements_PrintsResult(string statements, params string[] expectedOutput)
        => Assert.Equal(expectedOutput, TestCompiler.CompileAndRun(TestCompiler.InMain(statements)));

    [Theory]
    [InlineData("debugPrint(f());", "fn f() -> i32 { return (1 + 2); }", "3")]
    [InlineData("debugPrint(f(2, f(3, 4)) * 2);", "fn f(a: i32, b: i32) -> i32 { return a + b; }", "18")]
    [InlineData("f(); debugPrint(1);", "fn f() -> i32 { return 5; }", "1")] // unused return value
    [InlineData("debugPrint(f(1, 2, 3, 4, 5));", "fn f(a: i32, b: i32, c: i32, d: i32, e: i32) -> i32 { return a + b * c - d / e % 7; }", "7")]
    [InlineData("f(1); f(true);", "fn f(a: i32) { debugPrint(a + 10); } fn f(a: bool) { debugPrint(a); }", "11", "True")] // overloads
    public void CompileAndRun_Functions_PrintsResult(string statements, string functions, params string[] expectedOutput)
        => Assert.Equal(expectedOutput, TestCompiler.CompileAndRun(TestCompiler.InMain(statements, functions)));

    [Theory]
    [InlineData("Demo.txt", "14")]
    [InlineData("PassTest.txt", "2", "1", "True", "3", "False")]
    [InlineData("SampleCode.txt", "3", "100")]
    public void CompileAndRun_Samples_PrintsResult(string fileName, params string[] expectedOutput)
        => Assert.Equal(expectedOutput, TestCompiler.CompileAndRun(TestCompiler.ReadSample(fileName)));

    // These can be parsed, but there's no code generation for them yet
    [Theory]
    [InlineData("namespace A { func Main() { let a: i32 = 1; a = 2; } }")]
    [InlineData("namespace A { func Main() { while true { debugPrint(1); } } }")]
    [InlineData("namespace A { func Main() { ; { debugPrint(1); } } }")]
    [InlineData("namespace A { let a: i32 = 1; func Main() { ; } }")]
    [InlineData("namespace A { namespace B { func Main() { ; } } }")]
    [InlineData("namespace A { func Main(a: i32) { ; } }")]
    [InlineData("namespace A { func Main() { ; } fn f(a: i64) { ; } }")]
    public void CompileToIL_UnsupportedFeature_Throws(string source)
    {
        NotImplementedException exception = Assert.Throws<NotImplementedException>(() => TestCompiler.CompileToIL(source));
        Assert.Contains("isn't supported yet!", exception.Message);
    }
}
