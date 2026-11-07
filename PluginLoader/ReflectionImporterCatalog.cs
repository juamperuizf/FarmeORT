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
            foreach(var type in LoadImporterTypes(file))
            {
                importers.Add((ISkillImporter)Activator.CreateInstance(type)!);
            }
        }

        return importers;
    }

    private static IReadOnlyList<Type> LoadImporterTypes(string file)
    {
        try
        {
            return Assembly.LoadFrom(file).GetTypes().Where(IsImporterType).ToList();
        }
        catch(Exception exception) when (exception is BadImageFormatException or FileLoadException
            or FileNotFoundException or ReflectionTypeLoadException)
        {
            return [];
        }
    }

    private static bool IsImporterType(Type type)
    {
        return typeof(ISkillImporter).IsAssignableFrom(type) && type is { IsClass: true, IsAbstract: false, IsPublic: true };
    }
}
