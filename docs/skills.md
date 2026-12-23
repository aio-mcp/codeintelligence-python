---
layout: doc
title: Python Engineering Skills
description: Practical Python engineering skills served through AIO MCP for refactoring, testing, diagnostics, performance, security and architecture decisions.
permalink: /skills/
---

# Python Engineering Skills

AIO Code Intelligence — Python contributes 22 focused engineering skills through the AIO MCP skill registry. Each skill is retrieved individually with `search_skills` and `load_skill`.

Skills combine practical criteria, Python-specific pitfalls, workflows for investigating code and validation checklists.

## Available skills

| Skill ID | Focus |
|---|---|
| `python-engineering` | Entry playbook and task routing across Python skills |
| `python-solid` | SRP, OCP, LSP, ISP, DIP with practical Python applications |
| `python-dry` | Genuine knowledge duplication vs coincidental similarity, abstraction trade-offs |
| `python-kiss` | Readable control flow, simpler abstractions, avoiding overengineering |
| `python-yagni` | Avoiding speculative features, frameworks and unnecessary extensibility |
| `python-architecture` | Separation of concerns, layering, Clean/Hexagonal trade-offs, boundaries |
| `python-project-structure` | src layout, packages, modules, public exports, tests and metadata |
| `python-api-design` | Minimal public APIs, keyword-only args, typing contracts, versioning |
| `python-language-and-types` | Modern typing, dataclasses, Protocols, Enums, match, version-aware syntax |
| `python-collections-and-iterators` | Choosing built-in collections, avoiding quadratic work, generators/iterators |
| `python-errors-and-resources` | Exception design, exception chaining, context managers and cleanup |
| `python-async` | asyncio all the way, TaskGroup/gather, timeouts, cancellation |
| `python-concurrency` | Threads vs processes vs asyncio, GIL, locks, queues and shutdown |
| `python-dependency-management` | pyproject, venv, pip/uv/poetry/pdm, lockfiles and dependency groups |
| `python-testing` | pytest/unittest, fixtures, parametrisation, isolation, async/errors |
| `python-performance` | Profiling (cProfile/py-spy), hot paths, measured optimisation |
| `python-memory-management` | Reference cycles, leaks, streaming/generators, tracemalloc, weakref |
| `python-static-analysis` | Python syntax, Ruff, mypy/pyright, formatting and suppressions |
| `python-code-quality` | Code smells, complexity, naming and refactoring priorities |
| `python-security` | Validation, injection, eval/exec, pickle/YAML, secrets, crypto, deps |
| `python-build-and-ci` | Environment sync, quality gates, package builds and CI hygiene |
| `python-technical-debt` | Prioritisation, incremental refactoring, typing adoption, deprecations |

## Discover and load

```json
{
  "name": "search_skills",
  "arguments": {
    "query": "refactor python class responsibilities solid",
    "file_type": ".py",
    "limit": 5
  }
}
```

```json
{
  "name": "load_skill",
  "arguments": { "skill_id": "python-solid" }
}
```

## Task routing examples

| Task | Relevant skills |
|---|---|
| Refactor a Python class | `python-solid`, `python-kiss`, `python-dry`, `python-code-quality` |
| Investigate slow execution/memory | `python-performance`, `python-memory-management`, `python-collections-and-iterators` |
| Fix syntax, Ruff or typing issues | `python-static-analysis`, `python-language-and-types` |
| Add tests | `python-testing`, `python-errors-and-resources` |
| Improve async code | `python-async`, `python-concurrency` |
| Review security | `python-security`, `python-errors-and-resources` |
| Prepare a release | `python-build-and-ci`, `python-dependency-management`, `python-static-analysis` |
| Review architecture/packaging | `python-architecture`, `python-project-structure`, `python-api-design` |

## Skills paired with Python tooling

- `codeintelligence.python.project.inspect` — pyproject metadata, dependencies, scripts, lockfiles, tools, frameworks and environments.
- `codeintelligence.python.diagnostics` — structured Python syntax and Ruff diagnostics.
- `codeintelligence.symbol.context` — declaration, enclosing containers, siblings and cross-file references.

All skills are trusted when installed with `--trust` and served through the standard AIO MCP skill registry.
