using CMMC.Domain;

namespace CMMC.API;

internal sealed record SystemStatusResponse(
    Availability Api,
    Availability Database,
    Availability Overall,
    DateTimeOffset CheckedAtUtc);
