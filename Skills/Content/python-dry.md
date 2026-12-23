# DRY in Python

DRY is about duplicated knowledge, not identical-looking text. Two fragments that look similar but change for different reasons are coincidental duplication; merging them creates fragile coupling.

## Distinguish knowledge from coincidence

Ask whether both fragments encode the same rule:
- If they change together for the same reason, extract a shared function or module.
- If they only look alike today (for example validation for two unrelated entities), leave them separate.
- If a third variation appears along the same axis, introduce a parameterised helper or shared abstraction then.

## Prefer small cohesive helpers

Extract only when the helper has a meaningful name describing the shared knowledge.

```python
def is_retryable_status(status: int) -> bool:
    return status == 429 or 500 <= status < 600
```

Avoid `utils.py` grab-bags of unrelated helpers. Place shared logic near the concept it belongs to. Do not extract `handle(item, flag=True, other_flag=False)` helpers that obscure call-site intent.

## Decorators, mixins and context managers

Python offers concise reuse mechanisms, but each has costs:
- Use decorators for consistent cross-cutting concerns (retry, timing, registration) when they keep signatures clear and preserve metadata with `functools.wraps`.
- Avoid metaclass or descriptor magic to remove a few repeated lines; explicit functions are easier to debug and type-check.
- Use context managers for shared setup/cleanup, not for unrelated business logic.

## Sharing across packages

Some duplication between packages preserves independent evolution. Extract a shared package only when packages share a stable domain model and versioning is managed deliberately. Avoid a `common` package every module imports that becomes a dumping ground.

## Configuration reuse

Centralise configuration when there is one source of truth:
- Keep shared tool settings in `pyproject.toml` and extend deliberately.
- Avoid copying the same dependency lists into multiple environments; use dependency groups or bases when supported by the project's tooling.
- Do not generate code to eliminate small repeated declarations unless generated output remains readable and maintainable.

## Common mistakes

- Merging coincidence into a generic helper that later forks via booleans.
- Overusing inheritance or mixins to share a few lines.
- Sharing internal utilities across packages without compatibility planning.
- Copying pyproject/tool configs that drift silently.

## Validation

- The extracted abstraction has at least two real callers with the same reason to change.
- Call sites are easier to read after extraction.
- Behaviour is unchanged and tests cover each caller.
- Shared package/config changes are verified across affected packages.
