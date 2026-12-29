namespace CSO_CRM.Models;

public sealed record AppUser(
    int UserId,
    string Username,
    string FirstName,
    string? LastName,
    int UserLevelId,
    int ProvinceId
    );
