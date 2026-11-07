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
                var importer = TryCreate(type);

                if(importer is not null && !importers.Any(known => string.Equals(known.Name, importer.Name,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    importers.Add(importer);
                }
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
        catch(BadImageFormatException)
        {
            return [];
        }
        catch(IOException)
        {
            return [];
        }
        catch(ReflectionTypeLoadException)
        {
            return [];
        }
    }

    private static bool IsImporterType(Type type)
    {
        return typeof(ISkillImporter).IsAssignableFrom(type)
            && type is { IsClass: true, IsAbstract: false, IsPublic: true }
            && type.GetConstructor(Type.EmptyTypes) is not null;
    }

    private static ISkillImporter? TryCreate(Type type)
    {
        try
        {
            return (ISkillImporter)Activator.CreateInstance(type)!;
        }
        catch(TargetInvocationException)
        {
            return null;
        }
    }
}
