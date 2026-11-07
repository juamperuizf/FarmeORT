using System.Xml;
using System.Xml.Linq;
using ImporterContract;

namespace XmlImporter;

public class XmlSkillImporter : ISkillImporter
{
    private const string PathParameter = "path";
    private const string RootElement = "skills";
    private const string RecordElement = "skill";

    public string Name => "xml";

    public IReadOnlyList<ImporterParameter> Parameters =>
        [new ImporterParameter(PathParameter, "XML file path", ParameterType.FilePath, true)];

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

    private static List<XElement> ReadRecords(string path)
    {
        var document = LoadDocument(path);

        if(document.Root?.Name.LocalName != RootElement)
        {
            throw new ImportSourceException($"The XML root element must be '{RootElement}'.");
        }

        return document.Root.Elements().ToList();
    }

    private static XDocument LoadDocument(string path)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };

        try
        {
            using var reader = XmlReader.Create(path, settings);
            return XDocument.Load(reader);
        }
        catch(XmlException exception)
        {
            throw new ImportSourceException("The file is not valid XML.", exception);
        }
        catch(Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException)
        {
            throw new ImportSourceException($"The file '{path}' could not be read.", exception);
        }
    }

    private static ImportedSkill? ReadSkill(XElement record, int position, List<string> problems)
    {
        if(record.Name.LocalName != RecordElement)
        {
            problems.Add($"The element '{record.Name.LocalName}' is not a '{RecordElement}'.");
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

    private static string? ReadText(XElement record, string field, List<string> problems)
    {
        var value = record.Element(field)?.Value.Trim();

        if(string.IsNullOrEmpty(value))
        {
            problems.Add($"Element '{field}' is missing or is empty.");
            return null;
        }

        return value;
    }

    private static int? ReadNumber(XElement record, string field, List<string> problems)
    {
        if(int.TryParse(record.Element(field)?.Value.Trim(), out var number))
        {
            return number;
        }

        problems.Add($"Element '{field}' is missing or is not a whole number.");
        return null;
    }
}
