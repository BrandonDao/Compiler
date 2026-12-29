# A Compiler for My Own Programming Language

I designed a small programming language, and I'm building a compiler for it from scratch in C#. A compiler translates code that people write into instructions that a computer can run. I wrote each step of the translation by hand instead of using tools that generate parts of a compiler automatically.

![Terminal recording: a short program that calculates 2 + 3 * 4 is split into colored words, arranged into a tree, checked for mistakes, and turned into instructions. Running those instructions prints 14](.docs/images/demo.gif)

Above is a small demo of the compiler working, slowed down so that it's easy to follow. It shows how one short program changes at each step:

1. **Source code:** A program written in my language. It calculates `2 + 3 * 4` and prints the answer.
2. **Tokens:** The compiler splits the text into words and symbols. The colors show what kind each one is, like purple for keywords and yellow for numbers.
3. **Syntax tree:** The compiler figures out how the words fit together. `3 * 4` is on its own branch underneath the `+`, so the multiplication happens first, just like in math.
4. **Checks:** The compiler looks for mistakes, like using a name that doesn't exist or storing `true` in a variable that's meant for numbers.
5. **Generated code:** The compiler writes instructions for the .NET virtual machine *(the same one that runs C# programs)*.

At the end, I run the compiled program, and it prints `14`.

### Why I Built This

<!-- TODO (Brandon): write this section -->

### What's Next

I plan on adding C++-style templates and C#-style inheritance to the language. I also want to try using a tool like ANTLR to generate a parser, to see how my handwritten one compares.

The long-term goal is to compile to RISC-V machine code, so that programs written in my language can run on [the operating system that I'm building](https://github.com/BrandonDao/OperatingSystem).

---

## What Works So Far

| Part | What it does | Status |
| :--- | :--- | :--- |
| **Lexer** | Splits the text into tokens, and keeps track of where each one is for error messages | Working in the demo |
| **Parser** | Arranges the tokens into a syntax tree that follows the order of operations | Working in the demo |
| **Semantic analysis** | Checks that names exist, types match, and functions return what they say they do | Working in the demo |
| **Code generation** | Writes instructions for variables, math, true/false logic, and functions | Working in the demo |
| **`while` loops, changing a variable's value, nested blocks** | The parser understands them, but there's no code generation for them | Partly built, the compiler stops with an error |
| **Templates, inheritance, RISC-V output** | | Planned |

---

## Try It

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then run these from the root of the repo. The first command compiles the demo program, and the second one runs the result:

```
dotnet run --project Compiler
dotnet run --project CompiledProgram
```

The first time, the second command also downloads Microsoft's IL assembler, which packages the generated instructions into a file that .NET can run.

To compile a different program, add its path to the first command. There's a longer example that uses most of the language:

```
dotnet run --project Compiler -- Compiler/SampleCode/PassTest.txt
```

To print the full output of every step instead of the short version, add `--log` after the path *(or `-- --log` if there isn't one)*.

---

## Technical Details

### The Language

The syntax is inspired by C# and TypeScript. This program prints `42`, `36`, and `True`:

```
namespace Example
{
    func Main()
    {
        let width: i32 = 6;
        let height: i32 = 7;

        debugPrint(area(width, height));
        debugPrint(area(width));
        debugPrint(!(width == height) & true);
    }

    fn area(width: i32, height: i32) -> i32
    {
        return width * height;
    }
    fn area(side: i32) -> i32
    {
        return area(side, side);
    }
}
```

* **Types:** `i32` *(a whole number)* and `bool` *(true or false)*. Every variable, parameter, and return value has a type that's checked before the program runs.
* **Operators,** from first to last in the order of operations: `!`, then `*` `/` `%`, then `+` `-`, then `==`, then `&`, then `|`.
* **Functions:** can call each other in any order, and can share a name if their parameter types are different *(overloading)*. A program starts at `Main`.
* **Printing:** `debugPrint` is the only built-in function.

### How It Works

* **Lexer:** matches the text against a prioritized list of regular expressions, so that `let` is a keyword instead of a name, and `==` isn't two `=` signs.
* **Parser:** uses recursive descent for statements and Pratt parsing for expressions. It first builds a concrete syntax tree, which keeps everything in the original text, including the whitespace. Then it's simplified into an abstract syntax tree with only what the later steps need.
* **Semantic analysis:** goes through the tree twice. The first pass records every function and variable in a symbol table, and the second pass uses it to check names and types.
* **Code generation:** walks the tree and writes CIL, the instruction set of the .NET virtual machine. It also calculates how much stack space each function needs.

CIL instructions work on a stack: values are pushed onto it, and each operation replaces the values on top with its result. These are the instructions from the demo:

| Instruction | Meaning | Stack afterward |
| :--- | :--- | :--- |
| `ldc.i4.2` | Push `2` | `2` |
| `ldc.i4.3` | Push `3` | `2` `3` |
| `ldc.i4.4` | Push `4` | `2` `3` `4` |
| `mul` | Multiply the top two values | `2` `12` |
| `add` | Add the top two values | `14` |
| `stloc.0` | Save the top value in the first variable, `answer` | |
| `ldloc.0` | Push the value of `answer` | `14` |
| `call ... WriteLine(int32)` | Print the top value | |
| `ret` | Return from the function | |

### Known Limitations

* Language:
    * There's no `if`, and since loops don't work yet either, programs can only run straight from top to bottom.
    * `==` is the only comparison, and there are no strings, comments, or negative number literals *(`0 - 5` works, but `-5` doesn't)*.
    * Other integer sizes *(`i8`, `i16`, and `i64`)* are recognized, but can't be used yet.
    * Variables outside of functions and nested namespaces can be parsed, but there's no code generation for them.
* Error messages:
    * The parser stops at the first mistake, and its messages use the compiler's internal names, like `SemicolonLeaf`.
    * One mistake in a type can cause more than one error.
    * Checks inside of loops and nested blocks are incomplete.
* Testing: There are sample programs, but no automated tests yet.

Some of these, along with other planned improvements, are tracked in the [open issues](https://github.com/BrandonDao/Compiler/issues).

### Where Things Are

| Directory | Contents |
| :--- | :--- |
| `Compiler/` | The command line program, and sample code to compile |
| `CompilerLib/Lexer/` | Splits text into tokens |
| `CompilerLib/Parser/` | Builds the syntax tree. My original grammar is also here, but the parser has since changed how it handles expressions |
| `CompilerLib/Nodes/` | Every type of token and syntax tree node, including the code that each one generates |
| `CompilerLib/SemanticAnalysis/` | The symbol table, and name and type checking |
| `CompilerLib/CodeGen/` | CIL instructions and stack tracking |
| `CompiledProgram/` | Runs the compiler's latest output |

### Adding an Operator

1. Create a token for it in `Nodes/Operators/`, and add it to the list in `RegexLexer`.
2. Create an operation node for it in `ValueOperationNodes.cs`, which generates its code. If it needs a new CIL instruction, add that to `ILGenerator`.
3. Update the parser:
    * If it goes between two values, add it to `TryGetInfixPrecedence` and `CreateBinaryOp`, and update `IsLeftAssociative` if necessary.
    * If it goes before a value, add it to `ParsePrefix`.
4. Add its type rules to `ResolveType` in `SemanticAnalyzer`.
