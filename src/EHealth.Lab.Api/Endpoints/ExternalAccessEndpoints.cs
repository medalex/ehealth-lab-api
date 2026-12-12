using EHealth.Lab.Data;
using Microsoft.EntityFrameworkCore;

namespace EHealth.Lab.Endpoints;

// GET /records for outside requesters (see ExternalRecords). The lab keeps lab results; it holds no allergy
// or note, so it states their absence.
public static class ExternalAccessEndpoints
{
    public static void Map(WebApplication app) => ExternalRecords.Map(app, async (services, type, patientId, metric, start, end) =>
    {
        if (type != "lab_result") return [];

        var query = services.GetRequiredService<AppDbContext>().LabResults.Where(r => r.PatientId == patientId);
        if (metric is not null) query = query.Where(r => r.Metric == metric);
        if (start is { } s) query = query.Where(r => r.MeasuredAt >= s);
        if (end is { } e) query = query.Where(r => r.MeasuredAt <= e);

        return (await query.ToListAsync())
            .Select(r => (r.MeasuredAt, (object)new
            {
                id = r.Id,
                type = "lab_result",
                metric = r.Metric,
                value = r.Value,
                unit = r.Unit,
                loincCode = r.LoincCode,
                recordTime = MfssiaAccessToken.Iso(r.MeasuredAt),
            }))
            .ToList();
    });
}
