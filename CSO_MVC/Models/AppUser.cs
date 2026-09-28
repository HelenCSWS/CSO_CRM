namespace CSO_MVC.Models;

public sealed record AppUser(
    int UserId,
    string Username,
    string FirstName,
    string? LastName,
    int UserLevelId,
    int ProvinceId
    );
