using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AIO.Sdk;
using AIO.Sdk.Capabilities;

namespace AioMcp.Plugins.CodeIntelligence.Python.Capabilities
{
    /// <summary>
    /// Runs Python syntax checks through the Python interpreter's AST parser and optionally Ruff
    /// (when available in the project virtual environment or PATH), returning structured diagnostics.
    /// </summary>
    public sealed class PythonDiagnosticsCapability : ICapability
    {
        /// <summary>The stable capability identifier.</summary>
        public const string CapabilityId = "codeintelligence.python.diagnostics";

        private static readonly string[] IgnoredDirectories =
        [
            ".git", ".idea", ".vs", ".vscode", "node_modules", "__pycache__", ".venv", "venv", "env",
            ".tox", ".nox", ".pytest_cache", ".ruff_cache", ".mypy_cache", ".pytype", "build", "dist",
            "site-packages", ".eggs", "artifacts"
        ];

        private const string SyntaxCheckScript = """
            import ast, json, pathlib, sys
            for raw in sys.stdin.read().splitlines():
                if not raw.strip():
                    continue
                path = pathlib.Path(raw)
                try:
                    source = path.read_text(encoding="utf-8")
                    ast.parse(source, filename=str(path))
                except SyntaxError as error:
                    print(json.dumps({
                        "file": str(path),
                        "type": type(error).__name__,
                        "message": error.msg,
                        "line": error.lineno,
                        "column": error.offset,
                        "endLine": getattr(error, "end_lineno", None),
                        "endColumn": getattr(error, "end_offset", None)
                    }), flush=True)
                except Exception as error:
                    print(json.dumps({
                        "file": str(path),
                        "type": type(error).__name__,
                        "message": str(error),
                        "line": None,
                        "column": None
                    }), flush=True)
            """;

        /// <summary>Describes the structured Python diagnostics capability.</summary>
        public CapabilityDescriptor Describe() => new()
        {
            Id = CapabilityId,
            Name = "Python Diagnostics",
            Description =
                "Checks Python files with the Python interpreter's AST parser and optionally Ruff, returning structured " +
                "diagnostics with id, severity, message, category, origin, file, line, column and suggested remediation.",
            Tags = ["python", "diagnostics", "warnings", "errors", "linting", "static-analysis", "code.quality"],
            Categories = ["python", "software.python-engineering", "codeintelligence"],
            Inputs = ["project"],
            Outputs = ["diagnostics"],
            Permissions = [AioPermission.FileSystemRead, AioPermission.ProcessExecution],
            InputSchema = JsonNode.Parse(
                """
                {
                  "type": "object",
                  "properties": {
                    "path": {
                      "type": "string",
                      "description": "Optional file, directory, package or project path relative to the project root. Defaults to the project root."
                    },
                    "severity": {
                      "oneOf": [{ "type": "string" }, { "type": "array", "items": { "type": "string" } }],
                      "description": "Optional severity filter: error or warning."
                    },
                    "include_ruff": {
                      "type": "boolean",
                      "description": "Run Ruff when it is available in the project virtual environment or PATH. Defaults to true."
                    },
                    "max_diagnostics": {
                      "type": "integer",
                      "minimum": 1,
                      "maximum": 1000,
                      "description": "Maximum diagnostics returned. Defaults to 200."
                    }
                  },
                  "additionalProperties": false
                }
                """)
        };

