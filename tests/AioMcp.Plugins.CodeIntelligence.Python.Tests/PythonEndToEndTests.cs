using System.Diagnostics;
using AioMcp.Plugins.CodeIntelligence.Capabilities;
using Xunit;
using Xunit.Abstractions;

namespace AioMcp.Plugins.CodeIntelligence.Python.Tests
{
    /// <summary>
    /// End-to-end integration test that creates a multi-file Python project, exercises symbol search,
    /// reads and precision edits through the Code Intelligence capabilities, then executes the edited
    /// Python program with the Python interpreter.
    /// </summary>
    public sealed class PythonEndToEndTests
    {
        private readonly ITestOutputHelper _output;

        public PythonEndToEndTests(ITestOutputHelper output)
        {
            _output = output;
        }

        private const string CalculatorSource = """
            # Precision calculator used for integration testing.
            class Calculator:
                '''Precision calculator used for integration testing.'''

                def __init__(self, seed: int):
                    self.seed = seed

                # Computes the result of adding two values and a scale.
                def compute(self, left: int, right: int, scale: int = 1) -> int:
                    '''Computes the result of adding two values and a scale.'''
                    return (left + right) * scale + self.seed

                def square(self, value: int) -> int:
                    return value * value

                @property
                def seed_value(self) -> int:
                    return self.seed
            """;

        private const string ProgramSource = """
            from calculator import Calculator

            def run() -> int:
                calculator = Calculator(7)
                value = calculator.compute(2, 3, 4)
                squared = calculator.square(value)
                return squared

            if __name__ == "__main__":
                print(f"Result={run()}")
            """;

        private const string TypesSource = """
            from typing import Callable

            type Handler = Callable[[int], str]
            DEFAULT_SCALE = 1
            counter: int = 0

            class Formatter:
                def format(self, value: int) -> str:
                    return str(value)

            class Pair:
                left: int = 0
                right: int = 0
            """;

