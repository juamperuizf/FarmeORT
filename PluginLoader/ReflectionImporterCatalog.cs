using IBusinessLogic;
using ImporterContract;

namespace PluginLoader;

public class ReflectionImporterCatalog(string pluginsDirectory) : IImporterCatalog
{
    public IReadOnlyList<ISkillImporter> GetImporters()
    {
        _ = pluginsDirectory;
        return [];
    }
}
