using CompilerLib.Lexer;
using CompilerLib.Nodes;
using CompilerLib.Nodes.Operators;
using CompilerLib.Nodes.Punctuation;
using CompilerLib.Nodes.Types;

namespace CompilerTests;

public class LexerTests
{
    private static List<LeafNode> TokenizeWithoutWhitespace(string source)
        => [.. new RegexLexer().Tokenize(source).Where(token => token is not WhitespaceLeaf)];

    [Theory]
    [InlineData("let", typeof(LetKeywordLeaf))]
    [InlineData("letter", typeof(IdentifierLeaf))]
    [InlineData("i32", typeof(Int32Leaf))]
    [InlineData("int32", typeof(Int32Leaf))]
    [InlineData("true", typeof(BoolLiteralLeaf))]
    [InlineData("123", typeof(IntLiteralLeaf))]
    [InlineData("=", typeof(AssignmentOperatorLeaf))]
    [InlineData("==", typeof(EqualityOperatorLeaf))]
    [InlineData("-", typeof(MinusOperatorLeaf))]
    [InlineData("->", typeof(SmallArrowLeaf))]
    public void Tokenize_SimilarTokens_PicksTheRightOne(string source, Type expectedType)
    {
        LeafNode token = Assert.Single(TokenizeWithoutWhitespace(source));

        Assert.IsType(expectedType, token);
        Assert.Equal(source, token.Value);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Tokenize_MultipleLines_TracksLinesAndColumns(string newline)
    {
        List<LeafNode> tokens = TokenizeWithoutWhitespace($"let a{newline}{newline}    b c");

        Assert.Equal(
            [(1, 1, 4), (1, 5, 6), (3, 5, 6), (3, 7, 8)],
            tokens.Select(token => (token.StartLine, token.StartChar, token.EndChar)));
    }

    [Fact]
    public void Tokenize_UnexpectedCharacters_ReportsAllOfThem()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => new RegexLexer().Tokenize("a @\n  $"));

        Assert.Contains("Line 1, Char 3\t'@'", exception.Message);
        Assert.Contains("Line 2, Char 3\t'$'", exception.Message);
    }
}