        /// <summary>Runs the full scenario and verifies the edited Python project executes successfully.</summary>
        [Fact]
        public async Task Complex_python_project_can_be_search_read_edited_and_executed()
        {
            using var fixture = new ComplexFixture();
            var search = new SearchSymbolsCapability();
            var read = new ReadSymbolCapability();
            var edit = new EditCodeCapability();

            _output.WriteLine("Fixture project: " + fixture.RootPath);
            _output.WriteLine("--- initial Program.py ---");
            _output.WriteLine(fixture.Read("program.py"));

            var classes = await fixture.InvokeAsync(search, """{"kind":"class"}""");
            Assert.True(classes.Success, classes.Error);
            var classNames = classes.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            _output.WriteLine("Classes found: " + string.Join(", ", classNames));
            Assert.Contains("Calculator", classNames);
            Assert.Contains("Formatter", classNames);
            Assert.Contains("Pair", classNames);

            var declarations = await fixture.InvokeAsync(
                search,
                """{"kind":["type-alias","property","field","variable","constant"]}""");
            Assert.True(declarations.Success, declarations.Error);
            var declarationNames = declarations.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            _output.WriteLine("Other declarations: " + string.Join(", ", declarationNames));
            Assert.Contains("Handler", declarationNames);
            Assert.Contains("Calculator.seed_value", declarationNames);
            Assert.Contains("Pair.left", declarationNames);
            Assert.Contains("Pair.right", declarationNames);
            Assert.Contains("DEFAULT_SCALE", declarationNames);
            Assert.Contains("counter", declarationNames);

            var readCompute = await fixture.InvokeAsync(
                read,
                """{"path":"calculator.py","name":"Calculator.compute"}""");
            Assert.True(readCompute.Success, readCompute.Error);
            var readText = readCompute.Output!["text"]!.GetValue<string>();
            _output.WriteLine("--- read compute (with comment context) ---");
            _output.WriteLine(readText);
            Assert.True(readCompute.Output["hasComment"]!.GetValue<bool>());
            Assert.Contains("# Computes the result of adding two values and a scale.", readText);
            Assert.Contains("def compute(self, left: int, right: int, scale: int = 1) -> int:", readText);
            Assert.Contains("Computes the result of adding two values and a scale.", readText);

            var renameMethod = await fixture.InvokeAsync(
                edit,
                """{"operation":"rename_symbol","path":"calculator.py","name":"compute","new_name":"compute_precision"}""");
            Assert.True(renameMethod.Success, renameMethod.Error);
            _output.WriteLine($"Rename compute -> compute_precision: occurrences={renameMethod.Output!["occurrences"]}, files={renameMethod.Output["filesChanged"]!.ToJsonString()}");
            Assert.Equal(2, renameMethod.Output["occurrences"]!.GetValue<int>());
            Assert.Contains("def compute_precision(self, left: int, right: int, scale: int = 1) -> int:", fixture.Read("calculator.py"));
            Assert.Contains("calculator.compute_precision(2, 3, 4)", fixture.Read("program.py"));

            var renameClass = await fixture.InvokeAsync(
                edit,
                """{"operation":"rename_symbol","path":"calculator.py","name":"Calculator","new_name":"PrecisionCalculator"}""");
            Assert.True(renameClass.Success, renameClass.Error);
            _output.WriteLine($"Rename Calculator -> PrecisionCalculator: occurrences={renameClass.Output!["occurrences"]}, files={renameClass.Output["filesChanged"]!.ToJsonString()}");
            Assert.Equal(3, renameClass.Output["occurrences"]!.GetValue<int>());
            Assert.Contains("class PrecisionCalculator:", fixture.Read("calculator.py"));
            Assert.Contains("from calculator import PrecisionCalculator", fixture.Read("program.py"));
            Assert.Contains("calculator = PrecisionCalculator(7)", fixture.Read("program.py"));

            var parameters = await fixture.InvokeAsync(
                edit,
                """{"operation":"get_parameters","path":"calculator.py","name":"compute_precision"}""");
            Assert.True(parameters.Success, parameters.Error);
            _output.WriteLine("Parameters before edits: " + parameters.Output!["parameters"]!.ToJsonString());
            Assert.Equal(
                ["self", "left", "right", "scale"],
                parameters.Output["parameters"]!.AsArray().Select(node => node!["name"]!.GetValue<string>()));

            var addParameter = await fixture.InvokeAsync(
                edit,
                """{"operation":"add_parameter","path":"calculator.py","name":"compute_precision","parameter":"bonus: int = 0"}""");
            Assert.True(addParameter.Success, addParameter.Error);
            Assert.Contains("def compute_precision(self, left: int, right: int, scale: int = 1, bonus: int = 0) -> int:", fixture.Read("calculator.py"));

            var renameParameter = await fixture.InvokeAsync(
                edit,
                """{"operation":"rename_parameter","path":"calculator.py","name":"compute_precision","parameter":"left","new_name":"lhs"}""");
            Assert.True(renameParameter.Success, renameParameter.Error);
            var afterRenameParameter = fixture.Read("calculator.py");
            Assert.Contains("def compute_precision(self, lhs: int, right: int, scale: int = 1, bonus: int = 0) -> int:", afterRenameParameter);
            Assert.Contains("return (lhs + right) * scale + self.seed", afterRenameParameter);

            var editParameter = await fixture.InvokeAsync(
                edit,
                """{"operation":"edit_parameter","path":"calculator.py","name":"compute_precision","parameter":"scale","replacement":"factor: int = 2"}""");
            Assert.True(editParameter.Success, editParameter.Error);
            Assert.Contains("factor: int = 2", fixture.Read("calculator.py"));

            var deleteParameter = await fixture.InvokeAsync(
                edit,
                """{"operation":"delete_parameter","path":"calculator.py","name":"compute_precision","parameter":"right"}""");
            Assert.True(deleteParameter.Success, deleteParameter.Error);
            _output.WriteLine("Calculator.py after parameter edits:");
            _output.WriteLine(fixture.Read("calculator.py"));
            Assert.Contains("def compute_precision(self, lhs: int, factor: int = 2, bonus: int = 0) -> int:", fixture.Read("calculator.py"));

            var replaceMethod = await fixture.InvokeAsync(
                edit,
                """
                {
                  "operation": "replace_function",
                  "path": "calculator.py",
                  "name": "compute_precision",
                  "include_comment": true,
                  "source": "# Computes the precision result.\n    def compute_precision(self, lhs: int, factor: int = 2, bonus: int = 0) -> int:\n        return (lhs + 8) * factor + self.seed + bonus"
                }
                """);
            Assert.True(replaceMethod.Success, replaceMethod.Error);
            Assert.Contains("return (lhs + 8) * factor + self.seed + bonus", fixture.Read("calculator.py"));
            _output.WriteLine("Calculator.py after replacing compute_precision:");
            _output.WriteLine(fixture.Read("calculator.py"));

            var replaceMain = await fixture.InvokeAsync(
                edit,
                """
                {
                  "operation": "replace_function",
                  "path": "program.py",
                  "name": "run",
                  "source": "def run() -> int:\n    calculator = PrecisionCalculator(7)\n    value = calculator.compute_precision(2, 4, 0)\n    difference = value - 5\n    return difference * difference"
                }
                """);
            Assert.True(replaceMain.Success, replaceMain.Error);

            var readReplaced = await fixture.InvokeAsync(
                read,
                """{"path":"calculator.py","name":"PrecisionCalculator.compute_precision"}""");
            Assert.True(readReplaced.Success, readReplaced.Error);
            Assert.Contains("# Computes the precision result.", readReplaced.Output!["text"]!.GetValue<string>());

            _output.WriteLine("--- edited program.py ---");
            _output.WriteLine(fixture.Read("program.py"));
            _output.WriteLine("--- edited calculator.py ---");
            _output.WriteLine(fixture.Read("calculator.py"));

            var run = await fixture.RunProgramAsync();
            _output.WriteLine("--- python3 program.py stdout ---");
            _output.WriteLine(run.StandardOutput);
            if (!string.IsNullOrWhiteSpace(run.StandardError))
            {
                _output.WriteLine("--- python3 program.py stderr ---");
                _output.WriteLine(run.StandardError);
            }

            Assert.Equal(0, run.ExitCode);
            Assert.Contains("Result=1764", run.StandardOutput);
        }

