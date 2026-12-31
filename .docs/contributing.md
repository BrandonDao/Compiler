
### Adding an Operator

1. Create a token for it in `Nodes/Operators/`, and add it to the list in `RegexLexer`.
2. Create an operation node for it in `ValueOperationNodes.cs`, which generates its code. If it needs a new CIL instruction, add that to `ILGenerator`.
3. Update the parser:
    * If it goes between two values, add it to `TryGetInfixPrecedence` and `CreateBinaryOp`, and update `IsLeftAssociative` if necessary.
    * If it goes before a value, add it to `ParsePrefix`.
4. Add its type rules to `ResolveType` in `SemanticAnalyzer`.
