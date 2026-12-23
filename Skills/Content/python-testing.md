# Python Testing Strategy

Tests protect behaviour and make refactoring and typing changes safe. Choose the test level that gives confidence with the least brittleness.

## Match the project's test stack

Inspect `pyproject.toml`, `pytest.ini`, `tox.ini`, `noxfile.py`, `tests/` and dependencies first. Common runners are pytest, unittest, tox and nox. Use the existing framework and assertion style rather than introducing another stack without reason.

- Unit tests: fast pure logic, edge cases, validation and small services with fakes.
- Integration tests: database repositories, HTTP clients against local servers, filesystem adapters in `tmp_path`.
- End-to-end tests: critical CLI/web journeys, without duplicating every unit case.

## Behaviour-focused naming and structure

Use arrange/act/assert clearly and name tests by observable behaviour. Use fixtures for reusable setup and teardown.

```python
def test_discount_is_applied_to_vip_subtotal(order_factory):
    order = order_factory(total=300, tier="vip")
    assert calculate_discount(order) == pytest.approx(45)
```

Avoid asserting private call sequences or giant object reprs. If a test breaks on every harmless refactor, it is coupled to implementation.

## Isolation and fixtures

- Keep fixtures scoped (`function` default) and independent; avoid shared mutable module state.
- Use pytest `tmp_path`, `monkeypatch` and `capsys` deliberately; restore monkeypatches automatically via fixture.
- Keep imports deterministic; avoid test order dependence or relying on network/timezone/locale defaults.
- Avoid global test setup with hidden side effects; clean up background threads/processes/resources.

## Parametrisation and boundary cases

Use `pytest.mark.parametrize` for tables of valid/invalid inputs. Cover empty collections, missing optional fields, malformed external data, duplicate values, boundary numbers, Unicode and error paths. Property-based testing with Hypothesis is valuable for parsers/transformers if the project uses it.

## Mocks and fakes

Prefer small in-memory fakes and dependency injection over patching modules globally. Mocking is useful at external boundaries (HTTP, time, queues) but excessive patching can test mocks instead of code. Patch where the name is looked up and scope patches tightly with `unittest.mock.patch`/`monkeypatch`.

## Async, errors and cleanup tests

Use `pytest-asyncio`/`anyio` as configured and avoid `time.sleep`; use deterministic event synchronization or timeouts. Test exception types and causes, cancellation, cleanup on failure and context manager exit. Ensure async tests run on the project's configured event loop policy.

## Coverage and regression tests

Coverage highlights untested areas but is not a goal by itself. Prioritise business rules, security boundaries, parsing, concurrency and regressions. Every bug fix should add a regression test that failed before the fix.

## Validation

- The project's test command passes locally and in CI with no flaky retries hiding failures.
- New behaviour has success, boundary and failure tests.
- Tests leave no open threads, sockets, files or leaked state.
- Type checks and lint pass for test code where configured.
