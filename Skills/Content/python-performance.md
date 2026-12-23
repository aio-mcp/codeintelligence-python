# Python Performance & Hot Paths

Performance work in Python should start from measurement. Interpreters, I/O and algorithms dominate; avoid speculative micro-optimisations that hurt clarity.

## Identify hot paths

Measure before changing code:
- **cProfile / profile**: deterministic profiling for CPU hot spots.
- **py-spy**: sampling profiler for production processes without code changes.
- **timeit / pytest-benchmark**: micro/macro benchmarks with realistic inputs and warmup.
- **Tracemalloc / memory_profiler / scalene**: memory and allocation profiles when relevant.

Define a target (latency, throughput, requests/sec, memory ceiling) before proposing optimisations.

## Algorithmic and I/O wins first

Check for:
- Accidental O(n²) `in`/`.index()` scans inside loops; build a set/dict index.
- N+1 database/network calls; batch queries or use eager loading deliberately.
- Repeated parsing/serialisation of the same large payload.
- Blocking I/O or CPU work on an async event loop.
- Recomputing constants or reading files/environment on every call.
- Unnecessary data copies or huge intermediate lists.

## Interpreter-level considerations

After measurement:
- Use comprehensions/generator expressions for simple transformations, but keep them readable.
- Avoid repeated attribute lookups or function calls in tight loops only when profiling shows them; bind locals sparingly and clear.
- Use C-backed stdlib functions/libraries (`sum`, `sorted`, `bisect`, `array`, NumPy/Polars when appropriate) where they match the problem.
- Avoid building huge strings with `+=`; use `join` or list accumulation.
- Prefer `deque` for queues and `heapq` for priority queues.

## Caching and I/O

Use bounded caching (`functools.lru_cache` on pure functions, explicit cache with eviction) with clear invalidation. Avoid module-level unbounded caches. Batch network calls, reuse HTTP/database clients with pooling and tune timeouts; never ignore timeouts.

## Avoid speculative complexity

Keep simple idiomatic code unless measurement proves a bottleneck. Do not replace readable code with clever aliasing, metaprogramming or custom C extensions without evidence. If optimisation is needed, document the measured reason and leave benchmarks/tests.

## Reporting performance changes

Report baseline, workload, tool used, before/after numbers and trade-offs. Mention variance and conditions. Do not claim speedups from unmeasured changes.

## Validation

- Baseline and after measurements exist with realistic workloads.
- Benchmarks/profiles isolate the changed path.
- Tests confirm unchanged behaviour including error paths.
- Added complexity is justified and comprehensible.
