# KISS in Python

Keep Python code simple enough that behaviour is obvious at the point of change. Complexity is justified only when it solves a real problem simpler code cannot handle safely.

## Prefer straightforward control flow

Use early returns, clear conditionals and named intermediate values. Avoid deeply nested conditionals, dense comprehensions with multiple `for`/`if` clauses and clever one-liners that require unpacking.

```python
def shipping_label(order: Order) -> str:
    if order.customer is None or order.customer.tier != "vip":
        return "standard"
    if order.total <= 100:
        return "standard"
    return "priority"
```

A short cohesive function with a few clear lines is easier to change than a cryptic expression saved for line count.

## Remove needless indirection

Each wrapper, factory, decorator or context manager should hide real variability or enforce an invariant. If a function only forwards arguments, a class has one constant-returning method, or metaclass magic adds no concrete capability, delete it.

Be careful with frameworks and public APIs where indirection is required for DI, compatibility or extensibility.

## Prefer data over control flags

Represent states with `Enum`, `Literal` or small dataclasses instead of several booleans that can contradict each other.

```python
@dataclass(frozen=True)
class Loaded:
    value: object

@dataclass(frozen=True)
class Failed:
    error: Exception

LoadState = Loaded | Failed  # Python 3.10+; use typing.Union on older versions
```

## Simplify typing

Complex `TypeVar` gymnastics, overloads and deeply nested generics can slow type checking and overwhelm readers. Prefer a readable Protocol, a small generic helper or two explicit functions over a type puzzle.

## Avoid over-abstracting errors and resources

- Use plain `with` statements and `contextlib` before inventing custom lifecycle states.
- Catch specific exceptions near the boundary that handles them.
- Return early on invalid input instead of nesting the success path.

## Common mistakes

- Wrapping every function in a class without state.
- Building a generic plugin/event system for two known cases.
- Using `Any`, `# type: ignore` or metaprogramming to hide complexity you created.
- Adding configuration layers for fixed requirements.
- Chasing one-line comprehensions that obscure evaluation order or side effects.

## Validation

- A new reader can explain the function without tracing helper layers.
- Tests confirm behaviour is unchanged after simplification.
- The project's lint and type checks pass with no new suppressions.
- Required invariants, validation and cleanup boundaries still hold.
