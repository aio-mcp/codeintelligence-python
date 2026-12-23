<div align="center">

<img src="docs/assets/images/logo.svg" width="400" alt="AIO Code Intelligence — Python" />

### Python language support for AIO Code Intelligence

[![Build](https://github.com/aio-mcp/codeintelligence-python/actions/workflows/ci.yml/badge.svg)](https://github.com/aio-mcp/codeintelligence-python/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/AioMcp.Plugins.CodeIntelligence.Python?label=AioMcp.Plugins.CodeIntelligence.Python&logo=nuget&color=004880)](https://www.nuget.org/packages/AioMcp.Plugins.CodeIntelligence.Python)
[![Docs](https://img.shields.io/badge/docs-aio--mcp.github.io%2Fcodeintelligence--python-0f766e?logo=readthedocs&logoColor=white)](https://aio-mcp.github.io/codeintelligence-python/)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)

[Documentation](https://aio-mcp.github.io/codeintelligence-python/) · [Installation](https://aio-mcp.github.io/codeintelligence-python/install/) · [Features](https://aio-mcp.github.io/codeintelligence-python/features/) · [Development](https://aio-mcp.github.io/codeintelligence-python/development/) · [Code Intelligence](https://aio-mcp.github.io/code-intelligence/)

</div>

---

AIO Code Intelligence — Python is the Python language module for the [AIO Code Intelligence](https://aio-mcp.github.io/code-intelligence/) plugin. It implements the public `AioMcp.Plugins.CodeIntelligence.Sdk` contracts and plugs into the existing Code Intelligence tokeniser, declarative grammar engine, symbol capabilities and edit engine — it does not ship a separate parser:

- `ISyntaxContributor` — registers Python keywords, builtin type names, string/triple-quoted/prefixed string forms and `#` comments.
- `IGrammarContributor` — registers a declarative Python grammar using SDK combinators that produces AST nodes with semantic `AstNodeType` values for the Code Intelligence grammar engine.
- `IFileExtensionHandler` — declares `.py`, `.pyi` and `.pyw` support to the Code Intelligence framework.

## Install globally

The Python module is a global AIO MCP plugin. Install it once and use it from every Python project — no project-level package reference is required:

```bash
dotnet tool install --global AIO.Core

aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence@1.2.0 --grant --trust
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Python@1.0.0 --grant --trust
```

`aio-mcp` downloads the NuGet packages, resolves dependencies and installs the plugins into the global `~/.aiomcp/extensions/` directory. The Python plugin declares a dependency on `aio.code-intelligence`, so both are installed globally once. See the [installation guide](https://aio-mcp.github.io/codeintelligence-python/install/) for details.

## Features

- **Python syntax rules** — keywords, builtin type keywords, single/double/triple-quoted strings, raw/bytes/f-string prefixes and `#` line comments.
- **Declarative Python grammar** — decorators, classes, nested classes, functions, async functions, methods, constructors (`__init__`), destructors (`__del__`), properties, typed/default/variadic parameters, class fields, module constants/variables and `type` alias statements parsed by the Code Intelligence grammar engine.
- **`codeintelligence.symbol.search`** — wildcard/kind/path searches for Python declarations and parameters with qualified names and source positions.
- **`codeintelligence.symbol.read`** — returns complete Python declarations including body, docstrings and directly preceding `#` comment blocks.
- **`codeintelligence.symbol.context`** — declaration, enclosing declarations, siblings and cross-file identifier references.
- **`codeintelligence.code.edit`** — rename symbols with project dependency lookup, get/add/rename/edit/delete parameters, and replace full declarations/bodies with or without comments.
- **Python project inspection** — `codeintelligence.python.project.inspect` reads pyproject.toml, setup.py/setup.cfg, Pipfile, requirements files, lockfiles and tool configs; reports dependencies/groups, scripts, requires-python, build backend, frameworks, test frameworks, linters/type-checkers and virtualenvs.
- **Structured diagnostics** — `codeintelligence.python.diagnostics` syntax-checks files with the Python interpreter's AST parser and optionally parses Ruff JSON diagnostics with id, severity, category, file, line, column, origin and suggested remediation.
- **Python engineering skills** — 22 focused, individually loadable skills covering SOLID, DRY, KISS, YAGNI, architecture, project structure, API design, typing, collections/iterators, errors/resources, async, concurrency, dependency management, testing, performance, memory, static analysis, code quality, security, build/CI and technical debt.
- **File handling** — supports `.py`, `.pyi` and `.pyw`, with actionable guidance for unsupported extensions.
- **End-to-end tested** — the integration test creates a multi-file Python project, performs search/read/edit operations through Code Intelligence capabilities, then executes the edited project with `python3` and asserts its output.

## Build and test

```bash
dotnet build CodeIntelligence.Python.slnx
dotnet test CodeIntelligence.Python.slnx
```

Run the complex end-to-end test with visible logs:

```bash
dotnet test CodeIntelligence.Python.slnx \
  --filter "FullyQualifiedName~PythonEndToEndTests" \
  --logger "console;verbosity=detailed"
```

The project references the published NuGet package `AioMcp.Plugins.CodeIntelligence.Sdk` `1.1.0` and `AIO.Sdk` `0.0.6` by default. When the sibling `../codeintelligence` repository is present, tests use its local plugin project automatically; to use the local SDK explicitly:

```bash
dotnet test CodeIntelligence.Python.slnx -p:UseLocalCodeIntelligenceSdk=true
```

The end-to-end test and diagnostics require Python 3 on `PATH` (`python3` on Unix, `python` on Windows). Python source files are only created as test fixtures.

## Load locally in Code Intelligence

Code Intelligence can load local language plugins by assembly DLL, build-output directory, `.csproj` or project directory without installing or publishing anything to NuGet. Point either `CODE_INTELLIGENCE_LOCAL_PLUGINS` or `aio.config` settings at this repository:

```bash
CODE_INTELLIGENCE_LOCAL_PLUGINS="../codeintelligence-python" \
aio-mcp --plugin ../codeintelligence/modules/AioPlugin/Source --project ./sample-project
```

```json
{
  "plugins": {
    "aio.code-intelligence": {
      "settings": {
        "languagePlugins": ["../codeintelligence-python"]
      }
    }
  }
}
```

## Documentation

- [Introduction](https://aio-mcp.github.io/codeintelligence-python/) — overview and quick start.
- [Installation](https://aio-mcp.github.io/codeintelligence-python/install/) — NuGet install and local loading.
- [Features](https://aio-mcp.github.io/codeintelligence-python/features/) — tokenisation, grammar, symbols, reads, edits, project inspection and diagnostics.
- [Python Engineering Skills](https://aio-mcp.github.io/codeintelligence-python/skills/) — the 22 skills and how to discover/load them through MCP.
- [Development & Testing](https://aio-mcp.github.io/codeintelligence-python/development/) — build, tests, local workflows and releases.
- [AIO Code Intelligence](https://aio-mcp.github.io/code-intelligence/) — the host plugin and SDK documentation.

## GitHub workflows

- `.github/workflows/ci.yml` — restores, builds, tests and packs the solution in Release.
- `.github/workflows/pages.yml` — builds the Jekyll docs from `docs/` and deploys to GitHub Pages.
- `.github/workflows/publish-nuget.yml` — runs on GitHub releases, derives the version from the tag, packs and publishes the NuGet package using trusted publishing. Add the `NUGET_USER` repository secret before creating a release.
