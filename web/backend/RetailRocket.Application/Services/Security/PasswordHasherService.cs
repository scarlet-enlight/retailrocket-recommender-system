using Isopoh.Cryptography.Argon2;
using RetailRocket.Application.Interfaces.Services.Security;

namespace RetailRocket.Application.Services.Security;

public class PasswordHasherService : IPasswordHasherService
{
    public string Hash(string password) => 
        Argon2.Hash(password);
    
    public bool Verify(string hash, string password) =>
        Argon2.Verify(hash, password);
}