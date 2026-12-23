using AioMcp.Plugins.CodeIntelligence.Sdk.Syntax;
using AioMcp.Plugins.CodeIntelligence.Sdk.Tokenisation;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Python.Tests
{
    /// <summary>Unit tests for the Python syntax and file extension contribution surfaces.</summary>
    public sealed class SyntaxContributorTests
    {
        /// <summary>Verifies Python keywords, builtin type names, string prefixes and comment rules.</summary>
        [Fact]
        public void Syntax_contributor_registers_python_keywords_strings_and_comments()
        {
            var recorder = new RecordingSyntaxRegistration();
            new PythonSyntaxContributor().RegisterTokenKinds(recorder);

            Assert.Equal(TokenKind.KeywordDef, recorder.Keywords["def"]);
            Assert.Equal(TokenKind.KeywordClass, recorder.Keywords["class"]);
            Assert.Equal(TokenKind.KeywordImport, recorder.Keywords["import"]);
            Assert.Equal(TokenKind.KeywordAsync, recorder.Keywords["async"]);
            Assert.Equal(TokenKind.KeywordAwait, recorder.Keywords["await"]);
            Assert.Equal(TokenKind.KeywordLambda, recorder.Keywords["lambda"]);
            Assert.Equal(TokenKind.KeywordMatch, recorder.Keywords["match"]);
            Assert.Equal(TokenKind.KeywordCase, recorder.Keywords["case"]);
            Assert.Equal(TokenKind.KeywordType, recorder.Keywords["int"]);
            Assert.Equal(TokenKind.KeywordType, recorder.Keywords["str"]);
            Assert.Equal(TokenKind.KeywordType, recorder.Keywords["list"]);
            Assert.Equal(TokenKind.KeywordType, recorder.Keywords["dict"]);
            Assert.Contains('"', recorder.StringTypes);
            Assert.Contains('\'', recorder.StringTypes);
            Assert.Contains("\"\"\"", recorder.Prefixes);
            Assert.Contains("'''", recorder.Prefixes);
            Assert.Contains("r\"", recorder.Prefixes);
            Assert.Contains("f\"", recorder.Prefixes);
            Assert.Contains("#", recorder.LineComments);
        }

        /// <summary>Verifies the file extension handler advertises Python source files.</summary>
        [Fact]
        public void File_extension_handler_reports_python_extensions()
        {
            var extensions = new PythonFileExtensionHandler().GetSupportedExtensions();
            Assert.Contains(".py", extensions);
            Assert.Contains(".pyi", extensions);
            Assert.Contains(".pyw", extensions);
        }

        private sealed class RecordingSyntaxRegistration : ISyntaxRegistration
        {
            public Dictionary<string, TokenKind> Keywords { get; } = new(StringComparer.Ordinal);
            public List<char> StringTypes { get; } = [];
            public List<string> Prefixes { get; } = [];
            public List<string> LineComments { get; } = [];
            public List<(string Open, string Close)> BlockComments { get; } = [];

            public void When(string keyword, TokenKind tokenKind) => Keywords[keyword] = tokenKind;

            public void RegisterStringType(char delimiter) => StringTypes.Add(delimiter);

            public void AddCustomStringReader(string prefix) => Prefixes.Add(prefix);

            public void AddCustomStringReader(string prefix, CustomStringReader reader) => Prefixes.Add(prefix);

            public void RegisterLineComment(string prefix) => LineComments.Add(prefix);

            public void RegisterBlockComment(string open, string close) => BlockComments.Add((open, close));
        }
    }
}
