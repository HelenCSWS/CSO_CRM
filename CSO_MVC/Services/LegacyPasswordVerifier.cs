using System.Security.Cryptography;
using System.Text;

namespace CSO_MVC.Services;

// The existing PHP application stores userpass as plain text. Keep that legacy
// comparison isolated here so a future password migration changes one service.
public sealed class LegacyPasswordVerifier : IPasswordVerifier
{
    public bool Verify(string suppliedPassword, string storedPassword)
    {
        var supplied = Encoding.UTF8.GetBytes(suppliedPassword);
        var stored = Encoding.UTF8.GetBytes(storedPassword);
        return CryptographicOperations.FixedTimeEquals(supplied, stored);
    }
}
