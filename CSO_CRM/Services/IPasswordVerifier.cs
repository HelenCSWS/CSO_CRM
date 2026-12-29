namespace CSO_CRM.Services;

public interface IPasswordVerifier
{
    bool Verify(string suppliedPassword, string storedPassword);
}
