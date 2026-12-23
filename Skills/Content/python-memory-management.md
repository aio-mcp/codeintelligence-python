# Python Memory, Leaks & Object Lifetimes

Python manages memory with reference counting plus cyclic garbage collection, but leaks still happen through retained references, unbounded caches, listeners and cycles with finalisers.

## Finding leaks and high memory use

Measure with `tracemalloc`, heap snapshots, `gc.get_objects` diagnostics, `memory_profiler`, `scalene` or process metrics (`RSS`). Compare snapshots before/after repeated operations under realistic load. A leak is a retention path from a long-lived object (module, cache, global, thread, closure) to data that should be freed.

## Common leak sources

- **Unbounded caches/registries**: module-level dicts/lists grow forever. Use bounded LRU (`functools.lru_cache(maxsize=...)`, cachetools) and explicit invalidation.
- **Closures and callbacks**: retain large objects/request context unexpectedly; capture only needed values and clear references.
- **Global state and singletons**: long-lived objects holding per-request data or open handles.
- **Threads/tasks**: references kept in thread locals, futures, background tasks or workers that never exit.
- **Cycles with `__del__`**: avoid relying on `__del__`/finalizers for cleanup; use context managers and `weakref` where appropriate.
- **Large temporaries**: reading huge files into memory, concatenating strings/lists repeatedly, materializing generators.

## Streaming and generators

Prefer streaming/line-by-line processing and generators for large data sets. Use `mmap`, `memoryview`, iterators and chunked reads when files or binary data are large. Avoid `list(...)` around an iterator unless indexing/random access truly needs it.

## Object lifecycle and data structures

- Use `__slots__` on many small instances only when profiling shows memory pressure; compare readability trade-off.
- `dataclasses(slots=True)` (Python 3.10+) can reduce attribute overhead when supported.
- Use tuples/frozen dataclasses for immutable values, lists/dicts for mutable collections.
- Avoid copying large structures; `copy.deepcopy` is expensive and often hides design issues.
- Use `weakref.WeakValueDictionary`/`WeakSet` for caches/metadata attached to objects with external ownership.
- Release large references (`None`) when done within long-lived functions/loops.

## gc and cycles

Python's cyclic GC handles reference cycles automatically, but objects with finalizers and large graphs can delay collection. Prefer breaking cycles naturally, avoid circular references in long-lived caches, and do not call `gc.collect()` in hot paths without measured reason. Understand `sys.getsizeof` limitations for nested objects.

## Common mistakes

- Returning a slice of a large bytes/buffer without copying and retaining the backing buffer.
- Keeping request/session objects in global caches.
- Ignoring generators that hold open file handles.
- Creating many threads/tasks and never joining/cancelling them.
- Assuming `__del__` runs deterministically for cleanup.

## Validation

- Memory measurements show bounded usage under repeated load.
- Resource cleanup and teardown are tested; cache bounds are explicit.
- Large-data paths stream or chunk instead of buffering unbounded input.
- Any GC/memory tuning is justified by measurement.
