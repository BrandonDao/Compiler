using CompilerLib.Nodes;
using CompilerLib.Nodes.Functions;
using CompilerLib.Nodes.Operators;
using CompilerLib.Nodes.Types;
using CompilerLib.SemanticAnalysis;

namespace CompilerLib.CodeGen;

public class ILGenerator
{
    public enum OpCode
    {
        nop = 0x00,
        pop = 0x26,
        #region Load Constants
        ldc_i4 = 0x20,
        // ldc_i4_0 = 0x16,
        // ldc_i4_1 = 0x17,
        // ldc_i4_2 = 0x18,
        // ldc_i4_3 = 0x19,
        // ldc_i4_4 = 0x1A,
        // ldc_i4_5 = 0x1B,
        // ldc_i4_6 = 0x1C,
        // ldc_i4_7 = 0x1D,
        // ldc_i4_8 = 0x1E,
        #endregion Load Constants

        call = 0x28,
        ret = 0x2A,

        #region MathAndLogic
        add = 0x58,
        sub = 0x59,
        mul = 0x5A,
        div = 0x5B,
        rem = 0x5C,
        and = 0x5F,
        or = 0x60,
        not = 0x66,
        ceq = 0xFE01,
        #endregion MathAndLogic

        ldarg = 0xFE09,
        // ldarg_0 = 0x02,
        // ldarg_1 = 0x03,
        // ldarg_2 = 0x04,
        // ldarg_3 = 0x05,

        #region Locals
        ldloc = 0xFE0C,
        // ldloc_0 = 0x06,
        // ldloc_1 = 0x07,
        // ldloc_2 = 0x08,
        // ldloc_3 = 0x09,
        stloc = 0xFE0E,
        // stloc_0 = 0x0A,
        // stloc_1 = 0x0B,
        // stloc_2 = 0x0C,
        // stloc_3 = 0x0D,
        #endregion Locals
    }

    public static Dictionary<string, string> PrimitiveNameMap { get; } = new()
    {
        [LanguageNames.Primitives.Int32] = "int32",
        [LanguageNames.Primitives.Bool] = "bool"
    };


    public static string GetILTypeName(string typeName)
        => PrimitiveNameMap.TryGetValue(typeName, out string? ilTypeName)
            ? ilTypeName
            : throw new NotImplementedException($"Code generation for the type '{typeName}' isn't supported yet!");

    public int MaxStack { get; private set; } = 0;
    private int currentStack = 0;

    public void ResetStackTracking(int maxStack = 0, int currentStack = 0)
    {
        MaxStack = maxStack;
        this.currentStack = currentStack;
    }
    private void PushStack()
    {
        currentStack++;
        MaxStack = Math.Max(MaxStack, currentStack);
    }
    private void PopStack(int count = 1) => currentStack -= count;

    public string Emit(OpCode opCode)
    {
        switch (opCode)
        {
            case OpCode.nop: return "nop";
            case OpCode.pop: PopStack(); return "pop";
            case OpCode.ret: currentStack = 0; return "ret";
            // Binary operators pop two values and push one
            case OpCode.add: PopStack(); return "add";
            case OpCode.sub: PopStack(); return "sub";
            case OpCode.mul: PopStack(); return "mul";
            case OpCode.div: PopStack(); return "div";
            case OpCode.rem: PopStack(); return "rem";
            case OpCode.and: PopStack(); return "and";
            case OpCode.or: PopStack(); return "or";
            case OpCode.not: return "not";
            case OpCode.ceq: PopStack(); return "ceq";
            default: throw new NotImplementedException();
        }
    }
    public string Emit(OpCode opCode, string value)
    {
        if (opCode == OpCode.ldc_i4)
        {
            PushStack();
            return value switch
            {
                "0" => "ldc.i4.0",
                "1" => "ldc.i4.1",
                "2" => "ldc.i4.2",
                "3" => "ldc.i4.3",
                "4" => "ldc.i4.4",
                "5" => "ldc.i4.5",
                "6" => "ldc.i4.6",
                "7" => "ldc.i4.7",
                "8" => "ldc.i4.8",
                _ => $"ldc.i4 {value}"
            };
        }
        throw new NotImplementedException();
    }
    public string Emit(OpCode opCode, int value)
    {
        switch (opCode)
        {
            case OpCode.stloc:
                PopStack();
                return value switch
                {
                    0 => "stloc.0",
                    1 => "stloc.1",
                    2 => "stloc.2",
                    3 => "stloc.3",
                    _ => $"stloc {value}",
                };
            case OpCode.ldloc:
                PushStack();
                return value switch
                {
                    0 => "ldloc.0",
                    1 => "ldloc.1",
                    2 => "ldloc.2",
                    3 => "ldloc.3",
                    _ => $"ldloc {value}",
                };
            case OpCode.ldarg:
                PushStack();
                return value switch
                {
                    0 => "ldarg.0",
                    1 => "ldarg.1",
                    2 => "ldarg.2",
                    3 => "ldarg.3",
                    _ => $"ldarg {value}",
                };
            case OpCode.ldc_i4: return Emit(OpCode.ldc_i4, value.ToString());
            default: throw new NotImplementedException();
        }
    }
    public string EmitCall(string method, string returnType, List<string> parameterTypes)
    {
        PopStack(parameterTypes.Count);
        if (returnType != LanguageNames.Keywords.Void)
        {
            PushStack();
        }
        return $"call {returnType} {method}({string.Join(", ", parameterTypes)})";
    }



