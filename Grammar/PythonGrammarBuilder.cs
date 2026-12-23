using System.Collections.Generic;
using AioMcp.Plugins.CodeIntelligence.Sdk.Grammar;
using AioMcp.Plugins.CodeIntelligence.Sdk.Tokenisation;
using static AioMcp.Plugins.CodeIntelligence.Sdk.Grammar.Grammar;

namespace AioMcp.Plugins.CodeIntelligence.Python
{
    /// <summary>
    /// Builds the declarative Python document grammar using Code Intelligence SDK combinators.
    /// Rules produce semantic AST nodes for classes, functions, methods, constructors,
    /// destructors, properties, fields, variables, constants, type aliases and parameters.
    /// </summary>
    internal sealed class PythonGrammarBuilder
    {
        private readonly IGrammarEngine _engine;

        private GrammarRule _identifier = null!;
        private GrammarRule _decorator = null!;
        private GrammarRule _decorators = null!;
        private GrammarRule _parenBlock = null!;
        private GrammarRule _bracketBlock = null!;
        private GrammarRule _braceBlock = null!;
        private GrammarRule _parameter = null!;
        private GrammarRule _parameterList = null!;
        private GrammarRule _returnType = null!;
        private GrammarRule _functionPattern = null!;
        private GrammarRule _classBody = null!;
        private GrammarRule _classBodyFallback = null!;
        private GrammarRule _classMemberFunctionRule = null!;
        private GrammarRule _classFieldRule = null!;
        private GrammarRule _nestedClassRule = null!;
        private GrammarRule _topLevelFunctionRule = null!;
        private GrammarRule _topLevelClassRule = null!;
        private GrammarRule _topLevelAssignmentRule = null!;
        private GrammarRule _typeAliasRule = null!;
        private GrammarRule _topLevel = null!;

        internal PythonGrammarBuilder(IGrammarEngine engine)
        {
            _engine = engine;
        }

        internal void RegisterDocument()
        {
            BuildSharedRules();
            BuildClassRules();
            BuildTopLevelRules();

            var document = ZeroOrMore(_topLevel)
                .Node(AstNodeType.Document, "Document", (context, fields) => new AstNode(
                    "Document",
                    context.Start,
                    context.End,
                    children: context.Children,
                    fields: fields,
                    nodeType: AstNodeType.Document));

            _engine.Register(document);
        }

        private void BuildSharedRules()
        {
            _identifier = Token.Exact(TokenKind.Identifier);
            _parenBlock = RecursiveDelimited('(', ')');
            _bracketBlock = RecursiveDelimited('[', ']');
            _braceBlock = RecursiveDelimited('{', '}');

            // The shared tokeniser treats "@name" as an escaped identifier token, so decorator
            // names are matched as identifier tokens whose text starts with '@'.
            var decoratorName = Token.Exact(TokenKind.Identifier).Node("DecoratorName", (context, fields) =>
                context.Start >= 0 && context.Start < context.Source.Length && context.Source[context.Start] == '@'
                    ? new AstNode("DecoratorName", context.Start, context.End, tokenKind: context.TokenKind)
                    : null!);
            _decorator = Sequence(
                decoratorName,
                ZeroOrMore(Sequence(Token.Character('.'), _identifier)),
                Optional(_parenBlock));
            _decorators = ZeroOrMore(_decorator);

            BuildParameterRules();
            BuildFunctionPattern();
        }

        private void BuildParameterRules()
        {
            var star = Choice(
                Sequence(Token.Character('*'), Token.Character('*')),
                Token.Character('*'));
            var typeAnnotation = Sequence(
                Token.Character(':'),
                SkipTokens(false, StopChars(',', ')', '=')));
            var defaultClause = Sequence(
                Token.Character('='),
                SkipTokens(true, StopChars(',', ')')));
            var parameter = Sequence(
                    Optional(star),
                    _identifier.As("name"),
                    Optional(typeAnnotation),
                    Optional(defaultClause))
                .Node(AstNodeType.Parameter, "Parameter", (context, fields) => new AstNode(
                    "Parameter",
                    context.Start,
                    context.End,
                    fields: fields,
                    nodeType: AstNodeType.Parameter));

            var marker = Choice(Token.Character('/'), Token.Character('*'));
            _parameter = Choice(parameter, marker);
            _parameterList = Between(
                Token.Character('('),
                SeparatedList(_parameter, Token.Character(','), allowTrailing: true),
                Token.Character(')'));

            _returnType = Sequence(
                Token.Character('-'),
                Token.Character('>'),
                SkipTokens(false, StopChars(':')));
        }

