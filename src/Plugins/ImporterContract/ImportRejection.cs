namespace ImporterContract;

/// <summary>
/// A record of the source that the importer could not understand.
/// </summary>
/// <param name="Position">The one-based position of the record in the source.</param>
/// <param name="Reason">Why the record could not be read.</param>
public record ImportRejection(int Position, string Reason);
