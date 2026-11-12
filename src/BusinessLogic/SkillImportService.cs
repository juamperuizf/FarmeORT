using Domain.Shared.Validation;
using IBusinessLogic;
using ImporterContract;
using Models;

namespace BusinessLogic;

public class SkillImportService(IImporterCatalog importerCatalog, ISkillService skillService) : ISkillImportService
{
    public IReadOnlyList<ImporterResponse> GetImporters()
    {
        return importerCatalog.GetImporters().Select(ToResponse).ToList();
    }

    public (ImportSkillsResponse? Response, Notification Notification) Import(Guid actorId, string importerName,
        ImportSkillsRequest request)
    {
        var importer = importerCatalog.GetImporters()
            .FirstOrDefault(candidate => string.Equals(candidate.Name, importerName,
                StringComparison.OrdinalIgnoreCase));

        if(importer is null)
        {
            var notification = new Notification();
            notification.AddError("No se encontró el importador.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        var values = request.Values ?? new Dictionary<string, string>();
        var missing = importer.Parameters.Where(parameter => parameter.IsRequired &&
            string.IsNullOrWhiteSpace(values.GetValueOrDefault(parameter.Name))).ToList();

        if(missing.Count > 0)
        {
            var validation = new Notification();
            missing.ForEach(parameter => validation.AddError($"El parámetro '{parameter.Name}' es obligatorio."));
            return (null, validation);
        }

        ImportReadResult read;

        try
        {
            read = importer.Read(values);
        }
        catch(ImportSourceException exception)
        {
            var unreadable = new Notification();
            unreadable.AddError(exception.Message);
            return (null, unreadable);
        }

        var imported = 0;
        var rejected = read.Rejections
            .Select(rejection => new RejectedSkillResponse(rejection.Position, null, rejection.Reason)).ToList();

        foreach(var skill in read.Skills)
        {
            var (_, creation) = skillService.CreateImportedSkill(actorId, new CreateSkillRequest(skill.Code,
                skill.Name, skill.Description, skill.Category, skill.Difficulty), importer.Name);

            if(creation.HasErrors)
            {
                rejected.Add(new RejectedSkillResponse(skill.Position, skill.Code,
                    string.Join(" ", creation.Errors.Select(error => error.Message))));
            }
            else
            {
                imported++;
            }
        }

        var ordered = rejected.OrderBy(rejection => rejection.Position).ToList();
        return (new ImportSkillsResponse(imported, ordered), new Notification());
    }

    private static ImporterResponse ToResponse(ISkillImporter importer)
    {
        var parameters = importer.Parameters.Select(parameter => new ImporterParameterResponse(parameter.Name,
            parameter.Label, parameter.Type.ToString(), parameter.IsRequired)).ToList();
        return new ImporterResponse(importer.Name, parameters);
    }
}
