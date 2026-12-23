using AioMcp.Plugins.CodeIntelligence.Python.Capabilities;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Python.Tests
{
    /// <summary>Verifies Python project metadata inspection and structured diagnostics.</summary>
    public sealed class PythonToolingTests
    {
        /// <summary>Verifies project inspection reports pyproject metadata, dependencies, tools and tests.</summary>
        [Fact]
        public async Task Project_inspect_reports_python_project_metadata_and_test_projects()
        {
            using var fixture = new ToolingFixture();
            fixture.Write(".editorconfig", "root = true\n[*.py]\nindent_size = 4\n");
            fixture.Write("uv.lock", "version = 1\n");
            fixture.Write("pytest.ini", "[pytest]\ntestpaths = tests\n");
            fixture.Write("ruff.toml", "line-length = 100\n");
            fixture.Write("requirements-dev.txt", "coverage>=7.5\npytest-asyncio>=0.23\n");
            fixture.Write("pyproject.toml", """
                [project]
                name = "demo-python"
                version = "1.2.3"
                description = "Demo Python project"
                requires-python = ">=3.10"
                dependencies = [
                  "requests>=2.31",
                  "pydantic<3",
                ]

                [project.optional-dependencies]
                dev = ["pytest>=8.0", "ruff>=0.6", "mypy>=1.10"]

                [project.scripts]
                demo = "demo.cli:main"

                [build-system]
                requires = ["hatchling"]
                build-backend = "hatchling.build"

                [tool.ruff]
                line-length = 100

                [tool.mypy]
                strict = true

                [tool.pytest.ini_options]
                testpaths = ["tests"]
                """);
            fixture.Write("src/demo/__init__.py", "VERSION = \"1.2.3\"\n");
            fixture.Write("tests/test_demo.py", "def test_example():\n    assert True\n");

            var capability = new PythonProjectInspectCapability();
            var result = await fixture.InvokeAsync(capability, "{}");

            Assert.True(result.Success, result.Error);
            Assert.Equal(1, result.Output!["projectCount"]!.GetValue<int>());
            Assert.Equal(1, result.Output["testProjectCount"]!.GetValue<int>());
            Assert.Contains("pyproject.toml", result.Output["testProjects"]!.AsArray().Select(node => node!.GetValue<string>()));

            var project = result.Output["projects"]![0]!.AsObject();
            Assert.Equal("pyproject.toml", project["path"]!.GetValue<string>());
            Assert.Equal("demo-python", project["name"]!.GetValue<string>());
            Assert.Equal("1.2.3", project["version"]!.GetValue<string>());
            Assert.Equal(">=3.10", project["requiresPython"]!.GetValue<string>());
            Assert.Equal("uv", project["packageManager"]!.GetValue<string>());
            Assert.Equal("uv.lock", project["lockfile"]!.GetValue<string>());
            Assert.Equal("hatchling.build", project["buildBackend"]!.GetValue<string>());
            Assert.Equal("hatchling", project["buildRequires"]![0]!.GetValue<string>());
            Assert.Equal(">=2.31", project["dependencies"]!["requests"]!.GetValue<string>());
            Assert.Equal("<3", project["dependencies"]!["pydantic"]!.GetValue<string>());
            Assert.Equal(">=8.0", project["devDependencies"]!["pytest"]!.GetValue<string>());
            Assert.Equal("demo.cli:main", project["scripts"]!["demo"]!.GetValue<string>());
            Assert.True(project["isTestProject"]!.GetValue<bool>());
            Assert.True(project["hasTestsDirectory"]!.GetValue<bool>());
            Assert.Equal("src", project["sourceLayout"]!.GetValue<string>());
            Assert.Contains("pytest", project["testFrameworks"]!.AsArray().Select(node => node!.GetValue<string>()));
            var frameworks = project["frameworks"]!.AsArray().Select(node => node!.GetValue<string>()).ToList();
            Assert.Contains("requests", frameworks);
            Assert.Contains("pydantic", frameworks);
            Assert.Equal(100, project["toolConfig"]!["ruff"]!["line-length"]!.GetValue<int>());
            Assert.True(project["toolConfig"]!["mypy"]!["strict"]!.GetValue<bool>());

            var analysis = result.Output["analysis"]!.AsObject();
            Assert.False(analysis["isMonorepo"]!.GetValue<bool>());
            Assert.Equal(".editorconfig", analysis["editorConfig"]!.GetValue<string>());
            Assert.Contains("uv.lock", analysis["lockfiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("requirements-dev.txt", analysis["requirementsFiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("pytest.ini", analysis["testConfigFiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("ruff.toml", analysis["lintConfigFiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains(".venv", analysis["virtualEnvironments"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("ruff", analysis["configuredTools"]!.AsArray().Select(node => node!.GetValue<string>()));
        }

        /// <summary>Verifies Python syntax errors become structured diagnostics.</summary>
        [Fact]
        public async Task Diagnostics_returns_structured_python_syntax_errors()
        {
            using var fixture = new ToolingFixture();
            fixture.Write("valid.py", "def ok(value: int) -> int:\n    return value + 1\n");
            fixture.Write("broken.py", "def broken(:\n    pass\n");

            var capability = new PythonDiagnosticsCapability();
            var result = await fixture.InvokeAsync(capability, """{"path":"broken.py","include_ruff":false}""");

            Assert.True(result.Success, result.Error);
            Assert.False(result.Output!["success"]!.GetValue<bool>());
            Assert.Equal(1, result.Output["filesChecked"]!.GetValue<int>());
            Assert.Equal(1, result.Output["errorCount"]!.GetValue<int>());
            Assert.Equal(1, result.Output["diagnosticCount"]!.GetValue<int>());
            var diagnostic = result.Output["diagnostics"]![0]!.AsObject();
            Assert.Contains(diagnostic["id"]!.GetValue<string>(), new[] { "SyntaxError", "IndentationError" });
            Assert.Equal("error", diagnostic["severity"]!.GetValue<string>());
            Assert.Equal("syntax", diagnostic["category"]!.GetValue<string>());
            Assert.Equal("python", diagnostic["origin"]!.GetValue<string>());
            Assert.Equal("broken.py", diagnostic["file"]!.GetValue<string>());
            Assert.True(diagnostic["line"]!.GetValue<int>() >= 1);
            Assert.NotNull(diagnostic["suggestedRemediation"]);
        }

        /// <summary>Verifies Ruff diagnostics are parsed when Ruff is available in the project environment.</summary>
        [Fact]
        public async Task Diagnostics_returns_structured_ruff_diagnostics_when_available()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            using var fixture = new ToolingFixture();
            fixture.Write("src/bad.py", "import os\n");
            var ruffDirectory = Path.Combine(fixture.RootPath, ".venv", "bin");
            Directory.CreateDirectory(ruffDirectory);
            var ruffPath = Path.Combine(ruffDirectory, "ruff");
            File.WriteAllText(ruffPath, """
                #!/bin/sh
                printf '%s' '[{"code":"F401","message":"`os` imported but unused","filename":"src/bad.py","location":{"row":1,"column":8},"end_location":{"row":1,"column":10},"url":"https://docs.astral.sh/ruff/rules/unused-import"}]'
                exit 1
                """);
            File.SetUnixFileMode(ruffPath,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

            var capability = new PythonDiagnosticsCapability();
            var result = await fixture.InvokeAsync(capability, """{"path":"src/bad.py"}""");

            Assert.True(result.Success, result.Error);
            Assert.Contains("ruff", result.Output!["tools"]!.AsArray().Select(node => node!.GetValue<string>()));
            var diagnostic = result.Output["diagnostics"]!.AsArray()
                .Select(node => node!.AsObject())
                .First(node => node["id"]!.GetValue<string>() == "F401");
            Assert.Equal("warning", diagnostic["severity"]!.GetValue<string>());
            Assert.Equal("pyflakes", diagnostic["category"]!.GetValue<string>());
            Assert.Equal("ruff", diagnostic["origin"]!.GetValue<string>());
            Assert.Equal("src/bad.py", diagnostic["file"]!.GetValue<string>());
            Assert.Equal(1, diagnostic["line"]!.GetValue<int>());
            Assert.Equal(8, diagnostic["column"]!.GetValue<int>());
            Assert.False(string.IsNullOrWhiteSpace(diagnostic["suggestedRemediation"]!.GetValue<string>()));
        }

        private sealed class ToolingFixture : IDisposable
        {
            private readonly string _root;

            public ToolingFixture()
            {
                _ = typeof(PythonSyntaxContributor).Assembly;
                _root = Path.Combine(Path.GetTempPath(), "aio-python-tooling-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(_root);
                Directory.CreateDirectory(Path.Combine(_root, ".venv"));
            }

            public string RootPath => _root;

            public void Write(string relativePath, string content)
            {
                var full = Path.Combine(_root, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, content);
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
