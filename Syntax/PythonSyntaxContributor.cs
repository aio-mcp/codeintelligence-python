using AioMcp.Plugins.CodeIntelligence.Sdk.Syntax;
using AioMcp.Plugins.CodeIntelligence.Sdk.Tokenisation;

namespace AioMcp.Plugins.CodeIntelligence.Python
{
    /// <summary>
    /// Registers Python keywords, builtin type keywords, string/triple-quoted/prefixed string forms
    /// and hash comments with the AIO Code Intelligence tokeniser.
    /// </summary>
    public sealed class PythonSyntaxContributor : ISyntaxContributor
    {
        private static readonly (string Keyword, TokenKind Kind)[] Keywords =
        [
            ("False", TokenKind.KeywordFalse),
            ("None", TokenKind.KeywordNull),
            ("True", TokenKind.KeywordTrue),
            ("and", TokenKind.Keyword),
            ("as", TokenKind.KeywordAs),
            ("assert", TokenKind.Keyword),
            ("async", TokenKind.KeywordAsync),
            ("await", TokenKind.KeywordAwait),
            ("break", TokenKind.KeywordBreak),
            ("class", TokenKind.KeywordClass),
            ("continue", TokenKind.KeywordContinue),
            ("def", TokenKind.KeywordDef),
            ("del", TokenKind.Keyword),
            ("elif", TokenKind.KeywordElse),
            ("else", TokenKind.KeywordElse),
            ("except", TokenKind.KeywordCatch),
            ("finally", TokenKind.KeywordFinally),
            ("for", TokenKind.KeywordFor),
            ("from", TokenKind.Keyword),
            ("global", TokenKind.Keyword),
            ("if", TokenKind.KeywordIf),
            ("import", TokenKind.KeywordImport),
            ("in", TokenKind.KeywordIn),
            ("is", TokenKind.KeywordIs),
            ("lambda", TokenKind.KeywordLambda),
            ("match", TokenKind.KeywordMatch),
            ("case", TokenKind.KeywordCase),
            ("nonlocal", TokenKind.Keyword),
            ("not", TokenKind.Keyword),
            ("or", TokenKind.Keyword),
            ("pass", TokenKind.Keyword),
            ("raise", TokenKind.KeywordThrow),
            ("return", TokenKind.KeywordReturn),
            ("try", TokenKind.KeywordTry),
            ("while", TokenKind.KeywordWhile),
            ("with", TokenKind.KeywordWith),
            ("yield", TokenKind.KeywordYield),
            ("bool", TokenKind.KeywordType),
            ("bytearray", TokenKind.KeywordType),
            ("bytes", TokenKind.KeywordType),
            ("complex", TokenKind.KeywordType),
            ("dict", TokenKind.KeywordType),
            ("float", TokenKind.KeywordType),
            ("frozenset", TokenKind.KeywordType),
            ("int", TokenKind.KeywordType),
            ("list", TokenKind.KeywordType),
            ("memoryview", TokenKind.KeywordType),
            ("object", TokenKind.KeywordType),
            ("range", TokenKind.KeywordType),
            ("set", TokenKind.KeywordType),
            ("slice", TokenKind.KeywordType),
            ("str", TokenKind.KeywordType),
            ("tuple", TokenKind.KeywordType)
        ];

        /// <summary>Registers Python keyword, string and comment rules.</summary>
        /// <param name="registration">The system-provided syntax registration surface.</param>
        public void RegisterTokenKinds(ISyntaxRegistration registration)
        {
            foreach (var (keyword, kind) in Keywords)
            {
                registration.When(keyword, kind);
            }

            RegisterStrings(registration);
            registration.RegisterLineComment("#");
        }

        private static void RegisterStrings(ISyntaxRegistration registration)
        {
            registration.RegisterStringType('"');
            registration.RegisterStringType('\'');
            registration.AddCustomStringReader("\"\"\"", static (source, contentStart) =>
                ReadTripleQuoted(source, contentStart, '"'));
            registration.AddCustomStringReader("'''", static (source, contentStart) =>
                ReadTripleQuoted(source, contentStart, '\''));

            var prefixes = new List<string>();
            foreach (var rawPrefix in new[] { "r", "u", "b", "f", "br", "rb", "fr", "rf" })
            {
                foreach (var variant in CaseVariants(rawPrefix))
                {
                    if (!prefixes.Contains(variant, StringComparer.Ordinal))
                    {
                        prefixes.Add(variant);
                    }
                }
            }

            foreach (var prefix in prefixes)
            {
                registration.AddCustomStringReader(prefix + "\"");
                registration.AddCustomStringReader(prefix + "'");
                registration.AddCustomStringReader(prefix + "\"\"\"", static (source, contentStart) =>
                    ReadTripleQuoted(source, contentStart, '"'));
                registration.AddCustomStringReader(prefix + "'''", static (source, contentStart) =>
                    ReadTripleQuoted(source, contentStart, '\''));
            }
        }

        private static IEnumerable<string> CaseVariants(string prefix)
        {
            var variants = new List<string> { prefix.ToLowerInvariant() };
            var upper = prefix.ToUpperInvariant();
            if (!variants.Contains(upper, StringComparer.Ordinal))
            {
                variants.Add(upper);
            }

            if (prefix.Length == 2)
            {
                var lowerFirstUpperSecond = $"{char.ToLowerInvariant(prefix[0])}{char.ToUpperInvariant(prefix[1])}";
                var upperFirstLowerSecond = $"{char.ToUpperInvariant(prefix[0])}{char.ToLowerInvariant(prefix[1])}";
                if (!variants.Contains(lowerFirstUpperSecond, StringComparer.Ordinal))
                {
                    variants.Add(lowerFirstUpperSecond);
                }

                if (!variants.Contains(upperFirstLowerSecond, StringComparer.Ordinal))
                {
                    variants.Add(upperFirstLowerSecond);
                }
            }

            return variants;
        }

        private static int ReadTripleQuoted(ReadOnlySpan<char> source, int contentStart, char quote)
        {
            var index = contentStart;
            while (index < source.Length)
            {
                if (source[index] == '\\')
                {
                    index += index + 1 < source.Length ? 2 : 1;
                    continue;
                }

                if (index + 2 < source.Length &&
                    source[index] == quote &&
                    source[index + 1] == quote &&
                    source[index + 2] == quote)
                {
                    return index + 3;
                }

                index++;
            }

            return source.Length;
        }
    }
}
