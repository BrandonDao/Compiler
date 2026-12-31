using System.Text;
using CompilerLib.Nodes;
using CompilerLib.Nodes.Functions;
using CompilerLib.Nodes.Operators;
using CompilerLib.Nodes.Scopes;
using CompilerLib.Nodes.Statements;
using CompilerLib.Nodes.Types;

namespace CompilerTests;

public class ParserTests
{
    [Fact]
    public void ParseToAST_MultiplicationAfterAddition_IsGroupedFirst()
    {
        ParserEntrypointNode root = TestCompiler.ParseToAST(TestCompiler.InMain("let a: i32 = 2 + 3 * 4;"));

        NamespaceDefinitionNode namespaceNode = Assert.IsType<NamespaceDefinitionNode>(Assert.Single(root.Children));
        FunctionDefinitionNode main = Assert.IsType<FunctionDefinitionNode>(Assert.Single(namespaceNode.Block.Children));
        VariableDefinitionNode definition = Assert.IsType<VariableDefinitionNode>(Assert.Single(main.Block.Children));

        AddOperationNode addition = Assert.IsType<AddOperationNode>(definition.AssignedValue);
        Assert.Equal("2", Assert.IsType<IntLiteralLeaf>(addition.LeftOperand).Value);

        MultiplyOperationNode multiplication = Assert.IsType<MultiplyOperationNode>(addition.RightOperand);
        Assert.Equal("3", Assert.IsType<IntLiteralLeaf>(multiplication.LeftOperand).Value);
        Assert.Equal("4", Assert.IsType<IntLiteralLeaf>(multiplication.RightOperand).Value);
    }

    [Theory]
    [InlineData("Demo.txt")]
    [InlineData("PassTest.txt")]
    [InlineData("SampleCode.txt")]
    public void ParseToCST_Samples_KeepsTheOriginalText(string fileName)
    {
        string source = TestCompiler.ReadSample(fileName);

        StringBuilder builder = new();
        TestCompiler.ParseToCST(source).FlattenBackToInput(builder);

        Assert.Equal(source, builder.ToString());
    }

    [Theory]
    [InlineData("let a: i32 = 1", "not [6.5 - 6.6] CloseBraceLeaf")] // no semicolon
    [InlineData("let a: i32 = -5;", "found [5.22 - 5.23] MinusOperatorLeaf")] // negative literals aren't supported
    [InlineData("// comment", "[5.9 - 5.10] DivideOperatorLeaf")] // comments aren't supported
    public void ParseToCST_InvalidStatement_Throws(string statement, string expectedMessage)
        => AssertThrows(TestCompiler.InMain(statement), expectedMessage);

    [Theory]
    [InlineData("", "Cannot parse an empty stream of tokens!")]
    [InlineData("namespace A { func Main() {", "Unexpected end of input!")]
    [InlineData("namespace A { } namespace B { }", "Expected the end of the file after the outermost namespace, not [1.17 - 1.26]")]
    public void ParseToCST_InvalidFile_Throws(string source, string expectedMessage)
        => AssertThrows(source, expectedMessage);

    private static void AssertThrows(string source, string expectedMessage)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => TestCompiler.ParseToCST(source));
        Assert.Contains(expectedMessage, exception.Message);
    }
}
