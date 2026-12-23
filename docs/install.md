---
layout: doc
title: Installation
description: Install the Python language plugin globally for AIO Code Intelligence with aio-mcp and use it from any project.
permalink: /install/
---

# Installation

AIO Code Intelligence — Python is a global [AIO MCP](https://aio-mcp.github.io/core/) plugin for [AIO Code Intelligence](https://aio-mcp.github.io/code-intelligence/). Install it once and use it from every Python project.

It is distributed on NuGet as `AioMcp.Plugins.CodeIntelligence.Python` and targets .NET 10.

## 1. Install the AIO MCP CLI

```bash
dotnet tool install --global AIO.Core
```

Update an existing installation with `dotnet tool update --global AIO.Core`.

## 2. Install the plugins globally

```bash
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence@1.2.0 --grant --trust
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Python@1.0.0 --grant --trust
```

`aio-mcp` downloads the packages, resolves dependencies and installs the plugin payloads under `~/.aiomcp/extensions/`. No project-level `PackageReference` or helper script is required.

| Installed plugin | Purpose |
|---|---|
| `aio.code-intelligence` | Tokenisation, grammar AST, symbol search/read/context and precision edit capabilities. |
| `aio.code-intelligence.python` | Python syntax rules, declarative Python grammar, semantic symbols and `.py`/`.pyi`/`.pyw` file handling. |

`--grant` grants the plugins their declared permissions (`FileSystemRead` and `FileSystemWrite` for Code Intelligence; `FileSystemRead` and `ProcessExecution` for the Python plugin so diagnostics can run Python/Ruff). `--trust` marks the plugins and their skills as trusted.

To install latest published versions:

```bash
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence --grant --trust
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Python --grant --trust
```

## Verify it works

Start the MCP host normally for any Python project and search classes:

```json
{
  "capability_id": "codeintelligence.symbol.search",
  "arguments": { "kind": "class" }
}
```

Read a Python method including its preceding comment:

```json
{
  "capability_id": "codeintelligence.symbol.read",
  "arguments": {
    "path": "src/calculator.py",
    "name": "Calculator.compute"
  }
}
```

Check installed plugin status with `get_platform_status` or inspect diagnostics in `~/.aiomcp/logs/aio.log`.

## Requirements

| Requirement | Version |
|---|---|
| .NET SDK / runtime | .NET 10 |
| AIO MCP CLI | `aio-mcp` (`AIO.Core`) with NuGet plugin source support |
| AIO Code Intelligence plugin | `aio.code-intelligence` `1.2.0` or later |
| Python interpreter (for diagnostics and end-to-end tests) | Python 3 on `PATH` (`python3` / `python`) |
| Ruff (optional diagnostics) | `ruff` in the project virtualenv or `PATH` |
| Supported file extensions | `.py`, `.pyi`, `.pyw` |

For contributor workflows that load an unpacked local build without installing globally, see [Development & Testing]({{ '/development/' | relative_url }}).
