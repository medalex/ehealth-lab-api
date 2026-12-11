using EHealth.Lab.Data;
using Microsoft.EntityFrameworkCore;

namespace EHealth.Lab.Endpoints;

// Lab analyses given out to outside requesters, only with an MFSSIA access token (see MfssiaAccessToken).
// Same contract as the Lab mocks of the agent evaluation: GET /lab-analyses?patientDid=...
public static class ExternalAccessEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/lab-analyses", async (string patientDid, HttpContext http, AppDbContext db, IConfiguration config) =>
            {
                if (MfssiaAccessToken.Refuse(http, patientDid) is { } refused) return refused;
                if (!MfssiaAccessToken.TryPatientId(patientDid, out var patientId))
                    return Results.NotFound(new { error = "unknown_patient", patientDid });

                var results = await db.LabResults
                    .Where(r => r.PatientId == patientId)
                    .OrderByDescending(r => r.MeasuredAt)
                    .ToListAsync();

                return Results.Ok(MfssiaAccessToken.Response(config, patientDid, results.Select(r => (object)new
                {
                    type = "lab_result",
                    metric = r.Metric,
                    value = r.Value,
                    unit = r.Unit,
                    loincCode = r.LoincCode,
                    recordTime = MfssiaAccessToken.Iso(r.MeasuredAt),
                })));
            })
            .RequireAuthorization(MfssiaAccessToken.Policy)
            .WithTags("External access (MFSSIA access token)");
    }
}
