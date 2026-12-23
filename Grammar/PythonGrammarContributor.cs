using AioMcp.Plugins.CodeIntelligence.Sdk.Grammar;

namespace AioMcp.Plugins.CodeIntelligence.Python
{
    /// <summary>
    /// Declarative Python grammar covering decorators, classes, nested classes, functions, async
    /// functions, methods, constructors, destructors, properties, typed/default/variadic parameters,
    /// fields, variables, constants and type alias statements.
    /// </summary>
    public sealed class PythonGrammarContributor : IGrammarContributor
    {
        /// <summary>Registers the Python root document grammar with the grammar engine.</summary>
        /// <param name="engine">The system-provided grammar rule engine.</param>
        public void RegisterGrammar(IGrammarEngine engine)
        {
            new PythonGrammarBuilder(engine).RegisterDocument();
        }
    }
}
