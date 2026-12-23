using AIO.Sdk;
using AioMcp.Plugins.CodeIntelligence.Python.Capabilities;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Python.Tests
{
    /// <summary>Verifies the Python engineering skills are registered, metadata-rich and individually loadable.</summary>
    public sealed class PythonSkillTests
    {
        private static readonly string[] ExpectedSkillIds =
        [
            "python-engineering", "python-solid", "python-dry", "python-kiss", "python-yagni",
            "python-architecture", "python-project-structure", "python-api-design",
            "python-language-and-types", "python-collections-and-iterators", "python-errors-and-resources",
            "python-async", "python-concurrency", "python-dependency-management", "python-testing",
            "python-performance", "python-memory-management", "python-static-analysis",
            "python-code-quality", "python-security", "python-build-and-ci", "python-technical-debt"
        ];

        /// <summary>Verifies the plugin registers every skill and both language-specific capabilities.</summary>
        [Fact]
        public void Plugin_configure_registers_python_skills_category_and_capabilities()
        {
            var builder = new PluginBuilder();
            new PythonPlugin().Configure(builder);

            Assert.Equal(ExpectedSkillIds.Length, builder.Skills.Count);
            var ids = builder.Skills.Select(item => item.Descriptor.Id).OrderBy(id => id).ToList();
            Assert.Equal(ExpectedSkillIds.OrderBy(id => id).ToList(), ids);

            var category = Assert.Single(builder.Categories).Descriptor;
            Assert.Equal("software.python-engineering", category.Id);
            Assert.Contains("python", category.Tags);
            foreach (var id in ExpectedSkillIds)
            {
                Assert.Contains(id, category.Skills);
            }

            var capabilityIds = builder.Capabilities.Select(item => item.Descriptor.Id).ToList();
            Assert.Contains(PythonProjectInspectCapability.CapabilityId, capabilityIds);
            Assert.Contains(PythonDiagnosticsCapability.CapabilityId, capabilityIds);
        }

        /// <summary>Verifies each skill has practical content, discovery metadata and Python task triggers.</summary>
        [Fact]
        public void Every_skill_has_practical_guidance_and_discovery_metadata()
        {
            var builder = new PluginBuilder();
            new PythonPlugin().Configure(builder);

            foreach (var registration in builder.Skills)
            {
                var skill = registration.Descriptor;
                Assert.False(string.IsNullOrWhiteSpace(skill.Name), skill.Id);
                Assert.True(skill.Description.Length > 60, $"{skill.Id} description is too short.");
                Assert.True(skill.Instructions.Length > 1000, $"{skill.Id} instructions are too short.");
                Assert.Contains("## ", skill.Instructions);
                Assert.Contains("Validat", skill.Instructions, StringComparison.OrdinalIgnoreCase);
                Assert.NotEmpty(skill.Categories);
                Assert.Contains("python", skill.Categories);
                Assert.Contains(".py", skill.FileTypes);
                Assert.NotEmpty(skill.Examples);
                Assert.NotEmpty(skill.WorkflowGuidance);
            }
        }
    }
}
