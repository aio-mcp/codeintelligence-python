# Python Technical Debt & Refactoring Strategy

Technical debt is a trade-off, not a moral failure. Distinguish deliberate, documented shortcuts from accidental complexity, and pay debt down where it causes risk or slows work.

## Make debt visible and prioritised

For each item record:
- Where it is and what makes it risky or costly.
- Impact on correctness, security, performance or delivery speed.
- Blast radius and test coverage.
- A small next step that improves the situation.

Prioritise by risk and change frequency, not aesthetics. A messy module nobody touches is lower priority than a fragile billing path changing weekly.

## Incremental refactoring

1. Establish a safety net: characterisation/regression tests plus syntax/lint/type checks.
2. Make the smallest behaviour-preserving change.
3. Run tests, lint and type checks after each step.
4. Keep compatibility for external consumers and cross-package imports.
5. Remove obsolete code paths only after references are confirmed gone.

Use code intelligence (`symbol.search`, `symbol.read`, `symbol.context`) to inspect declarations and references before moving or renaming. Avoid giant rewrite branches that diverge from ongoing work.

## Modernising Python and typing adoption

A practical migration:
- Add tests around module boundaries before refactoring.
- Introduce type annotations at boundaries first, then internals; avoid `Any` replacing one problem with another.
- Enable mypy/pyright incrementally (per-module overrides or staged strictness) rather than abandoning checks globally.
- Replace legacy idioms gradually: `os.path`→`pathlib`, `.format`/`%`→f-strings where project style allows, bare excepts→specific exceptions.
- Keep runtime behaviour unchanged while converting; run under all supported Python versions.

## Suppression and Any debt

Track broad `Any`, `# type: ignore`, `# noqa` and `except Exception` usages. Replace gradually with precise types, validation and narrow suppressions that include error codes/reasons. Do not leave stale ignores after fixes.

## Deprecating APIs safely

- Emit `DeprecationWarning` with migration guidance and document removal timeline.
- Keep compatibility shims until the deprecation window ends.
- Prefer additive new functions/parameters before changing signatures.
- Update docs, examples and tests together with deprecation.
- For published packages follow semantic versioning; breaking changes belong in a major release.

## Documenting intentional compromises

Document non-obvious workarounds with context: the constraint forcing the choice, accepted risk and conditions to revisit. Do not keep misleading comments. Link issues for deferred work when the team does.

## Common mistakes

- Large rewrites that break behaviour and stall feature work.
- Refactoring without tests and relying on type hints for runtime safety.
- Blindly deleting public exports without checking consumers.
- Adding new features while migrating everything at once.
- Chasing metrics/style debt instead of risk and comprehension.

## Validation

- Each incremental change keeps tests, lint and type checks green.
- Compatibility is verified for public/exported APIs.
- Debt items have scope, risk and next action; suppressions are reduced or justified.
- Migration steps are reproducible and CI/build tooling remains working.
