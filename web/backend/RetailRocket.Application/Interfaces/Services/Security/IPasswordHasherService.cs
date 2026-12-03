namespace RetailRocket.Application.Interfaces.Services.Security;

public interface IPasswordHasherService
{
    public string Hash(string password);
    public bool Verify(string hash, string password);
}