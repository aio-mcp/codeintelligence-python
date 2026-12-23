# Python Public API Design

A public Python API is a contract including runtime behaviour, type annotations and package exports. Keep it minimal, explicit and hard to misuse.

## Minimal exported surface

Export only what consumers need using explicit `__all__` and deliberate package modules. Everything exported becomes compatibility burden. Internals should stay private (`_helper`) and packages should avoid wildcard re-exports.

Avoid returning internal mutable objects directly; return copies, immutable views or documented read-only interfaces. Exposing an internal type in a public signature couples consumers to it.

## Make invalid states hard to construct

Prefer enums, dataclasses with validation/factories and typed structures over loosely related booleans and optional fields.

```python
class RetryKind(Enum):
    NONE = "none"
    FIXED = "fixed"
    EXPONENTIAL = "exponential"

@dataclass(frozen=True)
class RetryPolicy:
    kind: RetryKind = RetryKind.NONE
    max_attempts: int = 1
    base_delay: float = 0.2
```

Validate invariants in `__post_init__` or factory functions; do not allow impossible combinations silently.

## Arguments and options objects

Avoid long positional parameter lists and boolean flags. Use keyword-only arguments (`*, timeout: float = 5.0`) for clarity and frozen dataclasses/options for richer configuration. Keep required positional parameters obvious; avoid optional parameters that change return types.

## Typing contracts

- Annotate public functions, methods and attributes; use `Protocol` for structural contracts and `TypeAlias`/type aliases for reused shapes.
- Avoid `Any` in public signatures; use `object` for unvalidated input and narrow/validate with `TypeGuard`/schema parsing.
- Be consistent with `Optional`/`| None` based on supported Python version; use `from __future__ import annotations` when the project supports it.
- Check with mypy/pyright settings configured by the project; run type checks for public signatures.

## Async and exceptions

Document whether async functions propagate cancellation/timeouts and when exceptions are raised versus returned. Prefer custom exception classes with stable names and context; do not leak internal exceptions or secrets. Async context managers should clean up reliably on cancellation.

## Versioning and compatibility

Additive changes are safest. Changing parameter names (break keyword callers), return types, exceptions, defaults or removing exports can break consumers. Follow semantic versioning for packages:
- Use deprecation warnings and docs before removal.
- Add new parameters with defaults or new functions/overloads rather than changing old ones.
- Check public API compatibility with tests and package build/install checks.

## Documentation and tests

Write clear docstrings for public objects: purpose, parameters, returns, raised exceptions and side effects. Use doctest-free clear examples unless doctests are maintained. Test public usage from a consumer perspective including invalid input, optional arguments, error paths and typing assertions where useful.

## Validation

- Export list is minimal and every public symbol has a clear owner.
- Invalid inputs fail predictably and are covered by tests.
- Type checker passes for public API.
- Compatibility changes follow versioning and deprecation policy.
