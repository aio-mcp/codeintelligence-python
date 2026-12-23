using AioMcp.Plugins.CodeIntelligence.Sdk.Files;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Python.Tests
{
    /// <summary>Verifies Python language identity published to the Code Intelligence event bridge.</summary>
    public sealed class PythonEventTests
    {
        /// <summary>Verifies the handler advertises its language id and extensions.</summary>
        [Fact]
        public void File_extension_handler_exposes_python_language_id()
        {
            var handler = new PythonFileExtensionHandler();

            ILanguageFileExtensionHandler languageHandler = handler;
            Assert.Equal("python", languageHandler.LanguageId);
            Assert.Equal([".py", ".pyi", ".pyw"], handler.GetSupportedExtensions());
        }
    }
}
