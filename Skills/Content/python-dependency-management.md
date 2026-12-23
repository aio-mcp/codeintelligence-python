# Python Packaging, Dependencies & Environments

Reproducible Python projects need deliberate packaging metadata, environments and dependency locking. Treat pyproject.toml and lockfiles as part of the application design.

## Inspect the project first

Use `codeintelligence.python.project.inspect` and read `pyproject.toml`, lockfiles, `requirements*.txt`, `.python-version`, CI config and scripts:
- Which package manager/build tool is used (pip, uv, poetry, pdm, hatch, flit, maturin)?
- Is there a `src/` or flat layout and which Python versions are supported?
- Are runtime, optional and dev/test dependencies separated?
- Are lockfiles committed and checked in CI?

## pyproject.toml as source of truth

Prefer `pyproject.toml` for build backend, project metadata, dependencies, optional-dependency groups, scripts/entry points and tool configuration. Keep package discovery accurate (`packages`/`include`), and declare `requires-python` to match tested versions. Avoid duplicating dependency lists across legacy setup.py/setup.cfg/requirements files unless needed for compatibility.

```toml
[build-system]
requires = ["hatchling"]
build-backend = "hatchling.build"

[project]
name = "demo"
version = "1.2.3"
requires-python = ">=3.10"
dependencies = ["httpx>=0.27", "pydantic>=2"]

[project.optional-dependencies]
dev = ["pytest>=8", "ruff>=0.6", "mypy>=1.10"]
```

## Environments and lockfiles

Use an isolated virtual environment (`.venv` created by `uv venv` or `python -m venv`) per project; never rely on globally installed packages in automation. Choose one package manager convention and stick to it:
- **uv**: `pyproject.toml` + `uv.lock`, `uv sync --frozen` in CI.
- **Poetry**: `pyproject.toml` + `poetry.lock`.
- **pip**: `requirements.txt`/`requirements-dev.txt` with pinned versions or constraints; consider `pip-tools` or uv pip compile for locking.
- **Pipenv/PDM**: align lockfile and commands.

Avoid mixing npm-style lockfile equivalents; multiple lockfiles drift and confuse CI. Do not commit virtual environments or `__pycache__`.

## Dependency hygiene

- Declare direct imports as dependencies; do not rely on transitive packages being present.
- Separate runtime dependencies from dev/test/lint/typing extras; guard dev-only imports.
- Bound major versions appropriately; pin locks for apps, use compatible ranges for libraries.
- Review dependency updates, security advisories and licence implications.

## Entry points and imports

Use `[project.scripts]` console scripts for CLIs. Keep import paths matching package layout; avoid relative imports crossing package boundaries. For applications, a composition root builds concrete dependencies from configuration.

## Common mistakes

- Code assumes Python 3.11 features while metadata says `>=3.9`.
- Installing packages globally in CI or relying on system Python packages.
- Runtime code importing a test/dev dependency.
- Publishing package missing `__init__.py`, package data or modules due to layout/build config.
- Editing the lockfile manually or ignoring lockfile/`pyproject` drift.

## Validation

- Clean environment install from lockfile and `pyproject.toml` succeeds.
- `requires-python`, classifiers and CI matrix match.
- Built wheel/sdist installs and imports in a fresh environment.
- Dependency groups separate runtime/dev/lint tools correctly and audit checks pass.
