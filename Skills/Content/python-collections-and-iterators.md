# Python Collections & Iterators

Choose built-in collections based on access pattern, ordering, hashability and mutation needs. Clear straightforward code usually wins unless measurement shows a hot path.

## Choosing a collection

| Need | Preferred type | Notes |
|---|---|---|
| Ordered sequence and indexing | `list` | Mutable, fast iteration; `tuple` for immutable/fixed shape or dict keys |
| Membership/unique items | `set` / `frozenset` | Average O(1) membership; requires hashable items; `frozenset` immutable |
| Key lookup | `dict` | Insertion-ordered, flexible keys; `defaultdict`, `Counter` for specialised cases |
| Both ends queue operations | `collections.deque` | O(1) append/popleft; avoid `list.pop(0)` |
| Counting / grouping | `Counter`, `defaultdict(list)` | Concise and clear; be careful with missing-key semantics |
| Fixed record | `NamedTuple` / dataclass | Named fields with low overhead; dataclass for methods/validation |
| Binary buffers | `bytes`, `bytearray`, `memoryview`, `array` | Use for binary/text encoding and large numeric data access |
| Lazy sequence/stream | generator / iterator | Avoid materializing large data; note single-use iterators |

## Avoid accidental quadratic work

Repeated `item in items` or `.index()` inside loops on large lists is O(n²). Build a set/dict index once. Use dict grouping instead of repeated list scans.

```python
by_id = {user.id: user for user in users}
for order in orders:
    user = by_id.get(order.user_id)
```

For deduplicating objects by a field, use a set of keys or a dict; `set(items)` only deduplicates by hash/equality.

## Iteration patterns

- Comprehensions are clear for simple mapping/filtering; use loops when you need early exit, side effects, logging or complex branching.
- Prefer `enumerate`, `zip`, `reversed`, `any`, `all`, `sum` for intent; pass `strict=True` to `zip` when supported/desired.
- Avoid mutating a list while iterating over it; iterate over a copy or build a new list.
- Remember iterators are single-use; return an iterable or document that a generator is one-shot.

## Sorting, dict ordering and copies

- Python sorting is stable; pass `key=` functions. `sorted` copies; `list.sort()` mutates.
- Dicts preserve insertion order, but do not rely on that as a substitute for explicit sorting when order is part of a contract.
- Copying: `dict.copy()` and `list.copy()` are shallow; use `copy.deepcopy` sparingly for large graphs.

## Typing collections

Annotate with `collections.abc` interfaces (`Iterable`, `Sequence`, `Mapping`, `MutableMapping`) for parameters and `list[T]`/`dict[K, V]` for concrete storage. Use `typing.DefaultDict`, `Counter` etc. with versions that require them. Prefer `Mapping` in inputs when the function does not mutate.

## Common mistakes

- Using `list.pop(0)` in queues.
- Relying on `set`/`dict` ordering when sorting is needed.
- Mutating shared default arguments or returning internal collections directly.
- Materializing huge iterables into lists or joining large strings repeatedly in loops.
- Using custom objects as dict keys without consistent `__hash__`/`__eq__`.

## Validation

- Collection choice matches access pattern and mutability needs.
- Tests cover empty collections, duplicates, missing keys and ordering assumptions.
- Performance rewrites are backed by profiling on realistic data sizes.
- Type checks pass and public inputs are not unexpectedly mutated.
