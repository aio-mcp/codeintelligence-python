# Modern Python Language & Type Design

Use Python's language and typing features deliberately based on the project's supported versions and typing strictness. Good types clarify invariants; over-complex typing makes code costly to read and slow to check.

## Check supported versions and typing config first

Inspect `requires-python`, classifiers, CI matrix, and tool config (`mypy`/`pyright`) via `codeintelligence.python.project.inspect`:
- `match` requires Python 3.10+.
- `X | Y` union syntax and built-in generics (`list[int]`) require 3.9/3.10 depending on feature; use `typing` equivalents on older runtimes.
- `ExceptionGroup`/`except*` and PEP 695 type parameter syntax require newer Python versions; use `typing_extensions` or ordinary syntax otherwise.

## Precise types and protocols

- Use `dataclass` (freeze where appropriate), `NamedTuple` for small immutable value tuples and `TypedDict` for structured mapping payloads.
- Use `Enum` or `Literal` for closed sets of states/options instead of magic strings.
- Use `Protocol` for structural interfaces and `abc.ABC` when shared invariants or partial implementation belong in the base.
- Avoid `Any`; prefer `object` plus narrowing, or real types. Use `TypeGuard`/`TypeIs` for reusable checks.

## Control flow and pattern matching

`match`/`case` is useful for destructuring tagged data/class patterns, but prefer simple `if`/`elif` and dictionaries when they are clearer. Avoid deeply nested patterns whose evaluation order obscures bugs. Use exhaustive checks where practical and keep fallback handling explicit.

## Generics and constraints

Use `TypeVar`, `Generic`, `ParamSpec` and `Protocol` for genuine type relationships, not to avoid writing two small concrete functions. Keep bounds concise; prefer meaningful domain types over generic soup. Type-check exported helpers with both valid and invalid usage tests.

## Mutability and data design

Default to immutable value objects (`frozen=True`, tuples) for shared configuration and domain values. Use mutable lists/dicts deliberately inside a single owner. Do not expose mutable defaults in function signatures (`def f(x=[])`), and avoid sharing mutable class attributes between instances.

## Context managers and iteration

Use `contextlib.contextmanager` for small cleanup scopes; implement `__enter__`/`__exit__` (and async variants when needed) for reusable stateful resources. Use generators and iterators for lazy data, `yield from`, and `itertools` helpers when they improve clarity.

## Comprehensions and role of Pythonic style

Comprehensions are great for simple transformation/filtering. Avoid side effects, multiple nested loops and complex conditions inside them; use explicit loops when debugging or readability matters more. F-strings and `pathlib.Path` are preferred modern idioms where supported.

## Validation

- `mypy`/`pyright` passes under configured strictness with no new ignores.
- Tests cover boundaries, invalid states, optional fields and generic edge cases.
- Chosen syntax works across all supported Python versions.
- Public data contracts and exception semantics are explicit.
