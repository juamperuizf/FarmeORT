using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface ISkillImportService
{
    IReadOnlyList<ImporterResponse> GetImporters();

    (ImportSkillsResponse? Response, Notification Notification) Import(string importerName,
        ImportSkillsRequest request);
}
