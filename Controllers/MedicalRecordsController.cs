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
    [Authorize]
    public class MedicalRecordsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public MedicalRecordsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: api/records - Add new medical record (Doctor role)
        [HttpPost]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<MedicalRecordDto>> CreateMedicalRecord(CreateMedicalRecordDto createDto)
        {
            var currentDoctorId = GetCurrentDoctorId();

            // Verify patient exists and belongs to the doctor
            var patient = await _context.Patients.FindAsync(createDto.PatientId);
            if (patient == null)
            {
                return BadRequest("Invalid patient ID");
            }

            if (patient.DoctorId != currentDoctorId)
            {
                return Forbid("You can only create medical records for your own patients");
            }

            var medicalRecord = new MedicalRecord
            {
                PatientId = createDto.PatientId,
                DoctorId = currentDoctorId,
                Diagnosis = createDto.Diagnosis,
                Treatment = createDto.Treatment,
                AdditionalNotes = createDto.AdditionalNotes,
                CreatedAt = DateTime.UtcNow
            };

            _context.MedicalRecords.Add(medicalRecord);
            await _context.SaveChangesAsync();

            // Return the created record with related data
            var createdRecord = await _context.MedicalRecords
                .Include(mr => mr.Doctor)
                .Include(mr => mr.Patient)
                .FirstAsync(mr => mr.RecordId == medicalRecord.RecordId);

            var recordDto = new MedicalRecordDto
            {
                RecordId = createdRecord.RecordId,
                PatientId = createdRecord.PatientId,
                PatientName = createdRecord.Patient.FullName,
                DoctorId = createdRecord.DoctorId,
                DoctorName = createdRecord.Doctor.FullName,
                Diagnosis = createdRecord.Diagnosis,
                Treatment = createdRecord.Treatment,
                CreatedAt = createdRecord.CreatedAt,
                AdditionalNotes = createdRecord.AdditionalNotes
            };

            return CreatedAtAction(nameof(GetMedicalRecord), new { id = medicalRecord.RecordId }, recordDto);
        }

        // GET: api/records/{id} - Get record details
        [HttpGet("{id}")]
        public async Task<ActionResult<MedicalRecordDto>> GetMedicalRecord(int id)
        {
            var record = await _context.MedicalRecords
                .Include(mr => mr.Doctor)
                .Include(mr => mr.Patient)
                .FirstOrDefaultAsync(mr => mr.RecordId == id);

            if (record == null)
            {
                return NotFound();
            }

            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            // Authorization: Patient can only see their own records, Doctor can see their patients' records
            if (userType == "Patient" && record.PatientId != currentPatientId)
            {
                return Forbid("You can only access your own medical records");
            }
            else if (userType == "Doctor" && record.DoctorId != currentDoctorId)
            {
                return Forbid("You can only access medical records for your own patients");
            }

            var recordDto = new MedicalRecordDto
            {
                RecordId = record.RecordId,
                PatientId = record.PatientId,
                PatientName = record.Patient.FullName,
                DoctorId = record.DoctorId,
                DoctorName = record.Doctor.FullName,
                Diagnosis = record.Diagnosis,
                Treatment = record.Treatment,
                CreatedAt = record.CreatedAt,
                AdditionalNotes = record.AdditionalNotes
            };

            return Ok(recordDto);
        }

        // PUT: api/records/{id} - Update medical record (Doctor role)
        [HttpPut("{id}")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> UpdateMedicalRecord(int id, UpdateMedicalRecordDto updateDto)
        {
            var record = await _context.MedicalRecords.FindAsync(id);
            if (record == null)
            {
                return NotFound();
            }

            var currentDoctorId = GetCurrentDoctorId();
            if (record.DoctorId != currentDoctorId)
            {
                return Forbid("You can only update medical records you created");
            }

            if (!string.IsNullOrEmpty(updateDto.Diagnosis))
                record.Diagnosis = updateDto.Diagnosis;
            
            if (!string.IsNullOrEmpty(updateDto.Treatment))
                record.Treatment = updateDto.Treatment;
            
            if (updateDto.AdditionalNotes != null)
                record.AdditionalNotes = updateDto.AdditionalNotes;

            try
            {
                await _context.SaveChangesAsync();
                return NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MedicalRecordExists(id))
                {
                    return NotFound();
                }
                throw;
            }
        }

        // GET: api/records/patient/{patientId} - Get patient's medical history
        [HttpGet("patient/{patientId}")]
        public async Task<ActionResult<IEnumerable<MedicalRecordDto>>> GetPatientMedicalHistory(int patientId)
        {
            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            // Check if patient exists
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null)
            {
                return NotFound("Patient not found");
            }

            // Authorization: Patient can only see their own records, Doctor can see their patients' records
            if (userType == "Patient" && patientId != currentPatientId)
            {
                return Forbid("You can only access your own medical records");
            }
            else if (userType == "Doctor" && patient.DoctorId != currentDoctorId)
            {
                return Forbid("You can only access medical records for your own patients");
            }

            var records = await _context.MedicalRecords
                .Include(mr => mr.Doctor)
                .Include(mr => mr.Patient)
                .Where(mr => mr.PatientId == patientId)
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

        // GET: api/records/my - Get current user's medical records (for patients) or created records (for doctors)
        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<MedicalRecordDto>>> GetMyMedicalRecords()
        {
            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            IQueryable<MedicalRecord> query = _context.MedicalRecords
                .Include(mr => mr.Doctor)
                .Include(mr => mr.Patient);

            if (userType == "Patient")
            {
                query = query.Where(mr => mr.PatientId == currentPatientId);
            }
            else if (userType == "Doctor")
            {
                query = query.Where(mr => mr.DoctorId == currentDoctorId);
            }
            else
            {
                return Forbid();
            }

            var records = await query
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

        // DELETE: api/records/{id} - Delete medical record (Doctor role only)
        [HttpDelete("{id}")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> DeleteMedicalRecord(int id)
        {
            var record = await _context.MedicalRecords.FindAsync(id);
            if (record == null)
            {
                return NotFound();
            }

            var currentDoctorId = GetCurrentDoctorId();
            if (record.DoctorId != currentDoctorId)
            {
                return Forbid("You can only delete medical records you created");
            }

            _context.MedicalRecords.Remove(record);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool MedicalRecordExists(int id)
        {
            return _context.MedicalRecords.Any(e => e.RecordId == id);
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