    public static void ResolveOperand(ILGenerator ilGen, SymbolTable symbolTable, uint scopeID, List<(string, int)> statementInfos, int indentLevel, Dictionary<string, int> localIdToIndex, SyntaxNode operand)
    {
        if (operand is IdentifierLeaf identifier)
        {
            LoadIdentifier(ilGen, statementInfos, indentLevel, localIdToIndex, identifier);
        }
        else if (operand is ValueOperationNode valueOpNode)
        {
            valueOpNode.GenerateCode(ilGen, symbolTable, scopeID, statementInfos, indentLevel, localIdToIndex);
        }
        else if (operand is LiteralLeaf literal)
        {
            if (literal is IntLiteralLeaf intLiteral)
            {
                statementInfos.Add((ilGen.Emit(OpCode.ldc_i4, intLiteral.Value), indentLevel));
            }
            else if (literal is BoolLiteralLeaf boolLiteral)
            {
                statementInfos.Add((ilGen.Emit(OpCode.ldc_i4, boolLiteral.Value == LanguageNames.Literals.True ? 1 : 0), indentLevel));
            }
            else
            {
                throw new NotImplementedException();
            }
        }
        else if (operand is FunctionCallExpressionNode funcCallExpr)
        {
            if (funcCallExpr.FunctionInfo == null)
            {
                throw new NotImplementedException($"Semantic Analysis failed! Function call expression '{funcCallExpr.Identifier.Value}' does not have FunctionInfo set!");
            }

            List<string> parameterTypes = [];
            foreach (SymbolTable.SymbolInfo param in funcCallExpr.FunctionInfo.ParameterInfos)
            {
                parameterTypes.Add(GetILTypeName(param.Type));
            }
            foreach (SyntaxNode argument in funcCallExpr.ArgumentList.Children)
            {
                ResolveOperand(ilGen, symbolTable, scopeID, statementInfos, indentLevel, localIdToIndex, argument);
            }

            // debugPrint is the only built-in function
            string method = funcCallExpr.FunctionInfo.IsBuiltIn
                ? "[System.Console]System.Console::WriteLine"
                : $"Program::'{funcCallExpr.FunctionInfo.Name}'";
            string returnType = funcCallExpr.FunctionInfo.SignatureInfo.Type;
            if (returnType != LanguageNames.Keywords.Void)
            {
                returnType = GetILTypeName(returnType);
            }
            statementInfos.Add((ilGen.EmitCall(method, returnType, parameterTypes), indentLevel));
        }
        else
        {
            throw new NotImplementedException($"Unsupported operand type: {operand.GetType().Name}");
        }
    }
    public static void LoadIdentifier(ILGenerator ilGen, List<(string, int)> statementInfos, int indentLevel, Dictionary<string, int> localIdToIndex, IdentifierLeaf identifier)
    {
        if (!localIdToIndex.TryGetValue(identifier.Value, out int index))
        {
            throw new NotImplementedException($"Code generation for variables outside of functions ('{identifier.Value}') isn't supported yet!");
        }

        statementInfos.Add((ilGen.Emit(OpCode.ldloc, index), indentLevel));
    }
}