using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AIO.Sdk;
using AIO.Sdk.Capabilities;

namespace AioMcp.Plugins.CodeIntelligence.Python.Capabilities
{
    /// <summary>
    /// Exposes Python project metadata needed by engineering skills: parsed pyproject.toml/build
    /// metadata, dependencies and dependency groups, scripts, Python version requirements, detected
    /// frameworks and test runners, lockfiles, linter/type-checker configs and virtual environments.
    /// </summary>
    public sealed class PythonProjectInspectCapability : ICapability
    {
        /// <summary>The stable capability identifier.</summary>
        public const string CapabilityId = "codeintelligence.python.project.inspect";

        private static readonly Regex RequirementNameRegex = new(
            @"^\s*([A-Za-z0-9][A-Za-z0-9._-]*)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly string[] IgnoredDirectories =
        [
            ".git", ".idea", ".vs", ".vscode", "node_modules", "__pycache__", ".venv", "venv", "env",
            ".tox", ".nox", ".pytest_cache", ".ruff_cache", ".mypy_cache", ".pytype", "build", "dist",
            "site-packages", ".eggs", "artifacts"
        ];

        private static readonly string[] TestFrameworks =
            ["pytest", "pytest-asyncio", "pytest-cov", "tox", "nox", "hypothesis", "playwright", "robotframework", "coverage"];

        private static readonly (string Package, string Label)[] FrameworkDetectors =
        [
            ("django", "django"), ("flask", "flask"), ("fastapi", "fastapi"), ("starlette", "starlette"),
            ("sqlalchemy", "sqlalchemy"), ("pydantic", "pydantic"), ("celery", "celery"),
            ("requests", "requests"), ("httpx", "httpx"), ("aiohttp", "aiohttp"), ("numpy", "numpy"),
            ("pandas", "pandas"), ("scipy", "scipy"), ("matplotlib", "matplotlib"),
            ("tensorflow", "tensorflow"), ("torch", "pytorch"), ("transformers", "transformers"),
            ("boto3", "boto3"), ("click", "click"), ("typer", "typer"), ("rich", "rich"),
            ("polars", "polars"), ("dask", "dask"), ("airflow", "airflow"), ("streamlit", "streamlit")
        ];

        private static readonly Dictionary<string, string> BackendManagers = new(StringComparer.OrdinalIgnoreCase)
        {
            ["poetry.core.masonry.api"] = "poetry",
            ["hatchling.build"] = "hatch",
            ["setuptools.build_meta"] = "pip",
            ["flit_core.buildapi"] = "flit",
            ["pdm.backend"] = "pdm",
            ["pdm.pep517.api"] = "pdm",
            ["uv_build"] = "uv",
            ["maturin"] = "maturin"
        };

        /// <summary>Describes the Python project inspection capability.</summary>
        public CapabilityDescriptor Describe() => new()
        {
            Id = CapabilityId,
            Name = "Inspect Python Project",
            Description =
                "Reads Python project metadata: pyproject.toml (project, build-system, tool configs), setup.py/setup.cfg/Pipfile/requirements files, " +
                "dependencies and dependency groups, scripts, requires-python, package manager/lockfiles, detected frameworks/test tools, " +
                "linter/type-checker configs, virtual environments and source layout.",
            Tags = ["file.read", "python", "pip", "uv", "pyproject", "project", "metadata", "diagnostics"],
            Categories = ["python", "software.python-engineering", "codeintelligence"],
            Inputs = ["project"],
            Outputs = ["metadata"],
            Permissions = [AioPermission.FileSystemRead],
            InputSchema = JsonNode.Parse(
                """
                {
                  "type": "object",
                  "properties": {
                    "path": {
                      "type": "string",
                      "description": "Optional project, pyproject.toml, directory or source file path relative to the project root. Defaults to the whole project."
                    }
                  },
                  "additionalProperties": false
                }
                """)
        };

        /// <summary>Inspects Python project metadata under the requested path.</summary>
        public Task<CapabilityResult> ExecuteAsync(CapabilityInvocation invocation, CancellationToken cancellationToken)
        {
            string? path;
            try
            {
                path = CapabilityArguments.GetOptionalString(invocation.Arguments, "path");
            }
            catch (ArgumentException ex)
            {
                return Task.FromResult(CapabilityResult.Fail(ex.Message, "invalid_arguments"));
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
                return Task.FromResult(CapabilityResult.Fail(ex.Message, "path_outside_project"));
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return Task.FromResult(CapabilityResult.Fail(ex.Message, "invalid_path"));
            }

            if (!File.Exists(targetPath) && !Directory.Exists(targetPath))
            {
                return Task.FromResult(CapabilityResult.Fail($"Path '{path}' was not found.", "file_not_found"));
            }

            try
            {
                var scanDirectory = File.Exists(targetPath) ? Path.GetDirectoryName(targetPath)! : targetPath;
                var scan = ScanPythonFiles(rootPath, scanDirectory, cancellationToken);
                var projects = BuildProjects(rootPath, scan, cancellationToken);
                var testProjects = new JsonArray();
                foreach (var project in projects)
                {
                    if (project["isTestProject"] is JsonValue testValue &&
                        testValue.TryGetValue<bool>(out var isTest) && isTest &&
                        project["path"] is JsonValue pathValue &&
                        pathValue.TryGetValue<string>(out var projectPath))
                    {
                        testProjects.Add(projectPath);
                    }
                }

                var payload = new JsonObject
                {
                    ["target"] = RelativePath(rootPath, targetPath),
                    ["projectCount"] = projects.Count,
                    ["projects"] = new JsonArray(projects.Select(project => (JsonNode?)project).ToArray()),
                    ["testProjects"] = testProjects,
                    ["testProjectCount"] = testProjects.Count,
                    ["analysis"] = scan.BuildAnalysis(projects)
                };
                return Task.FromResult(CapabilityResult.Ok(payload));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return Task.FromResult(CapabilityResult.Fail(
                    $"Could not inspect Python project metadata: {ex.Message}",
                    "project_inspection_failed"));
            }
        }

        private static List<JsonObject> BuildProjects(
            string rootPath,
            ProjectScan scan,
            CancellationToken cancellationToken)
        {
            var projects = new List<JsonObject>();
            foreach (var group in scan.ProjectGroups.OrderBy(item => item.Directory, StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                projects.Add(BuildProject(rootPath, group));
            }

            projects.Sort((left, right) => string.CompareOrdinal((string?)left["path"], (string?)right["path"]));
            return projects;
        }

        private static JsonObject BuildProject(string rootPath, ProjectGroup group)
        {
            var directory = group.Directory;
            JsonObject? pyproject = null;
            string? pyprojectError = null;
            if (group.Pyproject is not null)
            {
                try
                {
                    pyproject = TomlConfigReader.ParseFile(group.Pyproject);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
                {
                    pyprojectError = ex.Message;
                }
            }

            var projectTable = pyproject?["project"] as JsonObject;
            var toolTable = pyproject?["tool"] as JsonObject;
            var poetryTable = toolTable?["poetry"] as JsonObject;
            var buildSystem = pyproject?["build-system"] as JsonObject;

            var dependencies = new JsonObject();
            var optionalGroups = new JsonObject();
            AddRequirementArray(dependencies, projectTable?["dependencies"] as JsonArray);
            if (poetryTable?["dependencies"] is JsonObject poetryDeps)
            {
                AddDependencyTable(dependencies, poetryDeps, skipPython: true);
            }

            if (projectTable?["optional-dependencies"] is JsonObject optionalTable)
            {
                foreach (var (groupName, groupValue) in optionalTable)
                {
                    var groupObject = new JsonObject();
                    AddRequirementArray(groupObject, groupValue as JsonArray);
                    optionalGroups[groupName] = groupObject;
                }
            }

            if (pyproject?["dependency-groups"] is JsonObject dependencyGroupsTable)
            {
                foreach (var (groupName, groupValue) in dependencyGroupsTable)
                {
                    if (groupValue is JsonArray groupArray)
                    {
                        var groupObject = new JsonObject();
                        AddRequirementArray(groupObject, groupArray);
                        optionalGroups[groupName] = groupObject;
                    }
                }
            }

            if (poetryTable?["group"] is JsonObject poetryGroups)
            {
                foreach (var (groupName, groupNode) in poetryGroups)
                {
                    if (groupNode is JsonObject groupTable && groupTable["dependencies"] is JsonObject groupDeps)
                    {
                        var groupObject = new JsonObject();
                        AddDependencyTable(groupObject, groupDeps, skipPython: true);
                        optionalGroups[groupName] = groupObject;
                    }
                }
            }

            if (poetryTable?["dev-dependencies"] is JsonObject poetryDevDeps)
            {
                var groupObject = new JsonObject();
                AddDependencyTable(groupObject, poetryDevDeps, skipPython: true);
                optionalGroups["dev"] = groupObject;
            }

            var devDependencies = new JsonObject();
            foreach (var (groupName, groupNode) in optionalGroups)
            {
                if (groupNode is not JsonObject groupObject ||
                    !(groupName.Equals("dev", StringComparison.OrdinalIgnoreCase) ||
                      groupName.Equals("test", StringComparison.OrdinalIgnoreCase) ||
                      groupName.Equals("tests", StringComparison.OrdinalIgnoreCase) ||
                      groupName.Equals("testing", StringComparison.OrdinalIgnoreCase) ||
                      groupName.Equals("lint", StringComparison.OrdinalIgnoreCase) ||
                      groupName.Equals("typing", StringComparison.OrdinalIgnoreCase) ||
                      groupName.Equals("docs", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                foreach (var (dependencyName, constraint) in groupObject)
                {
                    devDependencies[dependencyName] = constraint?.DeepClone();
                }
            }

            var scripts = new JsonObject();
            CloneInto(projectTable?["scripts"] as JsonObject, scripts);
            CloneInto(poetryTable?["scripts"] as JsonObject, scripts);

            var dependencyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var source in new[] { dependencies, devDependencies })
            {
                foreach (var (name, _) in source)
                {
                    dependencyNames.Add(name);
                }
            }

            var testFrameworks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var framework in TestFrameworks)
            {
                var name = framework == "playwright" ? "playwright" : framework;
                if (dependencyNames.Contains(framework) ||
                    dependencyNames.Contains(name) ||
                    dependencyNames.Any(dep => dep.Equals(framework, StringComparison.OrdinalIgnoreCase)))
                {
                    testFrameworks.Add(framework);
                }
            }

            if (toolTable?["pytest"] is not null ||
                File.Exists(Path.Combine(directory, "pytest.ini")) ||
                File.Exists(Path.Combine(directory, "conftest.py")))
            {
                testFrameworks.Add("pytest");
            }

            if (File.Exists(Path.Combine(directory, "tox.ini")))
            {
                testFrameworks.Add("tox");
            }

            if (File.Exists(Path.Combine(directory, "noxfile.py")))
            {
                testFrameworks.Add("nox");
            }

            var frameworks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (package, label) in FrameworkDetectors)
            {
                if (dependencyNames.Contains(package))
                {
                    frameworks.Add(label);
                }
            }

            var lockFile = DetectLockFile(directory, group.Requirements);
            var backend = pyproject?["build-system"] is JsonObject buildTable
                ? GetString(buildTable, "build-backend")
                : null;
            var packageManager = packageManagerLabel(lockFile) ??
                                 (backend is not null && BackendManagers.TryGetValue(backend, out var manager) ? manager : null);
            var pythonVersionFile = Path.Combine(directory, ".python-version");
            var requiresPython = GetString(projectTable, "requires-python") ??
                                 GetString(poetryTable, "python") ??
                                 (File.Exists(pythonVersionFile) ? File.ReadLines(pythonVersionFile).FirstOrDefault()?.Trim() : null);

            var projectPath = group.Pyproject ??
                              group.SetupPy ??
                              group.SetupCfg ??
                              group.Pipfile ??
                              group.Requirements.FirstOrDefault() ??
                              Path.Combine(directory, "pyproject.toml");
            var projectName = GetString(projectTable, "name") ?? GetString(poetryTable, "name") ??
                              Path.GetFileName(directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var hasTestsDirectory = Directory.Exists(Path.Combine(directory, "tests")) ||
                                    Directory.Exists(Path.Combine(directory, "test"));
            var isTestProject = testFrameworks.Count > 0 ||
                                (hasTestsDirectory && projectName.Contains("test", StringComparison.OrdinalIgnoreCase));

            var toolConfig = new JsonObject();
            if (toolTable is not null)
            {
                foreach (var (key, value) in toolTable)
                {
                    if (!key.Equals("poetry", StringComparison.OrdinalIgnoreCase))
                    {
                        toolConfig[key] = value?.DeepClone();
                    }
                }
            }

            return new JsonObject
            {
                ["path"] = RelativePath(rootPath, projectPath),
                ["directory"] = RelativePath(rootPath, directory),
                ["name"] = projectName,
                ["version"] = GetString(projectTable, "version") ?? GetString(poetryTable, "version"),
                ["description"] = GetString(projectTable, "description") ?? GetString(poetryTable, "description"),
                ["pyproject"] = group.Pyproject is null ? null : RelativePath(rootPath, group.Pyproject),
                ["setupPy"] = group.SetupPy is null ? null : RelativePath(rootPath, group.SetupPy),
                ["setupCfg"] = group.SetupCfg is null ? null : RelativePath(rootPath, group.SetupCfg),
                ["pipfile"] = group.Pipfile is null ? null : RelativePath(rootPath, group.Pipfile),
                ["requirementsFiles"] = new JsonArray(group.Requirements
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .Select(path => (JsonNode?)RelativePath(rootPath, path))
                    .ToArray()),
                ["requiresPython"] = requiresPython,
                ["pythonVersionFile"] = File.Exists(pythonVersionFile) ? RelativePath(rootPath, pythonVersionFile) : null,
                ["packageManager"] = packageManager,
                ["lockfile"] = lockFile is null ? null : RelativePath(rootPath, lockFile),
                ["buildBackend"] = backend,
                ["buildRequires"] = CloneArray(buildSystem?["requires"] as JsonArray),
                ["dependencies"] = dependencies,
                ["optionalDependencies"] = optionalGroups,
                ["devDependencies"] = devDependencies,
                ["scripts"] = scripts,
                ["testFrameworks"] = ToJsonArray(testFrameworks),
                ["frameworks"] = ToJsonArray(frameworks),
                ["isTestProject"] = isTestProject,
                ["hasTestsDirectory"] = hasTestsDirectory,
                ["sourceLayout"] = Directory.Exists(Path.Combine(directory, "src")) ? "src" : "flat",
                ["toolConfig"] = toolConfig,
                ["pyprojectError"] = pyprojectError
            };
        }

        private static void AddRequirementArray(JsonObject destination, JsonArray? requirements)
        {
            if (requirements is null)
            {
                return;
            }

            foreach (var item in requirements)
            {
                if (item is JsonValue value && value.TryGetValue<string>(out var requirement))
                {
                    AddRequirement(destination, requirement);
                }
            }
        }

        private static void AddRequirement(JsonObject destination, string requirement)
        {
            var match = RequirementNameRegex.Match(requirement);
            if (!match.Success)
            {
                return;
            }

            var name = match.Groups[1].Value;
            var rest = requirement[name.Length..].Trim();
            if (rest.StartsWith("(", StringComparison.Ordinal) && rest.EndsWith(")", StringComparison.Ordinal))
            {
                rest = rest[1..^1].Trim();
            }

            destination[name] = rest.Length == 0 ? null : rest;
        }

        private static void AddDependencyTable(JsonObject destination, JsonObject table, bool skipPython)
        {
            foreach (var (name, value) in table)
            {
                if (skipPython && name.Equals("python", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (value is JsonValue versionValue && versionValue.TryGetValue<string>(out var version))
                {
                    destination[name] = version;
                }
                else if (value is JsonObject dependencyObject)
                {
                    destination[name] = dependencyObject["version"]?.DeepClone();
                }
            }
        }

        private static void CloneInto(JsonObject? source, JsonObject destination)
        {
            if (source is null)
            {
                return;
            }

            foreach (var (key, value) in source)
            {
                destination[key] = value?.DeepClone();
            }
        }

        private static JsonArray CloneArray(JsonArray? source)
        {
            return source is null ? new JsonArray() : (JsonArray)source.DeepClone();
        }

        private static JsonArray ToJsonArray(IEnumerable<string> values) =>
            new(values
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value, StringComparer.Ordinal)
                .Select(value => (JsonNode?)value)
                .ToArray());

        private static string? DetectLockFile(string directory, List<string> requirements)
        {
            foreach (var candidate in new[] { "uv.lock", "poetry.lock", "Pipfile.lock", "pdm.lock" })
            {
                var path = Path.Combine(directory, candidate);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return requirements.FirstOrDefault();
        }

        private static string? packageManagerLabel(string? lockFile)
        {
            if (lockFile is null)
            {
                return null;
            }

            return Path.GetFileName(lockFile) switch
            {
                "uv.lock" => "uv",
                "poetry.lock" => "poetry",
                "Pipfile.lock" => "pipenv",
                "pdm.lock" => "pdm",
                _ when lockFile.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) => "pip",
                _ => null
            };
        }

        private static string? GetString(JsonObject? source, string property)
        {
            return source?[property] is JsonValue value && value.TryGetValue<string>(out var text)
                ? text
                : null;
        }

        private static ProjectScan ScanPythonFiles(
            string rootPath,
            string scanDirectory,
            CancellationToken cancellationToken)
        {
            var scan = new ProjectScan();
            var stack = new Stack<string>();
            stack.Push(Path.GetFullPath(scanDirectory));
            var groups = new Dictionary<string, ProjectGroup>(StringComparer.OrdinalIgnoreCase);
            while (stack.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var current = stack.Pop();
                foreach (var file in SafeEnumerateFiles(current))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var fileName = Path.GetFileName(file);
                    var relative = RelativePath(rootPath, file);
                    switch (fileName)
                    {
                        case "pyproject.toml":
                            GetOrAddGroup(groups, current).Pyproject = Path.GetFullPath(file);
                            scan.PyprojectFiles.Add(relative);
                            break;
                        case "setup.py":
                            GetOrAddGroup(groups, current).SetupPy = Path.GetFullPath(file);
                            break;
                        case "setup.cfg":
                            GetOrAddGroup(groups, current).SetupCfg = Path.GetFullPath(file);
                            scan.LintConfigFiles.Add(relative);
                            break;
                        case "Pipfile":
                            GetOrAddGroup(groups, current).Pipfile = Path.GetFullPath(file);
                            break;
                        case "pytest.ini":
                        case "tox.ini":
                        case "noxfile.py":
                            scan.TestConfigFiles.Add(relative);
                            break;
                        case "ruff.toml":
                        case ".ruff.toml":
                        case "mypy.ini":
                        case ".mypy.ini":
                        case ".flake8":
                        case "pyrightconfig.json":
                            scan.LintConfigFiles.Add(relative);
                            break;
                        case ".editorconfig":
                            scan.EditorConfig ??= relative;
                            break;
                        case ".python-version":
                            scan.PythonVersionFiles.Add(relative);
                            break;
                        case "uv.lock":
                        case "poetry.lock":
                        case "Pipfile.lock":
                        case "pdm.lock":
                        case "environment.yml":
                            scan.LockFiles.Add(relative);
                            break;
                        default:
                            if (fileName.StartsWith("requirements", StringComparison.OrdinalIgnoreCase) &&
                                fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                            {
                                GetOrAddGroup(groups, current).Requirements.Add(Path.GetFullPath(file));
                                scan.RequirementsFiles.Add(relative);
                            }

                            break;
                    }
                }

                foreach (var child in SafeEnumerateDirectories(current))
                {
                    var name = Path.GetFileName(child);
                    if (IgnoredDirectories.Contains(name, StringComparer.OrdinalIgnoreCase))
                    {
                        if (name is ".venv" or "venv" or "env")
                        {
                            scan.VirtualEnvironments.Add(RelativePath(rootPath, child));
                        }

                        continue;
                    }

                    stack.Push(child);
                }
            }

            scan.ProjectGroups.AddRange(groups.Values);
            return scan;
        }

        private static ProjectGroup GetOrAddGroup(Dictionary<string, ProjectGroup> groups, string directory)
        {
            if (!groups.TryGetValue(directory, out var group))
            {
                group = new ProjectGroup(directory);
                groups[directory] = group;
            }

            return group;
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

        private static string RelativePath(string rootPath, string fullPath)
        {
            var normalizedRoot = NormalizePath(rootPath);
            var normalizedFull = NormalizePath(fullPath);
            var relative = Path.GetRelativePath(normalizedRoot, normalizedFull).Replace('\\', '/');
            return relative.StartsWith("..", StringComparison.Ordinal) ? normalizedFull : relative;
        }

        private static string NormalizePath(string path)
        {
            var full = Path.GetFullPath(path);
            return !OperatingSystem.IsWindows() && full.StartsWith("/private/", StringComparison.Ordinal)
                ? full["/private".Length..]
                : full;
        }

        private sealed class ProjectGroup
        {
            internal ProjectGroup(string directory)
            {
                Directory = directory;
            }

            internal string Directory { get; }
            internal string? Pyproject { get; set; }
            internal string? SetupPy { get; set; }
            internal string? SetupCfg { get; set; }
            internal string? Pipfile { get; set; }
            internal List<string> Requirements { get; } = [];
        }

        private sealed class ProjectScan
        {
            internal List<ProjectGroup> ProjectGroups { get; } = [];
            internal List<string> PyprojectFiles { get; } = [];
            internal List<string> RequirementsFiles { get; } = [];
            internal List<string> LockFiles { get; } = [];
            internal List<string> TestConfigFiles { get; } = [];
            internal List<string> LintConfigFiles { get; } = [];
            internal List<string> PythonVersionFiles { get; } = [];
            internal List<string> VirtualEnvironments { get; } = [];
            internal string? EditorConfig { get; set; }

            internal JsonObject BuildAnalysis(List<JsonObject> projects)
            {
                return new JsonObject
                {
                    ["isMonorepo"] = projects.Count > 1,
                    ["editorConfig"] = EditorConfig,
                    ["pyprojectFiles"] = ToArray(PyprojectFiles),
                    ["requirementsFiles"] = ToArray(RequirementsFiles),
                    ["lockfiles"] = ToArray(LockFiles),
                    ["testConfigFiles"] = ToArray(TestConfigFiles),
                    ["lintConfigFiles"] = ToArray(LintConfigFiles),
                    ["pythonVersionFiles"] = ToArray(PythonVersionFiles),
                    ["virtualEnvironments"] = ToArray(VirtualEnvironments),
                    ["configuredTools"] = ToArray(projects
                        .SelectMany(project => (project["toolConfig"] as JsonObject)?.Select(pair => pair.Key) ?? []))
                };
            }

            private static JsonArray ToArray(IEnumerable<string> values) =>
                new(values
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .Select(value => (JsonNode?)value)
                    .ToArray());
        }
    }
}
