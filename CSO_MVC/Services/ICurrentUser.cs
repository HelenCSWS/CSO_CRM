using CSO_MVC.Models;

namespace CSO_MVC.Services;

public interface ICurrentUser
{
    AppUser? User { get; }
}
