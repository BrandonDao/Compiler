using System.Text;
using CompilerLib.CodeGen;
using CompilerLib.Nodes.Scopes;
using CompilerLib.Nodes.Types;
using CompilerLib.SemanticAnalysis;
using static CompilerLib.SemanticAnalysis.SymbolTable;

namespace CompilerLib.Nodes.Functions;

public class FunctionDefinitionNode :
    SyntaxNode,
    IContainsScopeNode, IGeneratesCode
{
    public FunctionInfo? FunctionInfo { get; set; }
    public string Name { get; }
    public ParameterListNode ParameterListNode { get; }
    public FunctionBlockNode FunctionBlockNode { get; }
    public BlockNode Block => FunctionBlockNode;
    public string ReturnTypeName { get; }


    private FunctionDefinitionNode(FunctionKeywordLeaf func, IdentifierLeaf id, ParameterListNode parameterList, SyntaxNode arrow, LeafNode returnTypeNode, string returnTypeName, FunctionBlockNode body)
        : base([func, id, parameterList, arrow, returnTypeNode, body])
    {
        Name = id.Value;
        ParameterListNode = parameterList;
        FunctionBlockNode = body;
        FunctionBlockNode.IsEntryPoint = Name == "Main";
        ReturnTypeName = returnTypeName;
        UpdateRange();
    }

    public FunctionDefinitionNode(FunctionKeywordLeaf func, IdentifierLeaf id, ParameterListNode parameterList, SyntaxNode arrow, TypeLeafNode returnType, FunctionBlockNode body)
        : this(func, id, parameterList, arrow, returnType, returnType.TypeName, body) { }
    public FunctionDefinitionNode(FunctionKeywordLeaf func, IdentifierLeaf id, ParameterListNode parameterList, SyntaxNode arrow, VoidLeaf voidReturnType, FunctionBlockNode body)
        : this(func, id, parameterList, arrow, voidReturnType, LanguageNames.Keywords.Void, body) { }

    public override SyntaxNode ToAST()
    {
        Children.RemoveAt(3); // Remove the arrow
        Children.RemoveAt(0); // Remove the function keyword
        for (int i = 0; i < Children.Count; i++)
        {
            Children[i] = Children[i].ToAST();
        }
        return this;
    }

    public void GenerateILCode(ILGenerator ilGen, SymbolTable symbolTable, StringBuilder codeBuilder, int indentLevel)
    {
        if (FunctionBlockNode.IsEntryPoint)
        {
            if (ParameterListNode.Parameters.Count > 0 || ReturnTypeName != LanguageNames.Keywords.Void)
            {
                throw new NotImplementedException("Code generation for a 'Main' function with parameters or a return value isn't supported yet!");
            }

            codeBuilder.AppendIndentedLine(".method public hidebysig static", indentLevel);
            codeBuilder.AppendIndentedLine($"void 'Main' (/*PARAMETERS ARE UNSUPPORTED*/) cil managed", indentLevel + 1);
        }
        else
        {
            if (FunctionInfo == null)
            {
                throw new InvalidOperationException("FunctionInfo is not set for IL code generation! SymbolTable may not have been built correctly.");
            }

            codeBuilder.AppendIndentedLine($".method public hidebysig static", indentLevel);
            indentLevel++;
            if (ILGenerator.PrimitiveNameMap.TryGetValue(ReturnTypeName, out string? retPrimitiveTypeName))
            {
                codeBuilder.AppendIndented(retPrimitiveTypeName, indentLevel);
            }
            else
            {
                codeBuilder.AppendIndented(ReturnTypeName, indentLevel);
            }
            codeBuilder.AppendLine($" '{Name}' (");

            indentLevel++;
            if (FunctionInfo.ParameterInfos.Count > 0)
            {
                for (int i = 0; true; i++)
                {
                    SymbolInfo param = FunctionInfo.ParameterInfos[i];
                    if (ILGenerator.PrimitiveNameMap.TryGetValue(param.Type, out string? paramPrimitiveTypeName))
                    {
                        codeBuilder.AppendIndented($"{paramPrimitiveTypeName} {param.Name}", indentLevel);
                    }
                    else
                    {
                        codeBuilder.AppendIndented($"{param.Type} {param.Name}", indentLevel);
                    }
                    if (i + 1 < FunctionInfo.ParameterInfos.Count)
                    {
                        codeBuilder.AppendLine(", ");
                    }
                    else
                    {
                        break;
                    }
                }
            }
            codeBuilder.AppendLine();
            indentLevel--;
            codeBuilder.AppendIndentedLine(") cil managed", indentLevel);
            indentLevel--;

        }

        codeBuilder.AppendIndentedLine("{", indentLevel);
        FunctionBlockNode.GenerateILCode(ilGen, symbolTable, codeBuilder, indentLevel + 1);
        codeBuilder.AppendIndentedLine($"}} // End of method '{Name}'\n", indentLevel);
    }
}