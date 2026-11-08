namespace ImporterContract;

/// <summary>
/// Reads skills from an external source. Implementations live in their own assembly, which is copied to the
/// plugins folder and discovered at runtime; the assembly only needs to reference this contract.
/// </summary>
public interface ISkillImporter
{
    /// <summary>
    /// Gets the name that identifies the importer. It must be unique among the loaded importers.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the parameters the importer needs, so a form can be built from them without knowing the importer.
    /// </summary>
    IReadOnlyList<ImporterParameter> Parameters { get; }

    /// <summary>
    /// Reads the source described by the parameter values.
    /// </summary>
    /// <param name="parameterValues">The value of each declared parameter, by parameter name.</param>
    /// <returns>The skills that could be read and the records that could not be understood.</returns>
    /// <exception cref="ImportSourceException">The source as a whole could not be read.</exception>
    ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues);
}
