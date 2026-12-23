---
layout: doc
title: Introduction
description: AIO Code Intelligence — Python adds Python syntax, grammar, symbol discovery, full-symbol reads and precision edits to AIO MCP.
permalink: /
---

# AIO Code Intelligence — Python

AIO Code Intelligence — Python is the Python language module for [AIO Code Intelligence](https://aio-mcp.github.io/code-intelligence/) and [AIO MCP](https://aio-mcp.github.io/core/). It plugs into Code Intelligence through the public `AioMcp.Plugins.CodeIntelligence.Sdk` contracts and adds Python language support for `.py`, `.pyi` and `.pyw` files.

## Install globally

```bash
dotnet tool install --global AIO.Core

aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence@1.1.0 --grant --trust
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Python@1.0.0 --grant --trust
```

No project-level package reference is needed. The plugins live in the global AIO MCP extensions directory and load automatically for every project. See [Installation]({{ '/install/' | relative_url }}) for version pinning, updates and verification.

## What it does

- **Python syntax rules** — keywords, builtin types, single/double/triple-quoted strings, raw/bytes/f-string prefixes and `#` line comments.
- **Declarative Python grammar** — SDK grammar rules and AST node builders for decorators, classes, nested classes, functions, async functions, methods, constructors, destructors, properties, typed/default/variadic parameters, class fields, module constants/variables and `type` aliases.
- **Symbol search** — finds Python declarations by wildcard, kind, path and name through `codeintelligence.symbol.search`.
- **Full-symbol reads** — returns complete declarations with body, docstrings and directly preceding `#` comments through `codeintelligence.symbol.read`.
- **Targeted context** — generic `codeintelligence.symbol.context` returns declarations, enclosing classes/functions, siblings and cross-file references.
- **Precision editing** — renames symbols across files, gets/adds/renames/edits/deletes parameters and replaces function bodies through `codeintelligence.code.edit`.
- **File extension handling** — declares `.py`, `.pyi` and `.pyw` to the Code Intelligence framework and returns actionable guidance for unsupported file types.
- **Python engineering skills** — 22 individually loadable skills for design, architecture, typing, testing, performance, diagnostics, security and maintenance served through the existing MCP skill registry.
- **Project and diagnostic tooling** — inspect pyproject.toml, requirements, lockfiles and tool configs, and obtain structured Python syntax/Ruff diagnostics.

## Quick start

After installing the plugins globally, start the MCP host in any Python project and search for classes:

```json
{
  "capability_id": "codeintelligence.symbol.search",
  "arguments": { "kind": "class" }
}
```

Read a method with its preceding comment:

```json
{
  "capability_id": "codeintelligence.symbol.read",
  "arguments": {
    "path": "src/calculator.py",
    "name": "Calculator.compute"
  }
}
```

Rename a symbol across the project:

```json
{
  "capability_id": "codeintelligence.code.edit",
  "arguments": {
    "operation": "rename_symbol",
    "path": "src/calculator.py",
    "name": "compute",
    "new_name": "compute_precision"
  }
}
```

## Documentation

- [Installation]({{ '/install/' | relative_url }}) — install from NuGet, configure dependencies and load local builds.
- [Features]({{ '/features/' | relative_url }}) — tokenisation, grammar, symbols, reads, edits, project inspection and diagnostics.
- [Python Engineering Skills]({{ '/skills/' | relative_url }}) — discover and load focused Python engineering skills through MCP.
- [Development & Testing]({{ '/development/' | relative_url }}) — build, test, local SDK/plugin workflows and GitHub Actions.
- [AIO Code Intelligence Documentation](https://aio-mcp.github.io/code-intelligence/) — the host plugin, SDK and language contributor guide.
- [AIO MCP Documentation](https://aio-mcp.github.io/core/) — the host platform, plugin loading and capabilities.
