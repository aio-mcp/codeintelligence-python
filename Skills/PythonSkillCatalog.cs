using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AIO.Sdk.Skills;

namespace AioMcp.Plugins.CodeIntelligence.Python.Skills
{
    /// <summary>
    /// Single source of truth for the Python engineering skills contributed by this plugin. Each
    /// skill keeps its metadata in code for discoverability and its detailed guidance in an embedded
    /// Markdown resource so individual skills can be loaded without loading the entire collection.
    /// </summary>
    internal static class PythonSkillCatalog
    {
        private const string ResourcePrefix = "AioMcp.Plugins.CodeIntelligence.Python.Skills.Content.";
        private const string SkillVersion = "1.0.0";
        private static readonly string[] PythonFileTypes = [".py", ".pyi", ".pyw"];
        private static readonly string[] AnalysisCapabilities =
            ["codeintelligence.symbol.search", "codeintelligence.symbol.read"];
        private static readonly string[] EditCapabilities = ["codeintelligence.code.edit"];
        private static readonly string[] ProjectCapabilities = ["codeintelligence.python.project.inspect"];
        private static readonly string[] DiagnosticCapabilities =
            ["codeintelligence.python.diagnostics", "codeintelligence.python.project.inspect"];

        private static readonly IReadOnlyList<PythonSkillDefinition> Definitions =
        [
            Define(
                "python-engineering",
                "Python Engineering Playbook",
                "Entry point for professional Python engineering. Routes tasks such as refactoring, debugging, testing, performance, security, diagnostics and release preparation to focused Python skills and combines them with code intelligence.",
                ["python", "software-engineering", "workflow"],
                ["Review this Python project and decide what engineering guidance applies", "Refactor a Python class safely", "Investigate a Python function before changing it", "Prepare a Python change for review"],
                ["Identify the task type and load only the focused skills that apply.", "Gather facts with code intelligence before proposing edits.", "Use the smallest justified change and verify it with tests, type checks and lint."],
                ["Know the project's Python version requirement, packaging metadata, typing policy and test runner before applying language-specific advice."],
                [],
                AnalysisCapabilities,
                []),

            Define(
                "python-solid",
                "SOLID in Python",
                "Practical application of SRP, OCP, LSP, ISP and DIP in Python: spotting real violations, choosing composition or protocols only when justified, organising dependency direction and refactoring safely.",
                ["python", "design", "solid", "architecture"],
                ["Refactor a Python class with multiple unrelated responsibilities", "Review a Protocol or ABC with too many methods", "Fix a Liskov substitution violation in a class hierarchy", "Decide whether a service should depend on an abstraction"],
                ["Use SRP, OCP, LSP, ISP and DIP as diagnostic lenses, not automatic reasons to add classes or interfaces.", "Prefer composition and small Protocol/ABC contracts over deep inheritance.", "Verify refactors with focused tests and code intelligence symbol context."],
                ["Identify actual change pressure and ownership before splitting classes or introducing abstractions."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-dry",
                "DRY in Python",
                "Distinguishes duplicated knowledge from coincidentally similar code, guides extraction of shared functions or abstractions, and explains when small duplication is cheaper than coupling Python modules.",
                ["python", "design", "dry", "maintainability"],
                ["Two functions duplicate validation rules that change together- should they share code?", "Find repeated logic in a Python service", "Review whether a shared mixin or decorator is justified"],
                ["Check whether duplicated fragments encode the same rule or merely look alike.", "Extract shared knowledge into a cohesive function, module or small helper with a meaningful name.", "Avoid generalising until at least two or three real callers vary along the same axis."],
                ["Do not merge code that is expected to evolve for different reasons."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-kiss",
                "KISS in Python",
                "Reduces accidental complexity in Python: flattens control flow, removes needless abstraction layers, simplifies expressions and keeps intent obvious while preserving behaviour.",
                ["python", "design", "kiss", "readability"],
                ["Simplify a hard-to-read Python function", "Remove unnecessary layers around a repository", "Make control flow explicit in a function with nested conditions"],
                ["Prefer straightforward control flow, early returns and named intermediate values.", "Remove abstractions that do not hide real variability.", "Use Pythonic clarity, not clever one-liners that obscure behaviour."],
                ["Do not simplify away required invariants, validation or cancellation/cleanup boundaries."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-yagni",
                "YAGNI in Python",
                "Prevents speculative abstractions, unused extension points, unnecessary metaprogramming and needless configurability in Python while explaining when design for change is justified.",
                ["python", "design", "yagni", "maintainability"],
                ["Remove speculative interfaces, ABCs and extension points", "Decide whether to add a plugin registry now", "Review a settings object with unused options"],
                ["Implement against current requirements and evidence of change.", "Delete or defer unused layers, flags and metaclass magic.", "Introduce extensibility only when a second concrete variation exists."],
                ["Do not remove public compatibility surfaces or documented extension points without checking consumers."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-architecture",
                "Python Software Architecture",
                "Trade-off-driven architecture guidance for Python: separation of concerns, layering, Clean/Hexagonal/Ports and Adapters, dependency direction, domain modelling, package boundaries and circular import avoidance.",
                ["python", "architecture", "design", "boundaries"],
                ["Review the layers and dependency direction of a Python package", "Decide whether Clean Architecture is justified for this app", "Find circular imports between modules", "Design a port and adapter for an external service"],
                ["Expose accurate structural facts first, then apply only the architectural pattern the project's complexity warrants.", "Document dependency direction and enforce it with package boundaries, imports and tests.", "Prefer simple module boundaries and explicit contracts over ceremonial abstractions."],
                ["Assess team size, deployment model, change frequency and domain complexity before recommending Clean Architecture or DDD."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-project-structure",
                "Python Project Structure & Organisation",
                "Practical Python package, src-layout, module, folder and test organisation for small, medium and larger projects: features vs layers, package exports, naming, tests and project metadata.",
                ["python", "architecture", "project-structure", "organisation"],
                ["Organise a new Python package with src layout", "Review module and package boundaries in a growing repository", "Find internal helpers leaking through __all__", "Decide where shared utilities and tests belong"],
                ["Inspect actual packaging metadata and module imports before proposing moves.", "Optimise structure for navigation, ownership and dependency clarity.", "Keep small projects simple; split packages only for real boundaries."],
                ["Check pyproject build configuration, test discovery and import paths before moving files."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "python-api-design",
                "Python Public API Design",
                "Designs deliberate, minimal and maintainable public Python APIs: explicit exports, naming, typing contracts, overloads, keyword arguments, dataclasses, exceptions and versioning.",
                ["python", "design", "api", "public-api"],
                ["Review a public library API before release", "Reduce accidental public surface in a Python package", "Improve typing contracts and exceptions on a service module"],
                ["Minimise public surface with deliberate __all__ and private module helpers.", "Favour clear names, keyword arguments and small data types over boolean flags.", "Document and test exceptions, typing protocols and compatibility."],
                ["Do not break published API signatures without a versioning and compatibility plan."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-language-and-types",
                "Modern Python Language & Type Design",
                "Applies modern Python typing and idioms based on the project's supported Python version: annotations, dataclasses, Protocols, Enums, TypedDict, generics, match statements and typing strictness.",
                ["python", "language", "types", "typing", "idioms"],
                ["Choose between dataclass, NamedTuple, TypedDict and plain class", "Fix mypy or pyright errors in a service", "Replace stringly typed states with Enum or Literal", "Decide whether to use a Protocol or ABC"],
                ["Confirm requires-python and Python version support before using newer syntax.", "Prefer precise types, dataclasses and Protocols over Any casts.", "Keep public contracts explicit and test edge cases."],
                ["Syntax such as type alias statements, match, ExceptionGroup and PEP 695 generics requires suitable Python versions or typing extensions."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-collections-and-iterators",
                "Python Collections & Iterators",
                "Selects appropriate built-in Python collections and uses iteration deliberately: lists, tuples, dicts, sets, deque, Counter, defaultdict, typed arrays, iterators and generators while avoiding accidental quadratic work.",
                ["python", "language", "collections", "iterators", "performance"],
                ["Choose between list, tuple, set, dict and deque", "Review iteration over a large collection in a hot path", "Replace repeated list scans with a dict or set index", "Decide whether a generator improves clarity"],
                ["Match the collection to lookup, ordering, mutation and hashability needs.", "Prefer dict/set membership for large collections and deque for popleft workloads.", "Measure before rewriting readable comprehension or iteration code for performance."],
                ["Readability usually wins unless profiling shows allocation or CPU cost on a hot path."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-errors-and-resources",
                "Python Errors & Resource Management",
                "Robust Python error handling and deterministic cleanup: meaningful exception hierarchies, exception chaining, context managers, contextlib, try/finally, cleanup ownership and avoiding broad silent catches.",
                ["python", "reliability", "exceptions", "resources"],
                ["Review exception handling in a Python service", "Fix a resource leak around files or sockets", "Replace swallowed exceptions with actionable handling"],
                ["Catch only exceptions you can handle or translate meaningfully, preserving cause with raise ... from.", "Use with statements and context managers for deterministic cleanup.", "Test error paths and cleanup ownership."],
                ["Do not catch Exception broadly to hide failures or expose internals and secrets."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-async",
                "Async/Await in Python",
                "Correct and efficient asyncio Python: async all the way, cancellation and timeouts, task groups/gather semantics, avoiding blocking calls in the event loop, structured concurrency and async context managers.",
                ["python", "async", "asyncio", "reliability", "performance"],
                ["Review asyncio usage in a Python service", "Add timeouts and cancellation to an async function", "Fix blocking calls in an async request handler"],
                ["Keep asynchronous code asynchronous end to end and honour cancellation and timeouts.", "Do not call blocking I/O or CPU-heavy work directly on the event loop.", "Choose gather, TaskGroup or sequential execution based on failure and ordering semantics."],
                ["Avoid shared mutable state across awaits unless synchronised deliberately."],
                [],
                AnalysisCapabilities.Concat(DiagnosticCapabilities).ToArray(),
                []),

            Define(
                "python-concurrency",
                "Python Concurrency & Parallelism",
                "Concurrency guidance for Python: threading vs multiprocessing vs asyncio, the GIL, races, locks, queues, thread pools, process pools, shared state and safe cancellation and shutdown.",
                ["python", "concurrency", "threading", "multiprocessing", "reliability"],
                ["Review shared mutable state accessed by multiple threads", "Choose between threading, multiprocessing and asyncio", "Investigate a deadlock or race in Python workers"],
                ["Choose the concurrency model for the workload: I/O-bound vs CPU-bound vs event-driven.", "Protect shared mutable state deliberately and prefer queues or immutable messages.", "Test shutdown, cancellation and failure cleanup."],
                ["Threads do not provide CPU parallelism for pure Python bytecode; do not pretend asyncio makes CPU-bound work parallel."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-dependency-management",
                "Python Packaging, Dependencies & Environments",
                "Practical Python dependency and environment management: pyproject.toml, virtual environments, pip/uv/poetry/pdm, lockfiles, build backends, dependency groups, entry points and reproducible installs.",
                ["python", "packaging", "dependencies", "environments", "architecture"],
                ["Review dependencies and lockfiles in a Python project", "Fix packaging metadata in pyproject.toml", "Choose between pip, uv, poetry and pdm conventions", "Avoid optional/dev dependencies leaking into runtime code"],
                ["Inspect pyproject.toml, lockfiles, virtual environments and package boundaries before changing dependencies.", "Keep runtime, optional and dev/test dependency groups deliberate and pinned by a lockfile.", "Test the built or installed package in a clean environment."],
                ["Do not mix package managers or rely on globally installed packages in project automation."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "python-testing",
                "Python Testing Strategy",
                "Behaviour-focused Python testing: pytest/unittest, fixtures, parametrisation, isolation, fakes and mocks, monkeypatch, async and error tests, coverage limitations and deterministic naming.",
                ["python", "testing", "pytest", "quality"],
                ["Add pytest tests for a Python service", "Test an async function with timeouts and cancellation", "Decide whether to mock a dependency", "Fix flaky or order-dependent Python tests"],
                ["Describe observable behaviour in test names and arrange explicit dependencies.", "Prefer small fakes and fixtures over heavy mocking when clearer.", "Cover success, boundaries, errors, cancellation and cleanup deterministically."],
                ["Match the testing framework already configured by the project, such as pytest, unittest, tox or nox."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "python-performance",
                "Python Performance & Hot Paths",
                "Measurement-led Python performance engineering: profiling with cProfile, py-spy or timeit, identifying hot paths, algorithmic improvements, avoiding redundant work and choosing C-backed libraries where measured.",
                ["python", "performance", "profiling", "hot-paths"],
                ["Investigate slow Python execution", "Optimise a hot loop or data transformation", "Review repeated I/O or serialization costs in a request path", "Compare implementations with timeit or benchmarks"],
                ["Measure before optimising and confirm the path is actually hot.", "Change one variable at a time and compare realistic benchmarks or profiles.", "Keep readability unless the measured gain justifies complexity."],
                ["Do not claim performance improvements without measurements or a confirmed performance requirement."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-memory-management",
                "Python Memory, Leaks & Object Lifetimes",
                "Allocation-aware Python engineering: reference counting and cyclic GC, leaks from caches/listeners/closures, generators and streaming, __slots__, weakref, tracemalloc and avoiding huge intermediate copies.",
                ["python", "performance", "memory", "lifetimes"],
                ["Investigate a memory leak in a Python service", "Reduce peak memory when processing a large file", "Review unbounded caches and retained objects", "Decide when weakref or streaming is appropriate"],
                ["Measure memory with tracemalloc, heap dumps or process metrics first.", "Prefer generators, streaming and bounded buffers for large data sets.", "Release references, close resources and bound caches explicitly."],
                ["Do not add __slots__ or manual pooling unless measurement justifies the readability trade-off."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-static-analysis",
                "Python Static Analysis, Typing & Formatting",
                "Interprets and resolves Python syntax, Ruff, mypy/pyright and pyflakes diagnostics; configures pyproject/ruff/mypy settings; manages suppressions and formatting without hiding real defects.",
                ["python", "static-analysis", "diagnostics", "linting", "typing"],
                ["Fix Python syntax or Ruff diagnostics in a project", "Configure mypy/pyright strictness", "Investigate an unused import or type error", "Review noqa and type: ignore suppressions"],
                ["Read the diagnostic code, severity and source context before changing code.", "Fix root causes; suppress narrowly with rationale and an error code.", "Run the repository's formatter, linter and type checker to verify changes."],
                ["Use the compiler/interpreter, linters and formatters already configured instead of adding duplicate tools."],
                [],
                DiagnosticCapabilities.Concat(AnalysisCapabilities).ToArray(),
                []),

            Define(
                "python-code-quality",
                "Python Code Quality & Maintainability",
                "Uses code smells and complexity indicators as investigation prompts rather than mandates: large classes/functions, deep nesting, long parameter lists, god objects, feature envy, primitive obsession, dead code and over-engineered metaprogramming.",
                ["python", "quality", "code-quality", "refactoring", "maintainability"],
                ["Review a large Python class for maintainability problems", "Decide whether a long function needs refactoring", "Find dead code and excessive coupling in a Python project"],
                ["Treat metrics and smells as signals to inspect, not automatic refactor instructions.", "Prioritise changes that improve comprehension or reduce real risk.", "Preserve behaviour with tests and avoid cosmetic churn."],
                ["A cohesive straightforward function can be long; splitting it into many tiny helpers may hurt comprehension."],
                [],
                AnalysisCapabilities.Concat(DiagnosticCapabilities).Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "python-security",
                "Python Security & Defensive Programming",
                "Secure Python implementation: input validation, trust boundaries, SQL/command/template injection, eval/exec, pickle/deserialization, path traversal, YAML/XML safety, secrets handling, crypto and dependency risk.",
                ["python", "security", "defensive-programming"],
                ["Review a Python endpoint for input validation and injection risks", "Check subprocess and path handling for injection or traversal", "Review secrets, auth, pickle and YAML handling"],
                ["Validate at trust boundaries and use safe APIs such as parameterised SQL and subprocess argument lists.", "Apply least privilege and avoid leaking internals in errors or logs.", "Avoid insecure deserialization and custom crypto; check dependency versions and lockfiles."],
                ["Security review requires knowing the threat model and trust boundaries; do not assume every internal function needs hardening."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "python-build-and-ci",
                "Python Build, Packaging, CI & Quality Gates",
                "Practical Python build and verification pipelines: virtual environment setup, dependency locking, formatting/linting, type checks, tests, package builds, installed-package smoke tests, version matrix and CI caching.",
                ["python", "build", "ci", "packaging", "quality-gates"],
                ["Prepare a Python release verification pipeline", "Review CI steps for a Python package", "Add lint, type check and pytest steps to a Python project"],
                ["Inspect existing CI, package manager, lockfile, pyproject build backend and scripts first.", "Run the repository's real lint, type check, test and build commands in a deterministic order.", "Gate on actionable failures and avoid adding redundant tools."],
                ["Respect repository-specific build scripts and only add gates that match project requirements."],
                [],
                DiagnosticCapabilities.Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "python-technical-debt",
                "Python Technical Debt & Refactoring Strategy",
                "Managing Python technical debt deliberately: distinguishing intentional trade-offs from accidental complexity, prioritising by impact and risk, incremental refactoring, regression protection, typing adoption and deprecating APIs safely.",
                ["python", "refactoring", "technical-debt", "maintenance"],
                ["Plan a safe refactoring sequence for a legacy Python module", "Prioritise technical debt in a Python codebase", "Modernise a deprecated Python API without breaking callers"],
                ["Assess blast radius and establish regression tests before changing risky code.", "Refactor in small verifiable steps and preserve compatibility where required.", "Document intentional compromises and deferred work."],
                ["Prefer targeted improvements over large rewrites unless the current design is demonstrably unmaintainable."],
                [],
                AnalysisCapabilities.Concat(DiagnosticCapabilities).Concat(EditCapabilities).ToArray(),
                [])
        ];

        internal static IReadOnlyList<string> SkillIds { get; } = Definitions.Select(definition => definition.Id).ToArray();

        internal static IReadOnlyList<SkillDescriptor> DescribeAll()
        {
            var assembly = typeof(PythonSkillCatalog).Assembly;
            return Definitions.Select(definition => Describe(definition, assembly)).ToList();
        }

        internal static SkillDescriptor Describe(string id)
        {
            var definition = Definitions.FirstOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
            if (definition is null)
            {
                throw new KeyNotFoundException($"Unknown Python skill '{id}'.");
            }

            return Describe(definition, typeof(PythonSkillCatalog).Assembly);
        }

        private static SkillDescriptor Describe(PythonSkillDefinition definition, Assembly assembly)
        {
            return new SkillDescriptor
            {
                Id = definition.Id,
                Name = definition.Name,
                Description = definition.Description,
                Instructions = LoadInstructions(definition, assembly),
                Version = SkillVersion,
                Prerequisites = definition.Prerequisites,
                RequiredCapabilities = definition.RequiredCapabilities,
                RecommendedCapabilities = definition.RecommendedCapabilities,
                Categories = definition.Categories,
                FileTypes = PythonFileTypes,
                Examples = definition.Examples,
                WorkflowGuidance = definition.WorkflowGuidance,
                Dependencies = definition.Dependencies
            };
        }

        private static string LoadInstructions(PythonSkillDefinition definition, Assembly assembly)
        {
            var resourceName = ResourcePrefix + definition.Id + ".md";
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded skill content '{resourceName}' was not found.");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd().Trim();
        }

        private static PythonSkillDefinition Define(
            string id,
            string name,
            string description,
            IReadOnlyList<string> categories,
            IReadOnlyList<string> examples,
            IReadOnlyList<string> workflowGuidance,
            IReadOnlyList<string> prerequisites,
            IReadOnlyList<string> requiredCapabilities,
            IReadOnlyList<string> recommendedCapabilities,
            IReadOnlyList<string> dependencies)
        {
            return new PythonSkillDefinition(
                id,
                name,
                description,
                categories,
                examples,
                workflowGuidance,
                prerequisites,
                requiredCapabilities,
                recommendedCapabilities,
                dependencies);
        }
    }
}
