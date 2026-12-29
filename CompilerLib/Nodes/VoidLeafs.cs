using System.Text;

namespace CompilerLib.Nodes;

public class VoidLeaf(string value, int startLine, int startChar, int endLine, int endChar)
    : KeywordLeaf(value, startLine, startChar, endLine, endChar);
public class ImplicitVoidLeaf(int startLine, int startChar)
    : VoidLeaf(LanguageNames.Keywords.Void, startLine, startChar, startLine, startChar)
{
    // Not in the original input
    public override void FlattenBackToInput(StringBuilder builder) { }

    public override string GetPrintable(int indent)
    {
        string indentString = new(' ', indent);
        return $"[{StartLine}.{StartChar}]\t\t{indentString}{GetType().Name}\n";
    }
}