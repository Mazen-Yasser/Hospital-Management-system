using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalManagementAPI.Data;
using HospitalManagementAPI.DTOs;
using HospitalManagementAPI.Models;
using HospitalManagementAPI.Services;

namespace HospitalManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ITokenService _tokenService;
        private readonly ApplicationDbContext _context;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITokenService tokenService,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _context = context;
        }

        [HttpPost("register/doctor")]
        public async Task<ActionResult<AuthResponseDto>> RegisterDoctor(RegisterDoctorDto registerDto)
        {
            if (await _userManager.FindByEmailAsync(registerDto.Email) != null)
            {
                return BadRequest("Email is already registered");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Create Doctor entity
                var doctor = new Doctor
                {
                    FullName = registerDto.FullName,
                    Specialization = registerDto.Specialization,
                    Email = registerDto.Email,
                    PhoneNumber = registerDto.PhoneNumber,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password)
                };

                _context.Doctors.Add(doctor);
                await _context.SaveChangesAsync();

                // Create ApplicationUser
                var user = new ApplicationUser
                {
                    UserName = registerDto.Email,
                    Email = registerDto.Email,
                    FullName = registerDto.FullName,
                    UserType = "Doctor",
                    DoctorId = doctor.DoctorId,
                    PhoneNumber = registerDto.PhoneNumber
                };

                var result = await _userManager.CreateAsync(user, registerDto.Password);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(result.Errors);
                }

                await _userManager.AddToRoleAsync(user, "Doctor");
                await transaction.CommitAsync();

                var token = _tokenService.GenerateToken(user);
                return Ok(new AuthResponseDto
                {
                    Token = token,
                    UserType = user.UserType,
                    FullName = user.FullName,
                    Email = user.Email,
                    DoctorId = user.DoctorId,
                    Expiration = DateTime.UtcNow.AddDays(7)
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "An error occurred while registering the doctor");
            }
        }

        [HttpPost("register/patient")]
        public async Task<ActionResult<AuthResponseDto>> RegisterPatient(RegisterPatientDto registerDto)
        {
            if (await _userManager.FindByEmailAsync(registerDto.Email) != null)
            {
                return BadRequest("Email is already registered");
            }

            // Verify doctor exists
            var doctorExists = await _context.Doctors.AnyAsync(d => d.DoctorId == registerDto.DoctorId);
            if (!doctorExists)
            {
                return BadRequest("Invalid doctor ID");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Create Patient entity
                var patient = new Patient
                {
                    FullName = registerDto.FullName,
                    DateOfBirth = registerDto.DateOfBirth,
                    Email = registerDto.Email,
                    PhoneNumber = registerDto.PhoneNumber,
                    DoctorId = registerDto.DoctorId,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password)
                };

                _context.Patients.Add(patient);
                await _context.SaveChangesAsync();

                // Create ApplicationUser
                var user = new ApplicationUser
                {
                    UserName = registerDto.Email,
                    Email = registerDto.Email,
                    FullName = registerDto.FullName,
                    UserType = "Patient",
                    PatientId = patient.PatientId,
                    PhoneNumber = registerDto.PhoneNumber
                };

                var result = await _userManager.CreateAsync(user, registerDto.Password);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(result.Errors);
                }

                await _userManager.AddToRoleAsync(user, "Patient");
                await transaction.CommitAsync();

                var token = _tokenService.GenerateToken(user);
                return Ok(new AuthResponseDto
                {
                    Token = token,
                    UserType = user.UserType,
                    FullName = user.FullName,
                    Email = user.Email,
                    PatientId = user.PatientId,
                    Expiration = DateTime.UtcNow.AddDays(7)
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "An error occurred while registering the patient");
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto loginDto)
        {
            var user = await _userManager.FindByEmailAsync(loginDto.Email);
            if (user == null)
            {
                return Unauthorized("Invalid email or password");
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, loginDto.Password, false);
            if (!result.Succeeded)
            {
                return Unauthorized("Invalid email or password");
            }

            var token = _tokenService.GenerateToken(user);
            return Ok(new AuthResponseDto
            {
                Token = token,
                UserType = user.UserType,
                FullName = user.FullName,
                Email = user.Email,
                DoctorId = user.DoctorId,
                PatientId = user.PatientId,
                Expiration = DateTime.UtcNow.AddDays(7)
            });
        }
    }
}
