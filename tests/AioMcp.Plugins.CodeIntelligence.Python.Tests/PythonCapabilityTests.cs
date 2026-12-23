using AioMcp.Plugins.CodeIntelligence.Capabilities;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Python.Tests
{
    /// <summary>
    /// End-to-end tests for Python syntax, grammar AST symbols, symbol reads and targeted edits
    /// through the real Code Intelligence capabilities.
    /// </summary>
    public sealed class PythonCapabilityTests
    {
        private const string CalculatorSource = """
            # Performs calculations.
            class Calculator:
                '''
                Performs calculations.
                '''

                def __init__(self, seed: int):
                    self.seed = seed

                # Adds two numbers.
                def add(self, left: int, right: int) -> int:
                    '''
                    Adds two numbers.
                    '''
                    return left + right + self.seed

                def multiply(self, left: int, right: int) -> int:
                    return left * right

                @property
                def value(self) -> int:
                    return self.seed
            """;

        private const string ProgramSource = """
            from calculator import Calculator

            def run() -> int:
                calculator = Calculator(10)
                return calculator.add(1, 2)
            """;

        private const string TypesSource = """
            from typing import Callable

            type Handler = Callable[[int], str]
            DEFAULT_SCALE = 1
            counter: int = 0

            class Formatter:
                def format(self, value: int) -> str:
                    return str(value)

            class Outer:
                class Inner:
                    def ping(self) -> str:
                        return "pong"

            async def fetch(url: str) -> str:
                return url

            def configure(host: str, port: int = 8080, *args, **kwargs) -> str:
                return host
            """;

        /// <summary>Verifies symbol search finds Python declarations and wildcards.</summary>
        [Fact]
        public async Task Symbol_search_finds_python_declarations_and_wildcards()
        {
            using var fixture = new PythonFixture();
            var capability = new SearchSymbolsCapability();

            var classes = await fixture.InvokeAsync(capability, """{"kind":"class"}""");
            Assert.True(classes.Success, classes.Error);
            var names = classes.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            Assert.Contains("Calculator", names);
            Assert.Contains("Outer.Inner", names);

            var methods = await fixture.InvokeAsync(capability, """{"query":"add","kind":"method"}""");
            Assert.True(methods.Success, methods.Error);
            Assert.Equal(1, methods.Output!["total"]!.GetValue<int>());
            var add = methods.Output["symbols"]![0]!;
            Assert.Equal("add", add["name"]!.GetValue<string>());
            Assert.Equal("Calculator.add", add["qualifiedName"]!.GetValue<string>());

            var wildcard = await fixture.InvokeAsync(capability, """{"query":"mult*"}""");
            Assert.True(wildcard.Success, wildcard.Error);
            Assert.Equal("multiply", wildcard.Output!["symbols"]![0]!["name"]!.GetValue<string>());

            var parameters = await fixture.InvokeAsync(capability, """{"kind":"parameter","path":"calculator.py"}""");
            Assert.True(parameters.Success, parameters.Error);
            var parameterNames = parameters.Output!["symbols"]!.AsArray()
                .Select(node => node!["name"]!.GetValue<string>())
                .ToList();
            Assert.Contains("left", parameterNames);
            Assert.Contains("right", parameterNames);
            Assert.Contains("self", parameterNames);

            var property = await fixture.InvokeAsync(capability, """{"kind":"property"}""");
            Assert.True(property.Success, property.Error);
            Assert.Contains("value", property.Output!["symbols"]!.AsArray()
                .Select(node => node!["name"]!.GetValue<string>()));
        }

        /// <summary>Verifies reading a Python method includes its preceding comment and docstring.</summary>
        [Fact]
        public async Task Symbol_read_includes_python_comment_and_docstring()
        {
            using var fixture = new PythonFixture();
            var capability = new ReadSymbolCapability();

            var result = await fixture.InvokeAsync(
                capability,
                """{"path":"calculator.py","name":"Calculator.add"}""");
            Assert.True(result.Success, result.Error);
            var output = result.Output!;
            Assert.Equal("method", output["kind"]!.GetValue<string>());
            Assert.True(output["hasComment"]!.GetValue<bool>());
            Assert.Contains("# Adds two numbers.", output["comment"]!["text"]!.GetValue<string>());
            Assert.Contains("def add(self, left: int, right: int) -> int:", output["symbolText"]!.GetValue<string>());
            Assert.Contains("Adds two numbers.", output["text"]!.GetValue<string>());
            Assert.Contains("return left + right + self.seed", output["text"]!.GetValue<string>());
            Assert.StartsWith("# Adds two numbers.", output["text"]!.GetValue<string>());

            var property = await fixture.InvokeAsync(
                capability,
                """{"path":"calculator.py","name":"value","kind":"property"}""");
            Assert.True(property.Success, property.Error);
            Assert.Contains("@property", property.Output!["symbolText"]!.GetValue<string>());
        }

        /// <summary>Verifies edits rename Python symbols with dependency lookup and edit parameters.</summary>
        [Fact]
        public async Task Edits_support_rename_dependency_lookup_and_parameter_operations()
        {
            using var fixture = new PythonFixture();
            var capability = new EditCodeCapability();

            var rename = await fixture.InvokeAsync(
                capability,
                """{"operation":"rename_symbol","path":"calculator.py","name":"add","new_name":"sum_values"}""");
            Assert.True(rename.Success, rename.Error);
            Assert.Equal(2, rename.Output!["occurrences"]!.GetValue<int>());
            Assert.Contains("def sum_values(self, left: int, right: int) -> int:", fixture.Read("calculator.py"));
            Assert.Contains("calculator.sum_values(1, 2)", fixture.Read("program.py"));

            var parameters = await fixture.InvokeAsync(
                capability,
                """{"operation":"get_parameters","path":"calculator.py","name":"sum_values"}""");
            Assert.True(parameters.Success, parameters.Error);
            Assert.Equal(
                ["self", "left", "right"],
                parameters.Output!["parameters"]!.AsArray().Select(node => node!["name"]!.GetValue<string>()));

            var addParameter = await fixture.InvokeAsync(
                capability,
                """{"operation":"add_parameter","path":"calculator.py","name":"sum_values","parameter":"scale: int = 1"}""");
            Assert.True(addParameter.Success, addParameter.Error);
            Assert.Contains("def sum_values(self, left: int, right: int, scale: int = 1) -> int:", fixture.Read("calculator.py"));

            var replaceBody = await fixture.InvokeAsync(
                capability,
                """
                {
                  "operation": "replace_body",
                  "path": "calculator.py",
                  "name": "multiply",
                  "source": "def multiply(self, left: int, right: int) -> int:\n        return left * right * 2"
                }
                """);
            Assert.True(replaceBody.Success, replaceBody.Error);
            Assert.Contains("return left * right * 2", fixture.Read("calculator.py"));

            var commentReplace = await fixture.InvokeAsync(
                capability,
                """
                {
                  "operation": "replace_function",
                  "path": "calculator.py",
                  "name": "sum_values",
                  "source": "def sum_values(self, left: int, right: int) -> int:\n        return left + right",
                  "include_comment": true
                }
                """);
            Assert.True(commentReplace.Success, commentReplace.Error);
            Assert.DoesNotContain("Adds two numbers", fixture.Read("calculator.py"));
        }

        /// <summary>Verifies broad Python declaration forms parse into searchable symbols.</summary>
        [Fact]
        public async Task Symbol_search_handles_broad_python_declaration_forms()
        {
            using var fixture = new PythonFixture();
            var capability = new SearchSymbolsCapability();

            foreach (var (kind, expected) in new[]
                     {
                         ("class", "Formatter"),
                         ("class", "Outer.Inner"),
                         ("method", "Outer.Inner.ping"),
                         ("constructor", "Calculator.__init__"),
                         ("property", "Calculator.value"),
                         ("type-alias", "Handler"),
                         ("function", "fetch"),
                         ("function", "configure"),
                         ("constant", "DEFAULT_SCALE"),
                         ("variable", "counter")
                     })
            {
                var result = await fixture.InvokeAsync(capability, $$"""{"kind":"{{kind}}"}""");
                Assert.True(result.Success, result.Error);
                var qualified = result.Output!["symbols"]!.AsArray()
                    .Select(node => node!["qualifiedName"]!.GetValue<string>())
                    .ToList();
                Assert.Contains(expected, qualified);
            }

            var configureParameters = await fixture.InvokeAsync(
                capability,
                """{"kind":"parameter","path":"types.py"}""");
            Assert.True(configureParameters.Success, configureParameters.Error);
            var paramNames = configureParameters.Output!["symbols"]!.AsArray()
                .Select(node => node!["name"]!.GetValue<string>())
                .ToList();
            Assert.Contains("host", paramNames);
            Assert.Contains("port", paramNames);
            Assert.Contains("args", paramNames);
            Assert.Contains("kwargs", paramNames);
        }

        /// <summary>Verifies unsupported file extensions return module guidance.</summary>
        [Fact]
        public async Task Unsupported_extension_returns_handler_guidance()
        {
            using var fixture = new PythonFixture();
            fixture.Write("notes.txt", "def not_python(): pass");
            var capability = new EditCodeCapability();

            var result = await fixture.InvokeAsync(
                capability,
                """{"operation":"rename_symbol","path":"notes.txt","name":"not_python","new_name":"other"}""");
            Assert.False(result.Success);
            Assert.Equal("no_file_handler", result.ErrorCode);
            Assert.Contains("IFileExtensionHandler", result.Error);
            Assert.Contains("language-support", result.Error);
        }

        private sealed class PythonFixture : IDisposable
        {
            private readonly string _root;

            public PythonFixture()
            {
                _ = typeof(PythonSyntaxContributor).Assembly;
                _root = Path.Combine(Path.GetTempPath(), "aio-python-tests-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(_root);
                Write("calculator.py", CalculatorSource);
                Write("program.py", ProgramSource);
                Write("types.py", TypesSource);
            }

            public string Read(string relativePath) => File.ReadAllText(Path.Combine(_root, relativePath));

            public void Write(string relativePath, string content)
            {
                var path = Path.Combine(_root, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, content);
            }

            public Task<AIO.Sdk.Capabilities.CapabilityResult> InvokeAsync(
                AIO.Sdk.Capabilities.ICapability capability,
                string json) =>
                new TestPluginContext(_root).InvokeAsync(capability, json);

            public void Dispose()
            {
                try
                {
                    Directory.Delete(_root, recursive: true);
                }
                catch (IOException)
                {
                }
            }
        }
    }
}
