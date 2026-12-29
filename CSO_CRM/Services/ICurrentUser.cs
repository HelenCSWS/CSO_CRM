using CSO_CRM.Models;

namespace CSO_CRM.Services;

public interface ICurrentUser
{
    AppUser? User { get; }
}