        private void BuildFunctionPattern()
        {
            _functionPattern = Sequence(
                _decorators,
                Optional(Token.Exact(TokenKind.KeywordAsync)),
                Token.Exact(TokenKind.KeywordDef),
                _identifier.As("name"),
                Optional(_bracketBlock),
                _parameterList,
                Optional(_returnType),
                Token.Character(':'));

            _topLevelFunctionRule = _functionPattern.Node(AstNodeType.Function, "Function", (context, fields) =>
                BuildFunctionNode(context, fields, isMethod: false, requireTopLevel: true));
            _classMemberFunctionRule = _functionPattern.Node(AstNodeType.Method, "Method", (context, fields) =>
                BuildFunctionNode(context, fields, isMethod: true, requireTopLevel: false));
        }

        private void BuildClassRules()
        {
            _classBodyFallback = Token.AnyToken().Node("ClassBodyToken", (context, fields) =>
                PythonSourceLayout.IsInsideClass(context.Source, context.Start)
                    ? new AstNode("ClassBodyToken", context.Start, context.End, tokenKind: context.TokenKind)
                    : null!);

            var fieldPattern = Choice(
                Sequence(_identifier.As("name"), Lookahead(Token.Character('='))),
                Sequence(_identifier.As("name"), Lookahead(Token.Character(':'))));
            _classFieldRule = fieldPattern.Node(AstNodeType.Field, "Field", (context, fields) =>
            {
                if (!PythonSourceLayout.IsDirectClassMember(context.Source, context.Start))
                {
                    return null!;
                }

                var end = PythonSourceLayout.FindLogicalLineEnd(context.Source, context.Start);
                return new AstNode(
                    "Field",
                    context.Start,
                    end,
                    children: context.Children,
                    fields: fields,
                    nodeType: AstNodeType.Field);
            });

            var classBodyItem = Recursive(() => Choice(
                _classMemberFunctionRule,
                _nestedClassRule,
                _classFieldRule,
                _classBodyFallback));
            _classBody = ZeroOrMore(classBodyItem);

            var classPattern = Sequence(
                _decorators,
                Token.Exact(TokenKind.KeywordClass),
                _identifier.As("name"),
                Optional(_bracketBlock),
                Optional(_parenBlock),
                Token.Character(':'),
                _classBody);

            _topLevelClassRule = classPattern.Node(AstNodeType.Class, "Class", (context, fields) =>
                BuildClassNode(context, fields, requireTopLevel: true));
            _nestedClassRule = Recursive(() => classPattern.Node(AstNodeType.Class, "Class", (context, fields) =>
                BuildClassNode(context, fields, requireTopLevel: false)));
        }

        private void BuildTopLevelRules()
        {
            _typeAliasRule = Sequence(
                    Token.Text("type"),
                    _identifier.As("name"),
                    Token.Character('='))
                .Node(AstNodeType.TypeAlias, "TypeAlias", (context, fields) =>
                {
                    if (!PythonSourceLayout.IsTopLevel(context.Source, context.Start))
                    {
                        return null!;
                    }

                    var end = PythonSourceLayout.FindLogicalLineEnd(context.Source, context.Start);
                    return new AstNode(
                        "TypeAlias",
                        context.Start,
                        end,
                        children: context.Children,
                        fields: fields,
                        nodeType: AstNodeType.TypeAlias);
                });

            var assignmentPattern = Choice(
                Sequence(_identifier.As("name"), Lookahead(Token.Character('='))),
                Sequence(_identifier.As("name"), Lookahead(Token.Character(':'))));
            _topLevelAssignmentRule = assignmentPattern.Node(AstNodeType.Variable, "Variable", (context, fields) =>
            {
                if (!PythonSourceLayout.IsTopLevel(context.Source, context.Start))
                {
                    return null!;
                }

                var name = fields["name"].GetText(context.Source).Trim();
                var isConstant = IsConstantName(name);
                var end = PythonSourceLayout.FindLogicalLineEnd(context.Source, context.Start);
                return new AstNode(
                    isConstant ? "Constant" : "Variable",
                    context.Start,
                    end,
                    children: context.Children,
                    fields: fields,
                    nodeType: isConstant ? AstNodeType.Constant : AstNodeType.Variable);
            });

            _topLevel = Choice(
                _topLevelClassRule,
                _topLevelFunctionRule,
                _typeAliasRule,
                _topLevelAssignmentRule,
                Token.AnyToken());
        }