        /// <summary>Runs Python syntax checks and optional Ruff diagnostics.</summary>
        public async Task<CapabilityResult> ExecuteAsync(CapabilityInvocation invocation, CancellationToken cancellationToken)
        {
            string? path;
            bool includeRuff;
            int maxDiagnostics;
            IReadOnlyList<string> severityFilter;
            try
            {
                path = CapabilityArguments.GetOptionalString(invocation.Arguments, "path");
                includeRuff = CapabilityArguments.GetOptionalBool(invocation.Arguments, "include_ruff", true);
                maxDiagnostics = Math.Clamp(CapabilityArguments.GetOptionalInt(invocation.Arguments, "max_diagnostics") ?? 200, 1, 1000);
                severityFilter = CapabilityArguments.GetOptionalStringList(invocation.Arguments, "severity");
            }
            catch (ArgumentException ex)
            {
                return CapabilityResult.Fail(ex.Message, "invalid_arguments");
            }

            var rootPath = invocation.Services.Project.RootPath;
            string targetPath;
            try
            {
                targetPath = string.IsNullOrWhiteSpace(path)
                    ? Path.GetFullPath(rootPath)
                    : invocation.Services.Project.ResolvePath(path);
            }
            catch (UnauthorizedAccessException ex)
            {
                return CapabilityResult.Fail(ex.Message, "path_outside_project");
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return CapabilityResult.Fail(ex.Message, "invalid_path");
            }

            if (!File.Exists(targetPath) && !Directory.Exists(targetPath))
            {
                return CapabilityResult.Fail($"Path '{path}' was not found.", "file_not_found");
            }

            var files = CollectPythonFiles(targetPath);
            if (files.Count == 0)
            {
                return CapabilityResult.Ok(new JsonObject
                {
                    ["target"] = RelativePath(rootPath, targetPath),
                    ["success"] = true,
                    ["filesChecked"] = 0,
                    ["errorCount"] = 0,
                    ["warningCount"] = 0,
                    ["diagnosticCount"] = 0,
                    ["truncated"] = false,
                    ["diagnostics"] = new JsonArray(),
                    ["tools"] = new JsonArray(),
                    ["outputSummary"] = null
                });
            }

            var diagnostics = new List<JsonObject>();
            var tools = new JsonArray();
            string? outputSummary = null;
            var pythonExecutable = FindPythonExecutable(rootPath, targetPath);
            var pythonResult = await RunPythonSyntaxCheckAsync(
                pythonExecutable,
                rootPath,
                files,
                diagnostics,
                cancellationToken);
            if (pythonResult is not null)
            {
                return pythonResult;
            }

            tools.Add("python-ast");

            if (includeRuff)
            {
                var ruffExecutable = FindTool(rootPath, targetPath, "ruff");
                if (ruffExecutable is not null)
                {
                    var ruffRan = await RunRuffAsync(
                        ruffExecutable,
                        rootPath,
                        files,
                        diagnostics,
                        cancellationToken);
                    if (ruffRan)
                    {
                        tools.Add("ruff");
                    }
                }
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var unique = new List<JsonObject>();
            foreach (var diagnostic in diagnostics)
            {
                var severity = (string?)diagnostic["severity"] ?? "error";
                if (severityFilter.Count > 0 && !severityFilter.Contains(severity, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                var key = $"{severity}|{diagnostic["id"]}|{diagnostic["file"]}|{diagnostic["line"]}|{diagnostic["column"]}|{diagnostic["message"]}";
                if (seen.Add(key))
                {
                    unique.Add(diagnostic);
                }
            }

            var truncated = unique.Count > maxDiagnostics;
            if (truncated)
            {
                outputSummary = $"Showing {maxDiagnostics} of {unique.Count} diagnostics.";
                unique = unique.Take(maxDiagnostics).ToList();
            }

            var errors = unique.Count(item => string.Equals((string?)item["severity"], "error", StringComparison.OrdinalIgnoreCase));
            var warnings = unique.Count(item => string.Equals((string?)item["severity"], "warning", StringComparison.OrdinalIgnoreCase));
            return CapabilityResult.Ok(new JsonObject
            {
                ["target"] = RelativePath(rootPath, targetPath),
                ["success"] = errors == 0,
                ["filesChecked"] = files.Count,
                ["errorCount"] = errors,
                ["warningCount"] = warnings,
                ["diagnosticCount"] = unique.Count,
                ["truncated"] = truncated,
                ["diagnostics"] = new JsonArray(unique.Select(item => (JsonNode?)item).ToArray()),
                ["tools"] = tools,
                ["outputSummary"] = outputSummary
            });
        }

        private static async Task<CapabilityResult?> RunPythonSyntaxCheckAsync(
            string pythonExecutable,
            string rootPath,
            List<string> files,
            List<JsonObject> diagnostics,
            CancellationToken cancellationToken)
        {
            Process? process;
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = pythonExecutable,
                    WorkingDirectory = rootPath,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    StandardInputEncoding = new UTF8Encoding(false),
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                startInfo.ArgumentList.Add("-B");
                startInfo.ArgumentList.Add("-c");
                startInfo.ArgumentList.Add(SyntaxCheckScript);
                process = Process.Start(startInfo);
                if (process is null)
                {
                    return CapabilityResult.Fail($"Could not start Python interpreter '{pythonExecutable}'.", "python_not_found");
                }
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                return CapabilityResult.Fail(
                    $"Could not start Python interpreter '{pythonExecutable}': {ex.Message}. Install Python or use the project's virtual environment.",
                    "python_not_found");
            }

            using (process)
            {
                try
                {
                    await process.StandardInput.WriteAsync(string.Join('\n', files));
                    await process.StandardInput.FlushAsync(cancellationToken);
                    process.StandardInput.Close();
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    timeout.CancelAfter(TimeSpan.FromMinutes(2));
                    var stdoutTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
                    var stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);
                    try
                    {
                        await process.WaitForExitAsync(timeout.Token);
                    }
                    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                    {
                        TryKill(process);
                        return CapabilityResult.Fail("Python syntax check timed out after 2 minutes.", "build_timeout");
                    }

                    var stdout = await stdoutTask;
                    var stderr = await stderrTask;
                    foreach (var line in stdout.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
                    {
                        try
                        {
                            using var document = JsonDocument.Parse(line);
                            var root = document.RootElement;
                            var rawFile = root.TryGetProperty("file", out var fileElement) ? fileElement.GetString() ?? "" : "";
                            var type = root.TryGetProperty("type", out var typeElement) ? typeElement.GetString() ?? "SyntaxError" : "SyntaxError";
                            var message = root.TryGetProperty("message", out var messageElement) ? messageElement.GetString() ?? "Syntax error" : "Syntax error";
                            int? lineNumber = root.TryGetProperty("line", out var lineElement) && lineElement.ValueKind == JsonValueKind.Number && lineElement.TryGetInt32(out var parsedLine) ? parsedLine : null;
                            int? columnNumber = root.TryGetProperty("column", out var columnElement) && columnElement.ValueKind == JsonValueKind.Number && columnElement.TryGetInt32(out var parsedColumn) ? parsedColumn : null;
                            diagnostics.Add(new JsonObject
                            {
                                ["id"] = type,
                                ["severity"] = "error",
                                ["message"] = message,
                                ["category"] = "syntax",
                                ["origin"] = "python",
                                ["file"] = ResolveDiagnosticPath(rootPath, rawFile),
                                ["line"] = lineNumber,
                                ["column"] = columnNumber,
                                ["suggestedRemediation"] = type == "IndentationError"
                                    ? "Fix indentation so the block is consistently indented beyond its header."
                                    : "Fix the reported Python syntax or punctuation at the indicated location."
                            });
                        }
                        catch (JsonException)
                        {
                        }
                    }

                    if (process.ExitCode != 0 && diagnostics.Count == 0)
                    {
                        var summary = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
                        return CapabilityResult.Fail(
                            $"Python syntax check failed with exit code {process.ExitCode}: {Truncate(summary.Trim(), 1000)}",
                            "python_check_failed");
                    }
                }
                finally
                {
                    TryKill(process);
                }
            }

            return null;
        }

        private static async Task<bool> RunRuffAsync(
            string ruffExecutable,
            string rootPath,
            List<string> files,
            List<JsonObject> diagnostics,
            CancellationToken cancellationToken)
        {
            ProcessStartInfo startInfo;
            if (ruffExecutable.EndsWith(".py", StringComparison.OrdinalIgnoreCase))
            {
                var python = FindPythonExecutable(rootPath, rootPath);
                startInfo = new ProcessStartInfo { FileName = python };
                startInfo.ArgumentList.Add(ruffExecutable);
            }
            else
            {
                startInfo = new ProcessStartInfo { FileName = ruffExecutable };
            }

            startInfo.WorkingDirectory = rootPath;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.UseShellExecute = false;
            startInfo.StandardOutputEncoding = Encoding.UTF8;
            startInfo.StandardErrorEncoding = Encoding.UTF8;
            startInfo.ArgumentList.Add("check");
            startInfo.ArgumentList.Add("--output-format");
            startInfo.ArgumentList.Add("json");
            startInfo.ArgumentList.Add("--no-cache");
            foreach (var file in files)
            {
                startInfo.ArgumentList.Add(file);
            }

            Process? process;
            try
            {
                process = Process.Start(startInfo);
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                return false;
            }

            if (process is null)
            {
                return false;
            }

            using (process)
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromMinutes(2));
                var stdoutTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
                var stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    TryKill(process);
                    return true;
                }

                var stdout = await stdoutTask;
                _ = await stderrTask;
                if (string.IsNullOrWhiteSpace(stdout))
                {
                    return process.ExitCode <= 1;
                }

                try
                {
                    var root = JsonNode.Parse(stdout) as JsonArray;
                    if (root is null)
                    {
                        return true;
                    }

                    foreach (var item in root.OfType<JsonObject>())
                    {
                        var code = GetString(item, "code") ?? "RUF";
                        var message = GetString(item, "message") ?? "";
                        var rawFile = GetString(item, "filename") ?? "";
                        var location = item["location"] as JsonObject;
                        var lineNumber = location?["row"] is JsonValue rowValue && rowValue.TryGetValue<int>(out var row) ? row : (int?)null;
                        var columnNumber = location?["column"] is JsonValue colValue && colValue.TryGetValue<int>(out var col) ? col : (int?)null;
                        var severity = code.StartsWith("E9", StringComparison.OrdinalIgnoreCase) ||
                                       code.StartsWith("F821", StringComparison.OrdinalIgnoreCase)
                            ? "error"
                            : "warning";
                        diagnostics.Add(new JsonObject
                        {
                            ["id"] = code,
                            ["severity"] = severity,
                            ["message"] = message,
                            ["category"] = RuffCategory(code),
                            ["origin"] = "ruff",
                            ["file"] = ResolveDiagnosticPath(rootPath, rawFile),
                            ["line"] = lineNumber,
                            ["column"] = columnNumber,
                            ["suggestedRemediation"] = SuggestedRemediation(code)
                        });
                    }
                }
                catch (JsonException)
                {
                }

                return true;
            }
        }

