# SOLID in Python

Use SOLID as diagnostic lenses for change pressure and coupling, not as a checklist that forces classes, ABCs and inheritance into every module.

## Single Responsibility Principle

A module or class should have one reason to change. Watch for classes mixing HTTP handling, validation, persistence and business rules.

- Prefer cohesive modules with clear imports and `__all__` over utility grab-bags.
- Extract pure functions for rules that change independently.
- Do not split a cohesive class into tiny classes just to match a pattern.

```python
def parse_order_request(payload: dict) -> OrderInput: ...
def validate_order(order: OrderInput) -> ValidationResult: ...
class OrderRepository: ...  # persistence only
```

## Open/Closed Principle

Extension should be possible without editing fragile conditionals everywhere. In Python, dispatch dictionaries, Protocols and polymorphism can all work; choose the simplest.

```python
class Circle:
    def area(self) -> float:
        return math.pi * self.radius ** 2

class Rectangle:
    def area(self) -> float:
        return self.width * self.height

def total_area(shapes: Iterable[Shape]) -> float:
    return sum(shape.area() for shape in shapes)
```

## Liskov Substitution Principle

Subtypes and implementations must honour the contract. A subclass raising `NotImplementedError` for methods declared by its base is not substitutable. Prefer composition or narrower Protocols over deep hierarchies.

## Interface Segregation Principle

Keep contracts role-focused. Use `typing.Protocol` for structural dependencies or `abc.ABC` when shared behaviour/invariants matter. A consumer should not depend on methods it never uses. Avoid creating an abstraction for a class with one implementation unless a genuine boundary exists.

## Dependency Inversion Principle

High-level policy should not import low-level infrastructure. Define small ports near the domain and wire adapters at the application composition root.

```python
class Clock(Protocol):
    def now(self) -> datetime: ...

class SubscriptionService:
    def __init__(self, clock: Clock) -> None:
        self._clock = clock
```

Inject dependencies through constructors or function parameters rather than module-level singletons.

## Common mistakes

- An ABC or Protocol for every class, followed by mocks everywhere.
- Deep mixin inheritance chains where composition is clearer.
- Hidden dependencies via global state or module imports.
- Splitting by technical layer when domain responsibilities are not separate.

## Validation

- The refactor preserves behaviour and is covered by focused tests.
- Dependencies point from adapters toward domain contracts, not the reverse.
- Protocols/ABCs describe real consumers and can be satisfied by simple fakes.
- New variants do not require editing unrelated modules.
