namespace ImporterContract;

/// <summary>
/// What an importer found in its source.
/// </summary>
/// <param name="Skills">The records that could be read as skills.</param>
/// <param name="Rejections">The records that could not be understood.</param>
public record ImportReadResult(IReadOnlyList<ImportedSkill> Skills, IReadOnlyList<ImportRejection> Rejections);
