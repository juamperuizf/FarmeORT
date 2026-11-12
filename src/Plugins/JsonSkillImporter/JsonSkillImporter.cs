using System.Text.Json;
using ImporterContract;

namespace JsonSkillImporter;

public class JsonImporter : ISkillImporter
{
    private const string PathParameter = "path";

    public string Name => "json";

    public IReadOnlyList<ImporterParameter> Parameters =>
        [new ImporterParameter(PathParameter, "JSON file path", ParameterType.FilePath, true)];

    public ImportReadResult Read(IReadOnlyDictionary<string, string> parameterValues)
    {
        var path = parameterValues[PathParameter];
        var records = ReadRecords(path);
        var skills = new List<ImportedSkill>();
        var rejections = new List<ImportRejection>();

        for(var index = 0; index < records.Count; index++)
        {
            var position = index + 1;
            var problems = new List<string>();
            var skill = ReadSkill(records[index], position, problems);

            if(skill is null)
            {
                rejections.Add(new ImportRejection(position, string.Join(" ", problems)));
            }
            else
            {
                skills.Add(skill);
            }
        }

        return new ImportReadResult(skills, rejections);
    }

    private static List<JsonElement> ReadRecords(string path)
    {
        var content = ReadFile(path);

        try
        {
            using var document = JsonDocument.Parse(content);

            if(document.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new ImportSourceException("El documento JSON debe ser un arreglo de skills.");
            }

            return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
        }
        catch(JsonException exception)
        {
            throw new ImportSourceException("El archivo no es un JSON válido.", exception);
        }
    }

    private static string ReadFile(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch(SystemException exception)
        {
            throw new ImportSourceException($"No se pudo leer el archivo '{path}'.", exception);
        }
    }

    private static ImportedSkill? ReadSkill(JsonElement record, int position, List<string> problems)
    {
        if(record.ValueKind != JsonValueKind.Object)
        {
            problems.Add("El registro debe ser un objeto JSON.");
            return null;
        }

        var code = ReadText(record, "code", problems);
        var name = ReadText(record, "name", problems);
        var description = ReadText(record, "description", problems);
        var category = ReadText(record, "category", problems);
        var difficulty = ReadNumber(record, "difficulty", problems);

        return problems.Count > 0
            ? null
            : new ImportedSkill(position, code!, name!, description!, category!, difficulty!.Value);
    }

    private static string? ReadText(JsonElement record, string field, List<string> problems)
    {
        if(record.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        problems.Add($"El campo '{field}' falta o no es texto.");
        return null;
    }

    private static int? ReadNumber(JsonElement record, string field, List<string> problems)
    {
        if(record.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt32(out var number))
        {
            return number;
        }

        problems.Add($"El campo '{field}' falta o no es un número entero.");
        return null;
    }
}
