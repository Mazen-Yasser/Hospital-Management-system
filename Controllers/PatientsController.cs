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
    public class PatientsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public PatientsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/patients/{id} - Get patient details (Self or Doctor role)
        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<PatientDetailsDto>> GetPatient(int id)
        {
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            var patient = await _context.Patients
                .Include(p => p.Doctor)
                .Include(p => p.Appointments.OrderByDescending(a => a.AppointmentDate).Take(5))
                .ThenInclude(a => a.Doctor)
                .Include(p => p.MedicalRecords.OrderByDescending(mr => mr.CreatedAt).Take(5))
                .ThenInclude(mr => mr.Doctor)
                .FirstOrDefaultAsync(p => p.PatientId == id);

            if (patient == null)
            {
                return NotFound();
            }

            // Authorization: Patient can only see their own data, Doctor can see their patients' data
            if (userType == "Patient" && currentPatientId != id)
            {
                return Forbid("You can only access your own information");
            }
            else if (userType == "Doctor" && patient.DoctorId != currentDoctorId)
            {
                return Forbid("You can only access your own patients' information");
            }

            var patientDetails = new PatientDetailsDto
            {
                PatientId = patient.PatientId,
                FullName = patient.FullName,
                DateOfBirth = patient.DateOfBirth,
                Email = patient.Email,
                PhoneNumber = patient.PhoneNumber,
                DoctorId = patient.DoctorId,
                DoctorName = patient.Doctor.FullName,
                Age = DateTime.Today.Year - patient.DateOfBirth.Year - (DateTime.Today.DayOfYear < patient.DateOfBirth.DayOfYear ? 1 : 0),
                RecentAppointments = patient.Appointments.Select(a => new AppointmentSummaryDto
                {
                    AppointmentId = a.AppointmentId,
                    AppointmentDate = a.AppointmentDate,
                    Status = a.Status,
                    DoctorName = a.Doctor.FullName,
                    PatientName = patient.FullName
                }).ToList(),
                RecentMedicalRecords = patient.MedicalRecords.Select(mr => new MedicalRecordSummaryDto
                {
                    RecordId = mr.RecordId,
                    Diagnosis = mr.Diagnosis,
                    Treatment = mr.Treatment,
                    CreatedAt = mr.CreatedAt,
                    DoctorName = mr.Doctor.FullName
                }).ToList()
            };

            return Ok(patientDetails);
        }

        // GET: api/patients/{id}/records - Get patient medical records
        [HttpGet("{id}/records")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<MedicalRecordDto>>> GetPatientRecords(int id)
        {
            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            // Check if patient exists
            var patient = await _context.Patients.FindAsync(id);
            if (patient == null)
            {
                return NotFound();
            }

            // Authorization: Patient can only see their own records, Doctor can see their patients' records
            if (userType == "Patient" && currentPatientId != id)
            {
                return Forbid("You can only access your own medical records");
            }
            else if (userType == "Doctor" && patient.DoctorId != currentDoctorId)
            {
                return Forbid("You can only access your own patients' medical records");
            }

            var records = await _context.MedicalRecords
                .Include(mr => mr.Doctor)
                .Include(mr => mr.Patient)
                .Where(mr => mr.PatientId == id)
                .Select(mr => new MedicalRecordDto
                {
                    RecordId = mr.RecordId,
                    PatientId = mr.PatientId,
                    PatientName = mr.Patient.FullName,
                    DoctorId = mr.DoctorId,
                    DoctorName = mr.Doctor.FullName,
                    Diagnosis = mr.Diagnosis,
                    Treatment = mr.Treatment,
                    CreatedAt = mr.CreatedAt,
                    AdditionalNotes = mr.AdditionalNotes
                })
                .OrderByDescending(mr => mr.CreatedAt)
                .ToListAsync();

            return Ok(records);
        }

        // PUT: api/patients/{id} - Update patient profile
        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> UpdatePatient(int id, UpdatePatientDto updateDto)
        {
            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            var patient = await _context.Patients.FindAsync(id);
            if (patient == null)
            {
                return NotFound();
            }

            // Authorization: Patient can only update their own profile, Doctor can update their patients' profiles
            if (userType == "Patient" && currentPatientId != id)
            {
                return Forbid("You can only update your own profile");
            }
            else if (userType == "Doctor" && patient.DoctorId != currentDoctorId)
            {
                return Forbid("You can only update your own patients' profiles");
            }

            if (!string.IsNullOrEmpty(updateDto.FullName))
                patient.FullName = updateDto.FullName;
            
            if (!string.IsNullOrEmpty(updateDto.PhoneNumber))
                patient.PhoneNumber = updateDto.PhoneNumber;
            
            // Only doctors can reassign patients to other doctors
            if (updateDto.DoctorId.HasValue && userType == "Doctor")
            {
                var newDoctorExists = await _context.Doctors.AnyAsync(d => d.DoctorId == updateDto.DoctorId.Value);
                if (!newDoctorExists)
                {
                    return BadRequest("Invalid doctor ID");
                }
                patient.DoctorId = updateDto.DoctorId.Value;
            }

            try
            {
                await _context.SaveChangesAsync();
                return NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PatientExists(id))
                {
                    return NotFound();
                }
                throw;
            }
        }

        private bool PatientExists(int id)
        {
            return _context.Patients.Any(e => e.PatientId == id);
        }

        private int GetCurrentPatientId()
        {
            var patientIdClaim = User.FindFirst("PatientId")?.Value;
            return int.TryParse(patientIdClaim, out var patientId) ? patientId : 0;
        }

        private int GetCurrentDoctorId()
        {
            var doctorIdClaim = User.FindFirst("DoctorId")?.Value;
            return int.TryParse(doctorIdClaim, out var doctorId) ? doctorId : 0;
        }
    }
}