        private sealed class ComplexFixture : IDisposable
        {
            public ComplexFixture()
            {
                _ = typeof(PythonSyntaxContributor).Assembly;
                RootPath = Path.Combine(Path.GetTempPath(), "aio-python-e2e-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(RootPath);
                Write("pyproject.toml", """
                    [project]
                    name = "complex-sample"
                    version = "0.1.0"
                    requires-python = ">=3.9"
                    dependencies = []
                    """);
                Write("calculator.py", CalculatorSource);
                Write("program.py", ProgramSource);
                Write("types.py", TypesSource);
            }

            public string RootPath { get; }

            public string Read(string relativePath) => File.ReadAllText(Path.Combine(RootPath, relativePath));

            public void Write(string relativePath, string content) =>
                File.WriteAllText(Path.Combine(RootPath, relativePath), content);

            public Task<AIO.Sdk.Capabilities.CapabilityResult> InvokeAsync(
                AIO.Sdk.Capabilities.ICapability capability,
                string json) =>
                new TestPluginContext(RootPath).InvokeAsync(capability, json);

            public async Task<ProcessResult> RunProgramAsync()
            {
                var python = OperatingSystem.IsWindows() ? "python" : "python3";
                var startInfo = new ProcessStartInfo
                {
                    FileName = python,
                    WorkingDirectory = RootPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false
                };
                startInfo.ArgumentList.Add("-B");
                startInfo.ArgumentList.Add("program.py");
                startInfo.Environment["PYTHONDONTWRITEBYTECODE"] = "1";

                using var process = Process.Start(startInfo)
                    ?? throw new InvalidOperationException("Failed to start Python.");
                var stdoutTask = process.StandardOutput.ReadToEndAsync();
                var stderrTask = process.StandardError.ReadToEndAsync();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException)
                {
                    process.Kill(entireProcessTree: true);
                    throw new TimeoutException("The edited Python project did not finish executing within 90 seconds.");
                }

                return new ProcessResult(process.ExitCode, await stdoutTask, await stderrTask);
            }

            public void Dispose()
            {
                try
                {
                    Directory.Delete(RootPath, recursive: true);
                }
                catch (IOException)
                {
                }
            }
        }

        private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
    }
}
