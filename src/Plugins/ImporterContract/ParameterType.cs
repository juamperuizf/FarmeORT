namespace ImporterContract;

/// <summary>
/// The kinds of parameter value an importer can ask for.
/// </summary>
public enum ParameterType
{
    /// <summary>
    /// Free text.
    /// </summary>
    Text,

    /// <summary>
    /// The path of a file that the server can read.
    /// </summary>
    FilePath,
}
