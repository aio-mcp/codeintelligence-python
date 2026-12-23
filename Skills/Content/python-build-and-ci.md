# Python Build, Packaging, CI & Quality Gates

A reliable Python pipeline runs deterministic checks in a clear order and fails on actionable problems. Respect existing project tooling rather than adding redundant gates.

## Inspect the project first

Use `codeintelligence.python.project.inspect` and read `pyproject.toml`, lockfiles, CI workflow, `tox.ini`/`noxfile.py`, test and lint configs:
- Which package manager/environment (pip, uv, poetry, pdm) and lockfile are used?
- Which Python versions are supported and tested?
- What build backend produces wheels/sdists?
- Which scripts/commands run tests, lint, format and type checks?

## Typical verification order

1. **Set up Python and environment**: install supported Python version(s) and sync from lockfile (`uv sync --frozen`, `poetry install --frozen-lockfile`/CI options, or `pip install -r`).
2. **Syntax/format/lint**: Ruff check/format check (or configured linters).
3. **Type check**: mypy/pyright under project config.
4. **Tests**: pytest/unittest with coverage if configured; run unit/integration as appropriate.
5. **Build distribution**: `python -m build` (or `uv build`, `poetry build`) producing wheel/sdist.
6. **Install smoke test** (for packages): install built wheel into a clean environment and verify imports/CLI entry points.

CI should cache package manager caches keyed by lockfile hash, not virtualenvs or `__pycache__`. Pin action versions. Use a matrix for supported Python versions where practical.

## Packaging hygiene

- Ensure `pyproject.toml` build-system requires/backend match and package discovery includes intended packages/package data.
- Include `README`, `LICENSE` as configured; exclude tests/caches/build outputs from distributions where appropriate.
- Keep version sourced from one place or configured via build backend/CI tag; avoid drifting `__version__` manually.
- For libraries, prefer `src/` layout and verify wheel contains all modules and type markers (`py.typed`) if typed.

## Repository hygiene

Commit lockfiles for apps and libraries according to policy; ignore `.venv`, `__pycache__`, `*.pyc`, build/dist output, `.pytest_cache`, `.ruff_cache`, `.mypy_cache`. Use the same commands locally and in CI; document them in README/project scripts.

## Common mistakes

- CI runs tests but skips lint/type checks configured in the repo.
- Installing globally or relying on system Python packages.
- Building a wheel that omits package data or subpackages.
- Testing only under one Python version while metadata claims more.
- Mixing package managers/lockfiles.

## Validation

- CI runs install, lint/format check, type checks, tests and build for supported Python versions.
- Fresh environment install from lockfile succeeds reproducibly.
- Built wheel/sdist installs and exposes working imports/entry points.
- Local commands reproduce CI failures clearly.
