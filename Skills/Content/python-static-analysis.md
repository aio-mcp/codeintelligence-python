# Python Static Analysis, Typing & Formatting

Static checks catch defects early and communicate conventions. Read diagnostics carefully, fix root causes and keep suppressions narrow and justified.

## Interpreter syntax checks first

Run the project's Python version (`python3 -m compileall` or import/parse) and `codeintelligence.python.diagnostics` for structured syntax diagnostics. Fix indentation, syntax and encoding errors at the reported file/line/column. Ensure tests run under supported Python versions.

## Ruff and lint rules

Use the repository's Ruff configuration (`pyproject.toml` `[tool.ruff]` or `ruff.toml`). Common rule families:
- `E`/`W` pycodestyle style, `F` pyflakes defects (unused imports/variables, undefined names)
- `I` import sorting, `UP` pyupgrade, `B` bugbear, `SIM` simplification
- `S` bandit security, `ANN` annotations, `D` docstrings, `RUF` Ruff-specific
- `PL` pylint, `PT` pytest style, `PTH` pathlib, `ARG` unused args

Fix defect rules rather than suppressing them. Use `# noqa: CODE -- reason` on the specific line and code; remove stale noqa directives. Avoid file-wide ignores and wildcard exclusions that hide new issues.

## Typing: mypy / pyright

Use the configured type checker. Start projects with `disallow_untyped_defs`/strictness appropriate to age; adopt incrementally on existing code. Common fixes:
- Replace `Any` with `object` plus narrowing or real types.
- Annotate empty containers (`items: list[Item] = []`).
- Use `Optional`/`| None` consistently and check before attribute access.
- Fix variance, Protocol and overload signatures rather than using `type: ignore`.
- Use `# type: ignore[code]` only with a short justification when a third-party gap is unavoidable.

## Formatting

Use the repository's formatter (Black, Ruff format, isort or existing config). Do not introduce a second formatter. Format only touched files or follow repository practice; never mix broad formatting churn with behaviour changes. Keep line lengths/import order aligned with configured tooling.

## Managing warning/ignore debt

Track `# noqa`, `# type: ignore` and `# pyright: ignore` usages as debt. Narrow suppressions with error codes and rationale; remove them when underlying issues are fixed. Avoid weakening tsconfig-equivalent settings (Ruff/mypy config) globally to silence one file.

## Common mistakes

- Adding `# type: ignore` without an error code or reason.
- Disabling whole rule families across the repository.
- Casting through `Any` to silence type errors.
- Editing generated/vendor files instead of fixing source or config.
- Running a different formatter than CI.

## Validation

- `python` syntax parse, Ruff and type checker pass for changed code.
- No new suppressions without a concrete justification and code.
- Config changes are reviewed and documented.
- Formatting matches the repository; generated files handled per convention.