        private static AstNode BuildFunctionNode(
            AstParserContext context,
            IReadOnlyDictionary<string, AstNode> fields,
            bool isMethod,
            bool requireTopLevel)
        {
            var allowed = requireTopLevel
                ? PythonSourceLayout.IsTopLevel(context.Source, context.Start)
                : PythonSourceLayout.IsDirectClassMember(context.Source, context.Start);
            if (!allowed)
            {
                return null!;
            }

            var name = fields["name"].GetText(context.Source).Trim().ToString();
            var nodeType = isMethod
                ? name switch
                {
                    "__init__" => AstNodeType.Constructor,
                    "__del__" => AstNodeType.Destructor,
                    _ => AstNodeType.Method
                }
                : AstNodeType.Function;
            var kind = nodeType.ToString();

            if (isMethod && nodeType == AstNodeType.Method && IsPropertyMethod(context, name))
            {
                nodeType = AstNodeType.Property;
                kind = "Property";
            }

            var headerIndent = PythonSourceLayout.GetLineIndent(context.Source, context.Start);
            var end = PythonSourceLayout.FindSuiteEnd(context.Source, context.End, headerIndent);
            return new AstNode(
                kind,
                context.Start,
                end,
                children: context.Children,
                fields: fields,
                nodeType: nodeType);
        }

        private static AstNode BuildClassNode(
            AstParserContext context,
            IReadOnlyDictionary<string, AstNode> fields,
            bool requireTopLevel)
        {
            var allowed = requireTopLevel
                ? PythonSourceLayout.IsTopLevel(context.Source, context.Start)
                : PythonSourceLayout.IsDirectClassMember(context.Source, context.Start);
            if (!allowed)
            {
                return null!;
            }

            return new AstNode(
                "Class",
                context.Start,
                context.End,
                children: context.Children,
                fields: fields,
                nodeType: AstNodeType.Class);
        }

        private static bool IsPropertyMethod(AstParserContext context, string name)
        {
            var header = context.Source.Slice(context.Start, context.End - context.Start);
            return ContainsText(header, "@property") ||
                   ContainsText(header, ".setter") ||
                   ContainsText(header, "@cached_property");
        }

        private static bool ContainsText(ReadOnlySpan<char> text, string value)
        {
            var needle = value.AsSpan();
            if (needle.Length == 0 || text.Length < needle.Length)
            {
                return false;
            }

            for (var i = 0; i <= text.Length - needle.Length; i++)
            {
                if (text.Slice(i, needle.Length).SequenceEqual(needle))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsConstantName(ReadOnlySpan<char> name)
        {
            var hasLetter = false;
            foreach (var c in name)
            {
                if (char.IsLower(c))
                {
                    return false;
                }

                if (char.IsLetter(c))
                {
                    hasLetter = true;
                }
                else if (!char.IsDigit(c) && c != '_')
                {
                    return false;
                }
            }

            return hasLetter;
        }

        private GrammarRule SkipTokens(bool includeBraces, GrammarRule stop)
        {
            var alternatives = new List<GrammarRule>
            {
                _parenBlock,
                _bracketBlock,
                Sequence(Not(stop), Token.AnyToken())
            };
            if (includeBraces)
            {
                alternatives.Insert(2, _braceBlock);
            }

            return ZeroOrMore(Choice(alternatives.ToArray()));
        }

        private static GrammarRule StopChars(params char[] characters)
        {
            var rules = new GrammarRule[characters.Length];
            for (var i = 0; i < characters.Length; i++)
            {
                rules[i] = Token.Character(characters[i]);
            }

            return rules.Length == 1 ? rules[0] : Choice(rules);
        }

        private static GrammarRule RecursiveDelimited(char open, char close)
        {
            GrammarRule block = null!;
            block = Recursive(() =>
            {
                var body = ZeroOrMore(Choice(
                    block,
                    Sequence(Not(Token.Character(close)), Token.AnyToken())));
                return Between(Token.Character(open), body, Token.Character(close));
            });
            return block;
        }
    }
}
