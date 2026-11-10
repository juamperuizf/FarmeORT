using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface ISkillImportService
{
    IReadOnlyList<ImporterResponse> GetImporters();

    (ImportSkillsResponse? Response, Notification Notification) Import(Guid actorId, string importerName,
        ImportSkillsRequest request);
}
