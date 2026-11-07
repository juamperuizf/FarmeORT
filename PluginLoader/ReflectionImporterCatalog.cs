using System.Reflection;
using IBusinessLogic;
using ImporterContract;

namespace PluginLoader;

public class ReflectionImporterCatalog(string pluginsDirectory) : IImporterCatalog
{
    public IReadOnlyList<ISkillImporter> GetImporters()
    {
        var importers = new List<ISkillImporter>();

        if(!Directory.Exists(pluginsDirectory))
        {
            return importers;
        }

        foreach(var file in Directory.GetFiles(pluginsDirectory, "*.dll").Order())
        {
            var assembly = Assembly.LoadFrom(file);
            var importerTypes = assembly.GetTypes()
                .Where(type => typeof(ISkillImporter).IsAssignableFrom(type) && type.IsClass);

            foreach(var type in importerTypes)
            {
                importers.Add((ISkillImporter)Activator.CreateInstance(type)!);
            }
        }

        return importers;
    }
}
