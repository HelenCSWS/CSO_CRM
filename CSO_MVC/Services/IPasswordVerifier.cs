namespace CSO_MVC.Services;

public interface IPasswordVerifier
{
    bool Verify(string suppliedPassword, string storedPassword);
}
