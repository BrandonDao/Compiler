namespace CompilerTests;

public class SemanticAnalysisTests
{
    private const string AddFunction = "fn add(a: i32, b: i32) -> i32 { return a + b; }";

    [Theory]
    // Names
    [InlineData("let a: i32 = b;", "[5.22-5.23] The identifier 'b' does not exist in the current context!")]
    [InlineData("debugPrint(b);", "[5.20-5.21] The identifier 'b' does not exist in the current context!")]
    [InlineData("nope(1);", "[5.9-5.13] The function 'nope' does not exist in the current context!")]
    [InlineData("let a: i32 = nope(1);", "[5.22-5.26] No function overload matching signature 'nope(int32)' is defined in the current context!")]
    [InlineData("let a: i32 = b; let b: i32 = 1;", "[5.22-5.23] Cannot use identifier 'b' before it is declared!")]
    [InlineData("let a: i32 = 1; let a: i32 = 2;", "[5.25-5.40] Variable with name 'a' already exists in scope!")]
    // Types
    [InlineData("let a: i32 = true;", "[5.9-5.27] Cannot assign type of 'bool' to variable a of type 'int32'")]
    [InlineData("let a: i64 = 1;", "[5.9-5.24] Cannot assign type of 'int32' to variable a of type 'int64'")]
    [InlineData("let a: i32 = debugPrint(1);", "[5.9-5.36] Cannot assign type of 'void' to variable a of type 'int32'")]
    [InlineData("debugPrint(1 == true);", "[5.20-5.29] Operator '==' cannot be applied to operands of type int32 and bool")]
    [InlineData("debugPrint(1 & 2 == 2);", "[5.20-5.30] Operator '&' cannot be applied to operands of type int32 and bool")]
    [InlineData("let a: i32 = 99999999999;", "[5.22-5.33] The number '99999999999' is too large for type 'int32'!")]
    // Arguments
    [InlineData("debugPrint();", "[5.9-5.21] No function overload matching signature 'debugPrint()' is defined in the current context!")]
    [InlineData("debugPrint(1, 2);", "[5.9-5.25] No function overload matching signature 'debugPrint(int32, int32)' is defined in the current context!")]
    [InlineData("add(1, true);", "[5.9-5.21] No function overload matching signature 'add(int32, bool)' is defined in the current context!")]
    [InlineData("let a: i32 = add(b, 1);", "[5.26-5.27] The identifier 'b' does not exist in the current context!")]
    // One mistake can cause more than one error
    [InlineData("let a: Foo = 1;",
        "[5.13-5.19] The type 'Foo' is not defined in the current context!",
        "[5.9-5.24] Cannot assign type of 'int32' to variable a of type 'Foo'")]
    [InlineData("let a: i32 = true + 1;",
        "[5.22-5.30] Operator '+' cannot be applied to operands of type bool and int32",
        "[5.9-5.31] Cannot assign type of 'bool' to variable a of type 'int32'")]
    [InlineData("add(nope(1), 1);",
        "[5.13-5.20] No function overload matching signature 'nope(int32)' is defined in the current context!",
        "[5.9-5.24] No function overload matching signature 'add(unknown, int32)' is defined in the current context!")]
    public void Analyze_InvalidStatement_ReportsErrors(string statements, params string[] expectedErrors)
        => AssertErrors(TestCompiler.InMain(statements, AddFunction), expectedErrors);

    [Theory]
    [InlineData("fn f() -> i32 { ; }", "[7.5-7.24] The function 'f' must end by returning a value of type 'int32'!")]
    [InlineData("fn f() -> i32 { return; }", "[7.21-7.28] Expected a return value of type 'int32'!")]
    [InlineData("fn f() -> i32 { return true; }", "[7.21-7.33] Return type 'bool' does not match function return type 'int32'!")]
    [InlineData("fn f() -> i32 { return b; }", "[7.28-7.29] The identifier 'b' does not exist in the current context!")]
    public void Analyze_InvalidFunction_ReportsErrors(string function, string expectedError)
        => AssertErrors(TestCompiler.InMain(";", function), expectedError);

    [Fact]
    public void Analyze_DuplicateFunction_Throws()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => TestCompiler.Analyze(TestCompiler.InMain(";", AddFunction + AddFunction), out _));

        Assert.Contains("The function 'add(int32, int32)' is already defined!", exception.Message);
    }

    [Theory]
    [InlineData("Demo.txt")]
    [InlineData("PassTest.txt")]
    [InlineData("SampleCode.txt")]
    public void Analyze_Samples_ReportsNothing(string fileName)
    {
        List<string> errors = TestCompiler.Analyze(TestCompiler.ReadSample(fileName), out bool isValid);

        Assert.True(isValid);
        Assert.Empty(errors);
    }

    private static void AssertErrors(string source, params string[] expectedErrors)
    {
        List<string> errors = TestCompiler.Analyze(source, out bool isValid);

        Assert.False(isValid);
        Assert.Equal(expectedErrors.Length, errors.Count);
        Assert.All(expectedErrors.Zip(errors), pair => Assert.StartsWith(pair.First, pair.Second));
    }
}
