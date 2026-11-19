namespace Models;

public class ImportSkillsResponse(int imported, IReadOnlyList<RejectedSkillResponse> rejected)
{
    public int Imported { get; } = imported;

    public IReadOnlyList<RejectedSkillResponse> Rejected { get; } = rejected;
}
