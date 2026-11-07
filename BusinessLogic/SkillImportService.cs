using Domain.Shared.Validation;
using IBusinessLogic;
using Models;

namespace BusinessLogic;

public class SkillImportService(IImporterCatalog importerCatalog, ISkillService skillService) : ISkillImportService
{
    public IReadOnlyList<ImporterResponse> GetImporters()
    {
        importerCatalog.GetImporters();
        return [];
    }

    public (ImportSkillsResponse? Response, Notification Notification) Import(string importerName,
        ImportSkillsRequest request)
    {
        _ = skillService;
        throw new NotImplementedException();
    }
}
