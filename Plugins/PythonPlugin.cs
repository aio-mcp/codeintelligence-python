using System.Linq;
using AIO.Sdk;
using AIO.Sdk.Categories;
using AioMcp.Plugins.CodeIntelligence.Python.Capabilities;
using AioMcp.Plugins.CodeIntelligence.Python.Skills;

namespace AioMcp.Plugins.CodeIntelligence.Python
{
    /// <summary>
    /// AIO MCP plugin entry point for the Python language module. Registers the Python engineering
    /// skills, Python project/diagnostic capabilities and leaves syntax/grammar/file contributors
    /// for Code Intelligence to discover from this assembly.
    /// </summary>
    public sealed class PythonPlugin : IAioPlugin
    {
        /// <summary>
        /// Registers the Python engineering category, skills and language-specific capabilities.
        /// </summary>
        /// <param name="builder">The host plugin builder.</param>
        public void Configure(IPluginBuilder builder)
        {
            var skills = PythonSkillCatalog.DescribeAll();
            builder
                .AddCategory(new TaskCategoryDescriptor
                {
                    Id = "software.python-engineering",
                    Name = "Python Engineering",
                    Description =
                        "Professional Python engineering guidance and language tooling: design principles, architecture, typing, testing, diagnostics, performance, security and build practices.",
                    Tags =
                    [
                        "python", "pip", "uv", "poetry", "engineering", "solid", "dry", "kiss", "yagni",
                        "architecture", "testing", "performance", "static-analysis", "security", "refactoring"
                    ],
                    Capabilities =
                    [
                        "codeintelligence.file.tokens",
                        "codeintelligence.symbol.search",
                        "codeintelligence.symbol.read",
                        "codeintelligence.symbol.context",
                        "codeintelligence.code.edit",
                        PythonProjectInspectCapability.CapabilityId,
                        PythonDiagnosticsCapability.CapabilityId
                    ],
                    Skills = skills.Select(skill => skill.Id).ToList(),
                    Examples =
                    [
                        "Refactor a Python class with multiple responsibilities",
                        "Review Ruff, mypy and Python compiler diagnostics",
                        "Investigate a slow Python function and memory growth",
                        "Plan unit and integration tests for a Python service",
                        "Prepare a Python package release quality gate"
                    ]
                })
                .AddCapability<PythonProjectInspectCapability>()
                .AddCapability<PythonDiagnosticsCapability>();

            foreach (var skill in skills)
            {
                builder.AddSkill(skill);
            }
        }
    }
}
