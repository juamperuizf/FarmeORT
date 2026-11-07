using Models;

namespace IBusinessLogic;

public interface ISkillImportService
{
    IReadOnlyList<ImporterResponse> GetImporters();
}
