# Python Project Structure & Organisation

Organise Python code for navigation, ownership and clear dependency boundaries. Let project size decide how much structure is justified.

## Small projects

A single package with a purposeful layout is usually best:

```text
src/
  demo_app/
    __init__.py
    domain.py          # pure types and rules
    services.py        # orchestration and adapters
    cli.py             # entry point
tests/
pyproject.toml
```

Avoid deep folder hierarchies and one-class modules for small projects. Prefer feature modules when features are cohesive and owned independently.

## Growing projects

Feature-oriented packages keep related code discoverable:

```text
src/
  orders/
    models.py
    service.py
    repository.py
    api.py
  billing/
  shared/
```

`shared/` should hold genuinely reusable primitives, not leftovers. Keep module names meaningful (`utils.py` and `helpers.py` become dumping grounds quickly).

## src layout vs flat layout

The `src/` layout (`src/package_name/`) prevents accidentally importing the repository folder instead of the installed package and works well for distributable packages. Flat layout is fine for applications and small projects. Choose what the project already uses; do not mix layouts without a migration reason.

## Packages and public surface

- Use `__init__.py` for minimal package setup or deliberate public exports, not to re-export every internal module.
- Use explicit `__all__` where it clarifies public API.
- Mark internals with a leading underscore and avoid importing private modules from other packages.
- For published packages, declare entry points and package data in `pyproject.toml` rather than relying on source checkout behaviour.

## Tests and fixtures

- Common choices are package-local `tests/` or top-level `tests/`; match project conventions.
- Split unit tests by domain/feature and keep integration/e2e tests clearly separated when they need external services.
- Keep fixtures in `conftest.py` scoped to the tests that use them; avoid global mutable fixtures.
- Do not place test helpers in production modules.

## Naming and file conventions

- `snake_case` modules and functions, `PascalCase` classes, `UPPER_CASE` module constants, leading underscore for private names.
- One primary concept per module; avoid vague names such as `misc.py`, `common.py` or `do_stuff.py`.
- Keep test file names aligned with modules under test (`test_orders.py`).

## Tooling and packaging metadata

Keep `pyproject.toml` as the single source for build backend, dependencies, package discovery, scripts and tool configuration where supported. Avoid duplicating configuration across setup.cfg, pytest.ini and setup.py unless existing tooling requires it. Use `codeintelligence.python.project.inspect` to check actual metadata before reorganising.

## Validation

- New files live where similar code already lives unless there is a clear ownership reason.
- Imports respect intended dependency direction with no accidental cycles.
- `python -m pytest`, lint/type checks and package build/install work after moves.
- Public package exports and entry points remain accurate.
