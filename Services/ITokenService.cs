using HospitalManagementAPI.Models;

namespace HospitalManagementAPI.Services
{
    public interface ITokenService
    {
        string GenerateToken(ApplicationUser user);
    }
}
