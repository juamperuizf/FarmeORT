namespace ImporterContract;

/// <summary>
/// Thrown by an importer when the source as a whole cannot be read, for example a missing or malformed file.
/// </summary>
public class ImportSourceException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ImportSourceException"/> class.
    /// </summary>
    /// <param name="message">What is wrong with the source.</param>
    public ImportSourceException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ImportSourceException"/> class.
    /// </summary>
    /// <param name="message">What is wrong with the source.</param>
    /// <param name="innerException">The error that caused it.</param>
    public ImportSourceException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
