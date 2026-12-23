---
layout: doc
title: Development & Testing
description: Build and test AIO Code Intelligence — Python, load local builds, run the end-to-end Python test and understand the GitHub workflows.
permalink: /development/
---

# Development & Testing

## Build and test

```bash
dotnet restore CodeIntelligence.Python.slnx
dotnet build CodeIntelligence.Python.slnx
dotnet test CodeIntelligence.Python.slnx
```

Tests cover syntax/file handler contributions, skill registration/content, project inspection, Python/Ruff diagnostics, symbol search/read capabilities, precision edits and an end-to-end scenario that executes the edited Python project with `python3`. Python files are only created as test fixtures.

Run the end-to-end test with logs:

```bash
dotnet test CodeIntelligence.Python.slnx \
  --filter "FullyQualifiedName~PythonEndToEndTests" \
  --logger "console;verbosity=detailed"
```

By default the plugin references the published NuGet packages `AioMcp.Plugins.CodeIntelligence.Sdk` `1.1.0` and `AIO.Sdk` `0.0.6`. When the sibling `../codeintelligence` repository is present, tests reference the local Code Intelligence plugin automatically; force local SDK references with:

```bash
dotnet test CodeIntelligence.Python.slnx -p:UseLocalCodeIntelligenceSdk=true
```

Python 3 must be on `PATH` (`python3` on Unix, `python` on Windows) for diagnostics and the end-to-end test.

## Global plugin install

```bash
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Python@1.0.0 --grant --trust
```

Verify with `get_platform_status` or inspect `~/.aiomcp/logs/aio.log`.

## Local plugin loading

```bash
dotnet build CodeIntelligence.Python.slnx

CODE_INTELLIGENCE_LOCAL_PLUGINS="../codeintelligence-python" \
aio-mcp --plugin ../codeintelligence/modules/AioPlugin/Source --project ./sample-project
```

Or configure `plugins["aio.code-intelligence"].settings.languagePlugins` in `aio.config`.

## Repository layout

| Path | Purpose |
|---|---|
| `Plugins/PythonPlugin.cs` | Global AIO MCP plugin entry point (`aio.code-intelligence.python`) registering skills, category and capabilities. |
| `aio.plugin.json` | Global plugin manifest installed with `aio-mcp install`. |
| `Syntax/` | Python keyword/string/comment contributor and `.py`/`.pyi`/`.pyw` file handler. |
| `Grammar/` | Declarative Python grammar rules and indentation-aware AST node builders. |
| `Capabilities/` | Python project inspection (TOML/requirements/config parsing) and diagnostics capabilities. |
| `Skills/` | Skill metadata catalog and embedded Markdown guidance for 22 Python engineering skills. |
| `tests/` | xUnit unit, capability, tooling and end-to-end tests; Python files are fixtures only. |
| `docs/` | Jekyll documentation site published to GitHub Pages. |

## GitHub workflows

- **CI** (`.github/workflows/ci.yml`) restores, builds, tests and packs `CodeIntelligence.Python.slnx` in Release with .NET 10 and Python 3.12.
- **Deploy Documentation** (`.github/workflows/pages.yml`) builds the Jekyll site from `docs/` and deploys to GitHub Pages.
- **Publish NuGet Packages** (`.github/workflows/publish-nuget.yml`) runs on GitHub release creation, derives the version from the tag, syncs `aio.plugin.json`, builds/packs in Release, obtains a NuGet API key through trusted publishing and pushes the package.

## Publishing a release

1. Configure NuGet trusted publishing for `AioMcp.Plugins.CodeIntelligence.Python` at `aio-mcp/codeintelligence-python`.
2. Add repository secret `NUGET_USER` with the NuGet username of the policy creator.
3. Push `main`, create a GitHub release with a semantic tag such as `v1.0.0`; the publish workflow packs and pushes the package.
