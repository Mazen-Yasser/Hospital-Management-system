using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalManagementAPI.Data;
using HospitalManagementAPI.DTOs;
using HospitalManagementAPI.Models;
using System.Security.Claims;

namespace HospitalManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DoctorsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DoctorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/doctors - List all doctors (public)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DoctorDto>>> GetDoctors()
        {
            var doctors = await _context.Doctors
                .Select(d => new DoctorDto
                {
                    DoctorId = d.DoctorId,
                    FullName = d.FullName,
                    Specialization = d.Specialization,
                    Email = d.Email,
                    PhoneNumber = d.PhoneNumber
                })
                .ToListAsync();

            return Ok(doctors);
        }

        // GET: api/doctors/{id} - Get doctor details
        [HttpGet("{id}")]
        public async Task<ActionResult<DoctorDetailsDto>> GetDoctor(int id)
        {
            var doctor = await _context.Doctors
                .Include(d => d.Patients)
                .Include(d => d.Appointments.Where(a => a.AppointmentDate >= DateTime.Today))
                .FirstOrDefaultAsync(d => d.DoctorId == id);

            if (doctor == null)
            {
                return NotFound();
            }

            var doctorDetails = new DoctorDetailsDto
            {
                DoctorId = doctor.DoctorId,
                FullName = doctor.FullName,
                Specialization = doctor.Specialization,
                Email = doctor.Email,
                PhoneNumber = doctor.PhoneNumber,
                TotalPatients = doctor.Patients.Count,
                UpcomingAppointments = doctor.Appointments.Count(a => a.Status == AppointmentStatus.Scheduled),
                Patients = doctor.Patients.Select(p => new PatientSummaryDto
                {
                    PatientId = p.PatientId,
                    FullName = p.FullName,
                    DateOfBirth = p.DateOfBirth,
                    Email = p.Email,
                    PhoneNumber = p.PhoneNumber,
                    Age = DateTime.Today.Year - p.DateOfBirth.Year - (DateTime.Today.DayOfYear < p.DateOfBirth.DayOfYear ? 1 : 0)
                }).ToList()
            };

            return Ok(doctorDetails);
        }

        // GET: api/doctors/{id}/patients - Get doctor's patients (Doctor role only)
        [HttpGet("{id}/patients")]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<IEnumerable<PatientSummaryDto>>> GetDoctorPatients(int id)
        {
            var currentDoctorId = GetCurrentDoctorId();
            if (currentDoctorId != id)
            {
                return Forbid("You can only access your own patients");
            }

            var patients = await _context.Patients
                .Where(p => p.DoctorId == id)
                .Select(p => new PatientSummaryDto
                {
                    PatientId = p.PatientId,
                    FullName = p.FullName,
                    DateOfBirth = p.DateOfBirth,
                    Email = p.Email,
                    PhoneNumber = p.PhoneNumber,
                    Age = DateTime.Today.Year - p.DateOfBirth.Year - (DateTime.Today.DayOfYear < p.DateOfBirth.DayOfYear ? 1 : 0)
                })
                .ToListAsync();

            return Ok(patients);
        }

        // GET: api/doctors/{id}/appointments - Doctor's schedule
        [HttpGet("{id}/appointments")]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<IEnumerable<AppointmentDto>>> GetDoctorAppointments(int id, [FromQuery] DateTime? date = null)
        {
            var currentDoctorId = GetCurrentDoctorId();
            if (currentDoctorId != id)
            {
                return Forbid("You can only access your own appointments");
            }

            var query = _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.DoctorId == id);

            if (date.HasValue)
            {
                query = query.Where(a => a.AppointmentDate.Date == date.Value.Date);
            }

            var appointments = await query
                .Select(a => new AppointmentDto
                {
                    AppointmentId = a.AppointmentId,
                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor.FullName,
                    PatientId = a.PatientId,
                    PatientName = a.Patient.FullName,
                    AppointmentDate = a.AppointmentDate,
                    Status = a.Status,
                    Notes = a.Notes
                })
                .OrderBy(a => a.AppointmentDate)
                .ToListAsync();

            return Ok(appointments);
        }

        // PUT: api/doctors/{id} - Update doctor profile
        [HttpPut("{id}")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> UpdateDoctor(int id, UpdateDoctorDto updateDto)
        {
            var currentDoctorId = GetCurrentDoctorId();
            if (currentDoctorId != id)
            {
                return Forbid("You can only update your own profile");
            }

            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrEmpty(updateDto.FullName))
                doctor.FullName = updateDto.FullName;
            
            if (!string.IsNullOrEmpty(updateDto.Specialization))
                doctor.Specialization = updateDto.Specialization;
            
            if (!string.IsNullOrEmpty(updateDto.PhoneNumber))
                doctor.PhoneNumber = updateDto.PhoneNumber;

            try
            {
                await _context.SaveChangesAsync();
                return NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DoctorExists(id))
                {
                    return NotFound();
                }
                throw;
            }
        }

        private bool DoctorExists(int id)
        {
            return _context.Doctors.Any(e => e.DoctorId == id);
        }

        private int GetCurrentDoctorId()
        {
            var doctorIdClaim = User.FindFirst("DoctorId")?.Value;
            return int.TryParse(doctorIdClaim, out var doctorId) ? doctorId : 0;
        }
    }
}