        private static List<string> CollectPythonFiles(string targetPath)
        {
            var files = new List<string>();
            if (File.Exists(targetPath))
            {
                if (IsPythonFile(targetPath))
                {
                    files.Add(Path.GetFullPath(targetPath));
                }

                return files;
            }

            var stack = new Stack<string>();
            stack.Push(Path.GetFullPath(targetPath));
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                foreach (var file in SafeEnumerateFiles(current))
                {
                    if (IsPythonFile(file))
                    {
                        files.Add(Path.GetFullPath(file));
                    }
                }

                foreach (var child in SafeEnumerateDirectories(current))
                {
                    if (!IgnoredDirectories.Contains(Path.GetFileName(child), StringComparer.OrdinalIgnoreCase))
                    {
                        stack.Push(child);
                    }
                }
            }

            files.Sort(StringComparer.Ordinal);
            return files;
        }

        private static bool IsPythonFile(string path)
        {
            var extension = Path.GetExtension(path);
            return extension.Equals(".py", StringComparison.OrdinalIgnoreCase) ||
                   extension.Equals(".pyi", StringComparison.OrdinalIgnoreCase) ||
                   extension.Equals(".pyw", StringComparison.OrdinalIgnoreCase);
        }

        private static string FindPythonExecutable(string rootPath, string targetPath)
        {
            var local = FindVirtualEnvironmentTool(targetPath, ["python3", "python"], rootPath);
            if (local is not null)
            {
                return local;
            }

            local = FindVirtualEnvironmentTool(rootPath, ["python3", "python"], rootPath);
            if (local is not null)
            {
                return local;
            }

            return OperatingSystem.IsWindows() ? "python" : "python3";
        }

        private static string? FindTool(string rootPath, string targetPath, string toolName)
        {
            return FindVirtualEnvironmentTool(targetPath, [toolName], rootPath) ??
                   FindVirtualEnvironmentTool(rootPath, [toolName], rootPath) ??
                   toolName;
        }

        private static string? FindVirtualEnvironmentTool(
            string startDirectory,
            string[] toolNames,
            string rootPath)
        {
            var directory = File.Exists(startDirectory) ? Path.GetDirectoryName(startDirectory)! : Path.GetFullPath(startDirectory);
            var root = NormalizePath(rootPath);
            while (!string.IsNullOrWhiteSpace(directory))
            {
                foreach (var candidates in new[]
                         {
                             Path.Combine(directory, ".venv", "bin"),
                             Path.Combine(directory, "venv", "bin"),
                             Path.Combine(directory, "env", "bin"),
                             Path.Combine(directory, ".venv", "Scripts"),
                             Path.Combine(directory, "venv", "Scripts"),
                             Path.Combine(directory, "env", "Scripts")
                         })
                {
                    foreach (var tool in toolNames)
                    {
                        foreach (var extension in new[] { "", ".exe" })
                        {
                            var candidate = Path.Combine(candidates, tool + extension);
                            if (File.Exists(candidate))
                            {
                                return Path.GetFullPath(candidate);
                            }
                        }
                    }
                }

                var parent = Path.GetDirectoryName(directory);
                if (parent is null || string.Equals(parent, directory, StringComparison.Ordinal) ||
                    !NormalizePath(parent).StartsWith(root, OperatingSystem.IsWindows()
                        ? StringComparison.OrdinalIgnoreCase
                        : StringComparison.Ordinal))
                {
                    break;
                }

                directory = parent;
            }

            return null;
        }

        private static string RuffCategory(string code)
        {
            if (code.Length == 0)
            {
                return "lint";
            }

            var prefix = new string(code.TakeWhile(char.IsLetter).ToArray()).ToUpperInvariant();
            return prefix switch
            {
                "E" or "W" or "C90" => "style",
                "F" => "pyflakes",
                "I" => "imports",
                "B" => "bugbear",
                "UP" => "upgrade",
                "SIM" => "simplify",
                "S" => "security",
                "ANN" => "annotations",
                "D" => "docstrings",
                "PL" => "pylint",
                "PT" => "pytest",
                "T20" => "print",
                "ARG" => "arguments",
                "PTH" => "pathlib",
                "N" => "naming",
                "C4" => "comprehension",
                "ERA" => "commented-code",
                "DTZ" => "datetime",
                _ => "lint"
            };
        }

        private static string? SuggestedRemediation(string code)
        {
            return code.ToUpperInvariant() switch
            {
                "F401" => "Remove the unused import or make its usage explicit.",
                "F841" => "Remove the unused local variable or use it.",
                "F821" => "Define or import the referenced name before use.",
                "F811" => "Remove the duplicate definition or rename the symbol.",
                "E501" => "Wrap or split the line to respect the configured line length.",
                "I001" => "Sort and format the import block (for example with ruff check --fix).",
                "E722" => "Catch specific exception types instead of a bare except.",
                "B006" => "Use None as the default and create the mutable value inside the function.",
                "S105" or "S106" or "S107" => "Move hardcoded credentials to environment variables or a secret manager.",
                "UP035" => "Import the modern typing location or use built-in generic types.",
                "ANN201" or "ANN001" => "Add a type annotation matching the project's typing policy.",
                "RUF100" => "Remove the unused noqa directive.",
                _ => null
            };
        }

        private static string? GetString(JsonObject node, string property)
        {
            return node[property] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
        }

        private static IEnumerable<string> SafeEnumerateFiles(string directory)
        {
            try
            {
                return Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly).ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }

        private static IEnumerable<string> SafeEnumerateDirectories(string directory)
        {
            try
            {
                return Directory.EnumerateDirectories(directory, "*", SearchOption.TopDirectoryOnly).ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }

        private static string? ResolveDiagnosticPath(string rootPath, string rawFile)
        {
            if (string.IsNullOrWhiteSpace(rawFile))
            {
                return null;
            }

            if (Path.IsPathRooted(rawFile))
            {
                return RelativePath(rootPath, rawFile);
            }

            try
            {
                var combined = Path.GetFullPath(Path.Combine(rootPath, rawFile));
                return RelativePath(rootPath, combined);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return rawFile;
            }
        }

        private static string RelativePath(string rootPath, string path)
        {
            try
            {
                var normalizedRoot = NormalizePath(rootPath);
                var normalizedPath = NormalizePath(path);
                var relative = Path.GetRelativePath(normalizedRoot, normalizedPath).Replace('\\', '/');
                return relative.StartsWith("..", StringComparison.Ordinal) ? normalizedPath : relative;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return path;
            }
        }

        private static string NormalizePath(string path)
        {
            var full = Path.GetFullPath(path);
            return !OperatingSystem.IsWindows() && full.StartsWith("/private/", StringComparison.Ordinal)
                ? full["/private".Length..]
                : full;
        }

        private static string Truncate(string text, int maxLength) =>
            text.Length <= maxLength ? text : text[..maxLength] + "...";

        private static void TryKill(Process process)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (Win32Exception)
            {
            }
        }
    }
}
