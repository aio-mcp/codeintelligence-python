# Async/Await in Python

Asynchronous Python should be explicit, cancellable and free of blocking operations on the event loop.

## Async all the way

Mark coroutines with `async def` and await them. Do not call blocking I/O or CPU-heavy code directly in a coroutine; use async libraries (`aiohttp`, `httpx.AsyncClient`, async DB drivers) or `asyncio.to_thread` / executor for unavoidable sync calls.

```python
async with httpx.AsyncClient(timeout=10) as client:
    response = await client.get(url)
    response.raise_for_status()
```

Mixing sync and async APIs arbitrarily causes event-loop stalls, lost errors and complexity.

## Structured concurrency and scheduling

- `asyncio.gather(...)` runs awaitables concurrently and collects results; `return_exceptions=True` if all outcomes should be inspected.
- On Python 3.11+, prefer `asyncio.TaskGroup` for structured lifetimes and cancellation of sibling tasks on failure. Provide fallbacks/compatibility if supporting older versions.
- Create background tasks deliberately with `asyncio.create_task`, keep references so tasks are not garbage-collected and cancel/await them on shutdown.
- Use `asyncio.timeout(...)` (3.11+) or `asyncio.wait_for` to bound operations.

```python
async def fetch_all(urls: list[str]) -> list[str]:
    async with asyncio.TaskGroup() as group:
        tasks = [group.create_task(fetch_one(url)) for url in urls]
    return [task.result() for task in tasks]
```

## Cancellation and timeouts

Cancellation raises `asyncio.CancelledError`; let it propagate unless you perform cleanup and re-raise. Do not catch broad exceptions and convert cancellation into failure. Use `finally` to release resources and shield only tiny cleanup operations if truly required.

## Avoid blocking the event loop

Blocking calls (`time.sleep`, synchronous requests, large JSON/file processing, CPU loops) stall all coroutines. Use async primitives for waiting; offload CPU-bound work to process pools/workers or efficient libraries. Do not use `time.sleep` inside coroutines.

## Synchronisation and shared state

`asyncio.Lock`, `Semaphore`, `Event` and `Queue` protect state across awaits. Remember interleaving happens at every `await`; check-and-act sequences must be protected or atomic at the correct layer. Avoid module-level mutable state shared across concurrent requests.

## Libraries and design

Accept and propagate timeouts/cancellation, close clients in `async with`, and avoid creating a new client/connection pool per request. Keep async functions small enough to reason about their await points.

## Common mistakes

- Calling a coroutine without `await` or passing async functions to sync APIs such as `map`/`filter`.
- Fire-and-forget tasks with unobserved exceptions.
- `time.sleep` or blocking file/network calls in async paths.
- `gather` without limiting concurrency for large batches.
- Swallowing `CancelledError` or cleanup that awaits indefinitely during cancellation.

## Validation

- No blocking calls on the event loop.
- Timeouts, cancellation and cleanup paths are tested.
- Concurrency ordering and failure semantics are explicit and covered by tests.
- No unobserved task exceptions in tests or logs.
