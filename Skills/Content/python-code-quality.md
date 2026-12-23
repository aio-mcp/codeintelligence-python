# Python Code Quality & Maintainability

Code smells and complexity indicators prompt investigation; they are not automatic refactor orders. Prioritise changes that improve comprehension or reduce real risk.

## Investigate these signals

- **Large modules/classes/functions**: many responsibilities or hundreds of lines make change risky; look for real seams.
- **Deep nesting and branching**: hard-to-follow control flow; prefer early returns, guard clauses and named helpers.
- **Long parameter lists**: many flags or optional params; consider keyword-only arguments or a small options dataclass.
- **God objects / many dependencies**: classes taking many collaborators may mix responsibilities.
- **Primitive obsession / stringly typed code**: statuses and options as arbitrary strings; use Enum/Literal/dataclasses.
- **Feature envy**: functions mostly reaching into another object's attributes may belong nearer that data.
- **Tight coupling and circular imports**: modules that change together or import deeply across boundaries.
- **Dead code and unused exports**: remove after confirming no references.
- **Inconsistent error/async conventions**: mixed styles make behaviour unpredictable.

## Use judgement and measurements

Complexity tools (Ruff complexity rules, radon, McCabe) help find outliers but do not capture domain difficulty. A long cohesive parsing function or lookup table may be clearer than many tiny indirection layers. Focus on code that is both complex and frequently changed or defect-prone.

Use code intelligence (`symbol.search`, `symbol.read`, `symbol.context`) to inspect declarations, enclosing classes, siblings and references before splitting or moving code.

## Refactoring priorities

1. Safety and correctness: error handling, races, security, type safety.
2. High-churn pain points: code changed often or repeatedly causing bugs.
3. Comprehension: confusing control flow, unclear names, hidden coupling.
4. Cosmetic consistency: naming/style when it does not disrupt focused changes.

Keep refactors behaviour-preserving and covered by tests. Avoid giant formatting/rename commits mixed with behaviour changes.

## Pythonic readability

- Names should express intent and domain meaning (`remaining_attempts`, not `n`).
- Follow PEP 8 naming: `snake_case` functions/variables, `PascalCase` classes, `UPPER_CASE` constants.
- Prefer explicit code over clever metaprogramming, dynamic attribute tricks or dense comprehensions.
- Use `pathlib`, f-strings and context managers where they clarify code.
- Comments explain rationale, invariants and trade-offs; docstrings describe public APIs.

## Common mistakes

- Refactoring everything at once instead of incremental verified steps.
- Splitting functions into many one-line helpers that obscure flow.
- Extracting a base class/mixin for two coincidentally similar classes.
- Keeping dead code because it might be useful; version control keeps history.
- Chasing coverage or complexity numbers without considering risk.

## Validation

- Behaviour is covered by tests before and after refactoring.
- Syntax, lint and type checks pass with no new broad suppressions.
- The change reduces measured comprehension or defect risk without needless indirection.
- Removed exports are confirmed unused across the workspace/package consumers.
