using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Entities;

// Her adımda kim, neden, hangi kanıtla karar verdi
public record Decision(
    CaseStatus NewStatus,
    string Employee,
    string Reason,
    DateTime DecidedAt,
    string? Evidence = null);
