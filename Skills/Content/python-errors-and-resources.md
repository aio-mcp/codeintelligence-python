# Python Errors & Resource Management

Errors are part of the contract. Handle them deliberately, preserve useful context and ensure resources are released on every path.

## Exception guidelines

- Raise specific exception types (built-in or project-specific) with actionable messages.
- Catch only exceptions you can handle, translate or clean up after; avoid bare `except:` and broad `except Exception` that hides bugs.
- Preserve cause with `raise NewError("context") from error`; use `from None` only when intentionally suppressing an internal chain.
- Do not use exceptions for ordinary expected branching where a typed return or status is clearer.

```python
try:
    settings = load_settings(path)
except FileNotFoundError:
    settings = default_settings()
except SettingsParseError as error:
    raise StartupError(f"Invalid settings in {path}") from error
```

## Custom exception hierarchies

Define a small project base exception and specific subclasses when callers need to branch on failures. Keep exception names stable and include diagnostic context (IDs, field names) without leaking secrets or stack details to untrusted callers.

## Context managers and deterministic cleanup

Use `with` / `async with` for files, sockets, locks, database transactions and temporary state. Prefer `contextlib.contextmanager` for small reusable cleanup scopes and `contextlib.ExitStack` when managing a dynamic collection of resources.

```python
from contextlib import contextmanager

@contextmanager
def temporary_directory():
    directory = tempfile.mkdtemp()
    try:
        yield directory
    finally:
        shutil.rmtree(directory, ignore_errors=True)
```

For custom classes owning resources, implement `__enter__`/`__exit__` (and async variants `__aenter__`/`__aexit__` when needed). Cleanup must be idempotent and safe if setup fails midway.

## Error paths and transactions

Do not swallow exceptions to continue as if nothing happened. Clean up partial state or roll back transactions explicitly. If retrying, narrow the retryable exception types and bound attempts with backoff; avoid retrying validation errors.

## Logging and user-facing errors

Log actionable context server-side with structured fields. Do not log passwords, tokens or personal data. Return sanitized errors to untrusted clients; preserve internal detail in logs and exception chains.

## Testing error paths

Test expected exceptions, cleanup after failure, cancellation/interruption and boundary values. Assert exception type and relevant fields rather than brittle message text. Verify resources are closed even when operations fail.

## Common mistakes

- `except Exception: pass` hiding failures.
- Raising a new exception without `from` and losing cause.
- Relying on garbage collection/finalizers for file/socket cleanup.
- Context manager missing cleanup when setup raises partway.
- Logging secrets or dumping tracebacks to client responses.
- Catching `BaseException` (blocks `KeyboardInterrupt`/`SystemExit`).

## Validation

- Expected failure modes have specific exception types and tests.
- All resources use context managers or explicit `finally` cleanup.
- No silent exception swallowing or secret leakage.
- Public error contracts are documented and stable.
