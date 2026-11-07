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

    public (ImportSkillsResponse? Response, Notification Notification) Import(string importerName,
        ImportSkillsRequest request)
    {
        var importer = importerCatalog.GetImporters()
            .FirstOrDefault(candidate => string.Equals(candidate.Name, importerName,
                StringComparison.OrdinalIgnoreCase));

        if(importer is null)
        {
            var notification = new Notification();
            notification.AddError("Importer was not found.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        var values = request.Values ?? new Dictionary<string, string>();
        var missing = importer.Parameters.Where(parameter => parameter.IsRequired &&
            string.IsNullOrWhiteSpace(values.GetValueOrDefault(parameter.Name))).ToList();

        if(missing.Count > 0)
        {
            var validation = new Notification();
            missing.ForEach(parameter => validation.AddError($"Parameter '{parameter.Name}' is required."));
            return (null, validation);
        }

        _ = skillService;
        throw new NotImplementedException();
    }

    private static ImporterResponse ToResponse(ISkillImporter importer)
    {
        var parameters = importer.Parameters.Select(parameter => new ImporterParameterResponse(parameter.Name,
            parameter.Label, parameter.Type.ToString(), parameter.IsRequired)).ToList();
        return new ImporterResponse(importer.Name, parameters);
    }
}
