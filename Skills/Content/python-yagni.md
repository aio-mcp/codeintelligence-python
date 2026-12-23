# YAGNI in Python

You Aren't Gonna Need It: build for current, evidenced requirements. Python's dynamic features make speculative frameworks easy to write and hard to remove.

## Signs of speculative complexity

- Abstract base classes or Protocols with one implementation and no boundary need.
- Generic plugins, registries, decorators or event buses added before a second real case.
- Settings objects with options no caller changes.
- Metaclasses or descriptor protocols for simple attribute handling.
- Public exports in `__all__` for internal helpers not part of a supported API.
- Compatibility shims for versions or consumers that do not exist.

## Apply the rule of real variation

Introduce an abstraction when at least two concrete callers or implementations vary along the same axis, or when a real external boundary needs isolation. Until then, write the direct version with a clear name.

```python
# Speculative: StorageStrategy, ConfigurableStorageFactory, plugin hooks...
# Sufficient for the current requirement:
def read_settings(path: Path) -> dict[str, object]:
    return json.loads(path.read_text(encoding="utf-8"))
```

When a second backend is actually required, refactor then with tests as protection.

## Keep public surface small

Default to module-private helpers (`_helper`) and explicit `__all__`. A smaller public API is easier to understand, type-check and version. Packages should expose deliberate entry points through packaging metadata and imports, not every internal module.

## When to bend YAGNI

Some requirements are known even before exercised:
- Support for the project's documented Python versions and dependency constraints.
- Security boundaries and validation required by the threat model.
- Cleanup/context managers needed to prevent resource leaks from day one.
- Compatibility shims required by published API contracts or migration plans.

Document these cases briefly so maintainers know why the extra structure exists.

## Avoid deleting compatibility blindly

Before removing a "unused" option or export, search the workspace and consider downstream consumers for published packages. Use code intelligence symbol search and reference lookup to confirm usage. Deprecate first when external consumers may exist.

## Common mistakes

- Designing a framework for one script.
- Adding flags instead of deciding the desired behaviour.
- Building a generic repository layer around an ORM that already provides one.
- Keeping dead functions because they might be useful later.

## Validation

- Each abstraction has a concrete current justification or documented compatibility reason.
- Symbol search shows public members are used or intentionally exported.
- Removing speculative code leaves tests, lint and type checks passing.
- The simpler implementation satisfies today's requirements cleanly.
