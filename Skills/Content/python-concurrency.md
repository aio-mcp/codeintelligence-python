# Python Concurrency & Parallelism

Choose a concurrency model for the workload rather than defaulting to threads or async syntax. Python has a GIL, so CPU-bound parallelism and I/O concurrency need different tools.

## Choose the model

- **asyncio / async libraries**: many concurrent network requests or sockets with cooperative scheduling.
- **Threads (`threading`, `ThreadPoolExecutor`)**: I/O-bound blocking calls (files, legacy sync clients, blocking DB drivers); concurrency within one process despite GIL for I/O waits.
- **Processes (`multiprocessing`, `ProcessPoolExecutor`)**: CPU-bound Python work to use multiple cores; consider startup/copy overhead and picklability.
- **External systems/queues**: durable work distribution and isolation across services.

Do not claim threads parallelise pure-Python CPU code; the GIL limits bytecode execution. Native extensions may release the GIL, but verify with measurement.

## Shared mutable state and races

Protect shared mutable data with `threading.Lock`, `RLock`, `Semaphore`, `Condition` or `queue.Queue`. Prefer message passing via thread-safe queues or immutable data over shared state. Keep critical sections small and never perform blocking I/O while holding a lock unless unavoidable and documented.

```python
_lock = threading.Lock()
_count = 0

def increment() -> None:
    global _count
    with _lock:
        _count += 1
```

Avoid check-then-act races: read/modify/write must be atomic under the same lock or use atomic operations/design. Reentrant callbacks while holding a non-reentrant lock can deadlock.

## Deadlocks and shutdown

Establish a consistent lock ordering when multiple locks are needed. Use timeouts on blocking waits where appropriate. Ensure worker threads/processes terminate cleanly on cancellation/errors; avoid non-daemon workers that hang process exit. Use context managers for pools and queues and join/close them.

## Process pools

- Worker functions and arguments must be picklable; avoid closures/mutable globals.
- Minimize copying large objects; use chunks or initializer functions for setup.
- Handle worker exceptions explicitly; `ProcessPoolExecutor` re-raises them to the caller.
- Be careful on spawn platforms (macOS/Windows); guard CLI entry points with `if __name__ == "__main__":`.

## Shared state across processes

Processes do not share Python objects; use IPC primitives (`multiprocessing.Queue`, `Pipe`, shared memory) deliberately or external coordination. Validate message schemas and lifecycle.

## Testing concurrency

Write deterministic tests using barriers/events/queues to control interleaving; avoid arbitrary sleeps. Test shutdown, exceptions in workers and idempotence of cleanup. Use stress tests sparingly and document flakiness risks.

## Common mistakes

- Using threads for CPU-bound work expecting speedup.
- Module-level mutable caches without locks across threads.
- Forking a process after threads/locks exist (unsafe).
- Ignoring exceptions in background threads.
- Lock held while calling user code or awaiting/blocking.

## Validation

- Concurrency model matches I/O-bound vs CPU-bound characteristics.
- Shared state ownership and synchronisation are explicit.
- Worker failures, cancellation and clean shutdown are tested.
- Ring/commit tests pass and no leaked threads/processes remain after tests.
