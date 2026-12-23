# Python Engineering Playbook

Use this skill as the routing layer for Python work. Combine focused skills with code intelligence instead of applying every principle at once.

## What good Python engineering looks like

- **Explicit and typed** at boundaries: annotations, validated input and clear data shapes.
- **Readable** at the point of change: names express intent and control flow is obvious.
- **Right-sized**: abstractions exist because real variation or a boundary exists.
- **Verifiable**: behaviour is protected by deterministic tests, lint and type checks.
- **Measured** when performance matters; optimisation is justified by profiles.

## Task routing

| Task | Load these skills |
|---|---|
| Refactor a class or function | `python-solid`, `python-kiss`, `python-dry`, `python-yagni`, `python-code-quality` |
| Review architecture or project layout | `python-architecture`, `python-project-structure`, `python-api-design`, `python-dependency-management` |
| Fix syntax, Ruff or typing diagnostics | `python-static-analysis`, `python-language-and-types` |
| Add or improve tests | `python-testing`, `python-code-quality` |
| Async, threading or race problem | `python-async`, `python-concurrency` |
| Slow execution or memory growth | `python-performance`, `python-memory-management`, `python-collections-and-iterators` |
| Security review | `python-security`, `python-errors-and-resources` |
| Prepare CI or release | `python-build-and-ci`, `python-dependency-management`, `python-static-analysis` |
| Legacy Python/type-adoption work | `python-technical-debt`, `python-testing` |

Load only the skills that fit the task. Resolve conflicts using the project's real constraints.

## Workflow for a Python change

1. **Establish context** with code intelligence: search symbols, read the target implementation, and use `codeintelligence.python.project.inspect` for Python version, dependencies, tools and test runner.
2. **Find the bounded change** that preserves behaviour or implements the smallest justified feature.
3. **Protect behaviour** with focused tests before risky refactors.
4. **Apply the change** with targeted edits where possible, keeping public APIs deliberate.
5. **Verify** with the project's tests, Ruff/lint, mypy or pyright and `codeintelligence.python.diagnostics`.
6. **Explain trade-offs** briefly: what changed, why, evidence and intentional non-changes.

## Conflict resolution

- **DRY vs KISS**: prefer slight duplication over an unreadable generic helper.
- **SOLID vs YAGNI**: introduce Protocols/ABCs where real boundaries or alternate implementations exist, not for every class.
- **Performance vs readability**: optimise measured hot paths locally and document evidence.
- **Architecture vs size**: a small script does not need Clean Architecture layers.

## Validation

- Supported Python versions (`requires-python`) are known before using newer syntax.
- Tests, lint and type checks pass for changed files.
- No unrequested public API or package export breaks.
- No broad suppressions were added without justification.
- Performance and security claims are backed by evidence and trust-boundary analysis.
