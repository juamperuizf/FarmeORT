namespace ImporterContract;

/// <summary>
/// A skill as read from the source. The host decides whether it is valid.
/// </summary>
/// <param name="Position">The one-based position of the record in the source.</param>
/// <param name="Code">The skill code.</param>
/// <param name="Name">The skill name.</param>
/// <param name="Description">The skill description.</param>
/// <param name="Category">The skill category.</param>
/// <param name="Difficulty">The skill difficulty.</param>
public record ImportedSkill(int Position, string Code, string Name, string Description, string Category,
    int Difficulty);
