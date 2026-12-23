# Python Software Architecture

Architecture in Python should make dependency direction and ownership visible without burying a small project in ceremony. Start from structural facts, then apply only the boundaries the problem warrants.

## Establish the current shape

Inspect the project before recommending patterns:
- Which packages/modules exist and what do they import?
- Where are composition roots (CLI entry points, web handlers, workers, scheduled jobs)?
- Which code performs I/O, validation, persistence and domain rules?
- Are there circular imports or deep relative imports that reveal missing boundaries?
- What does `pyproject.toml`/package layout expose as public API?

Use `codeintelligence.python.project.inspect` for metadata and symbol/context capabilities for dependency chains.

## Choose boundaries by change and ownership

Useful boundaries align with things that change together or are owned separately:
- **Domain**: pure functions, data types and rules with no framework or I/O imports.
- **Application/use cases**: orchestrate domain logic through explicit ports.
- **Adapters**: HTTP views, database repositories, queue consumers, external API clients.
- **Composition roots**: wiring configuration and concrete implementations at startup.

Dependencies point inward: adapters import domain/application; domain imports neither. Enforce direction with package boundaries, import rules or tests rather than conventions alone.

## Clean Architecture and Hexagonal trade-offs

Ports and adapters help when multiple delivery mechanisms share use cases, external services need isolation or domain logic is complex enough to separate from frameworks. Avoid full Clean Architecture for a small service; a single organised package with clear modules may be safer.

Use `typing.Protocol` for structural ports when implementations are simple, or `abc.ABC` when shared invariants/behaviour are needed. Do not create an abstraction for every repository unless it buys testability or variation.

## Module and import hygiene

- Avoid `from package import *` and broad re-export `__init__.py` files; they hide dependencies and cause circular imports.
- Use absolute imports inside packages; relative imports only for tiny local packages when clear.
- Keep domain modules free of Flask/Django/FastAPI/SQLAlchemy imports.
- Avoid module-level side effects and singletons; wire dependencies explicitly.

## Async and runtime boundaries

Python types disappear at runtime. Treat HTTP payloads, JSON, environment variables, queue messages and database rows as `object`/`Any` until validated (TypedDict/schema/dataclasses with validation). Place validation and mapping at the boundary.

## Common mistakes

- A `utils` package every module imports, becoming a dumping ground.
- Domain logic importing the web framework or ORM models directly.
- ABCs mirroring every class without a boundary.
- Package restructuring without updating tests, entry points and build config.

## Validation

- Dependency direction matches actual imports and no cycles remain.
- Domain logic can be tested without servers or databases.
- Packaging metadata exposes only intended public modules/entry points.
- The architecture is proportionate to project size, team and change frequency.
