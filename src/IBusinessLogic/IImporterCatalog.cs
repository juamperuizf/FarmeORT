using ImporterContract;

namespace IBusinessLogic;

public interface IImporterCatalog
{
    IReadOnlyList<ISkillImporter> GetImporters();
}
