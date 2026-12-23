using System.Collections.Generic;
using AioMcp.Plugins.CodeIntelligence.Sdk.Files;

namespace AioMcp.Plugins.CodeIntelligence.Python
{
    /// <summary>Advertises Python source file extensions supported by this module.</summary>
    public sealed class PythonFileExtensionHandler : ILanguageFileExtensionHandler
    {
        /// <summary>Gets the stable language identifier used in Python event names.</summary>
        public string LanguageId => "python";

        /// <summary>Returns the Python file extension patterns handled by this module.</summary>
        /// <returns>The extensions <c>.py</c>, <c>.pyi</c> and <c>.pyw</c>.</returns>
        public IReadOnlyList<string> GetSupportedExtensions() => [".py", ".pyi", ".pyw"];
    }
}
