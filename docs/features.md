---
layout: doc
title: Features
description: Python tokenisation, grammar, symbol search, full-symbol reads, precision edits and file handling provided by AIO Code Intelligence — Python.
permalink: /features/
---

# Features

AIO Code Intelligence — Python is installed once as a global AIO MCP plugin and implements the Code Intelligence SDK contracts to make existing Code Intelligence capabilities work on Python source files.

## Syntax and tokenisation

`PythonSyntaxContributor` registers Python lexical rules with the tokeniser:

- Keywords mapped to semantic `TokenKind` values including declarations, control flow, async/await, `match`/`case`, values and builtin type names (`int`, `str`, `list`, `dict`, `bytes`, `bool` and similar).
- Single and double-quoted strings, triple-quoted multiline strings (`"""` and `'''`) via custom readers, and prefixed raw/bytes/f-string forms (`r`, `b`, `f`, `u`, `rb`, `br`, `rf`, `fr` with case variants).
- `#` line comments (including shebang lines).

```json
{
  "capability_id": "codeintelligence.file.tokens",
  "arguments": { "path": "src/calculator.py", "limit": 50 }
}
```

## Declarative Python grammar

`PythonGrammarContributor` registers a declarative grammar compiled and executed by the Code Intelligence grammar engine. Node builders consult source offsets only to handle Python's indentation-based suite boundaries; no separate parser is shipped. Coverage includes:

- Decorators, classes and nested classes with qualified names.
- Functions and async functions, methods, `__init__` constructors, `__del__` destructors and `@property` properties.
- Parameters with annotations, defaults, `*args`, `**kwargs`, positional-only `/` and keyword-only `*` markers.
- Class fields, module-level constants and variables, and Python 3.12 `type` alias statements.
- Docstrings and implementation bodies included in symbol ranges for reads and replacements.

## Symbol search

`codeintelligence.symbol.search` supports wildcard queries, kind filters, path filters and pagination. Supported kinds include `class`, `function`, `method`, `constructor`, `destructor`, `property`, `field`, `variable`, `constant`, `type-alias` and `parameter`.

```json
{ "kind": "class" }
```

```json
{ "query": "compute*" }
```

```json
{ "kind": ["type-alias", "property", "field"] }
```

## Full-symbol reads

`codeintelligence.symbol.read` returns a complete declaration including its body/docstrings and directly preceding `#` comment block:

```json
{
  "capability_id": "codeintelligence.symbol.read",
  "arguments": {
    "path": "src/calculator.py",
    "name": "Calculator.compute"
  }
}
```

## Precision editing

`codeintelligence.code.edit` supports targeted Python edits without rewriting entire files:

| Operation | Description |
|---|---|
| `rename_symbol` | Renames a Python symbol and references across project files with dependency lookup. |
| `get_parameters` | Lists method/function parameters. |
| `add_parameter` | Appends a parameter declaration. |
| `rename_parameter` | Renames a parameter and its uses inside the function/method. |
| `edit_parameter` | Replaces one parameter declaration. |
| `delete_parameter` | Removes a parameter declaration. |
| `replace_function` / `replace_body` | Replaces a full function/method block or body, optionally including its preceding comment. |

## File extension handling

`PythonFileExtensionHandler` declares `.py`, `.pyi` and `.pyw` and the `python` language id to the Code Intelligence framework. Unsupported extensions return actionable `IFileExtensionHandler` guidance.

## Python engineering skills

The plugin contributes 22 individually discoverable skills to the AIO MCP skill registry covering architecture, design principles, typing, collections, errors/resources, async, concurrency, dependency management, testing, performance, memory, static analysis, quality, security, build/CI and technical debt. See [Python Engineering Skills]({{ '/skills/' | relative_url }}).

```json
{ "query": "slow python hot path profiling", "file_type": ".py" }
```

## Project inspection

`codeintelligence.python.project.inspect` reads Python project metadata:

- `pyproject.toml` (project metadata, PEP 621 dependencies/groups, scripts, build-system, tool configs), `setup.py`, `setup.cfg`, `Pipfile`, `requirements*.txt`.
- Dependencies/dev dependencies/dependency groups and scripts.
- `requires-python`/`.python-version`, build backend and package manager/lockfile detection (uv, poetry, pipenv, pdm, pip).
- Detected frameworks (Django, Flask, FastAPI, SQLAlchemy, Pydantic, etc.) and test frameworks (pytest, tox, nox, hypothesis, playwright and others).
- Linter/type-checker configs (ruff, mypy, pyright, flake8), test configs, `.editorconfig`, virtual environments and source layout.

```json
{
  "capability_id": "codeintelligence.python.project.inspect",
  "arguments": { "path": "pyproject.toml" }
}
```

## Structured diagnostics

`codeintelligence.python.diagnostics`:

- Syntax-checks `.py`/`.pyi`/`.pyw` files via the Python interpreter's `ast.parse` and returns structured syntax errors with file, line, column, category and remediation.
- Runs Ruff when available in the project virtual environment or `PATH` and parses Ruff JSON diagnostics (id, severity, message, category, file, line, column, suggested remediation).
- Supports severity filters, `max_diagnostics` pagination and clear failure codes such as `python_not_found`.

```json
{
  "capability_id": "codeintelligence.python.diagnostics",
  "arguments": { "path": "src", "severity": "error", "max_diagnostics": 100 }
}
```

## End-to-end validated

The integration test creates a multi-file Python project (test fixtures only), performs search/read/rename/parameter/replace operations through the real Code Intelligence capabilities, executes the edited project with `python3`, and asserts `Result=1764`.
