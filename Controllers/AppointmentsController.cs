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
    public class AppointmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AppointmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: api/appointments - Book appointment (Patient role)
        [HttpPost]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult<AppointmentDto>> CreateAppointment(CreateAppointmentDto createDto)
        {
            var currentPatientId = GetCurrentPatientId();
            
            // Verify patient can only book appointments for themselves
            if (createDto.PatientId != currentPatientId)
            {
                return Forbid("You can only book appointments for yourself");
            }

            // Verify doctor exists
            var doctorExists = await _context.Doctors.AnyAsync(d => d.DoctorId == createDto.DoctorId);
            if (!doctorExists)
            {
                return BadRequest("Invalid doctor ID");
            }

            // Verify patient exists and belongs to the doctor
            var patient = await _context.Patients.FindAsync(createDto.PatientId);
            if (patient == null)
            {
                return BadRequest("Invalid patient ID");
            }

            // Check if appointment time is in the future
            if (createDto.AppointmentDate <= DateTime.Now)
            {
                return BadRequest("Appointment date must be in the future");
            }

            // Check for conflicting appointments (same doctor, same time slot within 1 hour)
            var conflictingAppointment = await _context.Appointments
                .AnyAsync(a => a.DoctorId == createDto.DoctorId &&
                              a.Status == AppointmentStatus.Scheduled &&
                              Math.Abs((a.AppointmentDate - createDto.AppointmentDate).TotalMinutes) < 60);

            if (conflictingAppointment)
            {
                return BadRequest("Doctor is not available at this time. Please choose a different time slot.");
            }

            var appointment = new Appointment
            {
                DoctorId = createDto.DoctorId,
                PatientId = createDto.PatientId,
                AppointmentDate = createDto.AppointmentDate,
                Status = AppointmentStatus.Scheduled,
                Notes = createDto.Notes
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            // Return the created appointment with related data
            var createdAppointment = await _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .FirstAsync(a => a.AppointmentId == appointment.AppointmentId);

            var appointmentDto = new AppointmentDto
            {
                AppointmentId = createdAppointment.AppointmentId,
                DoctorId = createdAppointment.DoctorId,
                DoctorName = createdAppointment.Doctor.FullName,
                PatientId = createdAppointment.PatientId,
                PatientName = createdAppointment.Patient.FullName,
                AppointmentDate = createdAppointment.AppointmentDate,
                Status = createdAppointment.Status,
                Notes = createdAppointment.Notes
            };

            return CreatedAtAction(nameof(GetAppointment), new { id = appointment.AppointmentId }, appointmentDto);
        }

        // GET: api/appointments/{id} - Get appointment details
        [HttpGet("{id}")]
        public async Task<ActionResult<AppointmentDto>> GetAppointment(int id)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null)
            {
                return NotFound();
            }

            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            // Authorization: Patient can only see their own appointments, Doctor can see their appointments
            if (userType == "Patient" && appointment.PatientId != currentPatientId)
            {
                return Forbid("You can only access your own appointments");
            }
            else if (userType == "Doctor" && appointment.DoctorId != currentDoctorId)
            {
                return Forbid("You can only access your own appointments");
            }

            var appointmentDto = new AppointmentDto
            {
                AppointmentId = appointment.AppointmentId,
                DoctorId = appointment.DoctorId,
                DoctorName = appointment.Doctor.FullName,
                PatientId = appointment.PatientId,
                PatientName = appointment.Patient.FullName,
                AppointmentDate = appointment.AppointmentDate,
                Status = appointment.Status,
                Notes = appointment.Notes
            };

            return Ok(appointmentDto);
        }

        // PUT: api/appointments/{id} - Update appointment status (Doctor role)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAppointment(int id, UpdateAppointmentDto updateDto)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
            {
                return NotFound();
            }

            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            // Authorization logic
            if (userType == "Doctor")
            {
                // Doctor can update their own appointments
                if (appointment.DoctorId != currentDoctorId)
                {
                    return Forbid("You can only update your own appointments");
                }
                
                // Doctor can update status and notes
                if (updateDto.Status.HasValue)
                    appointment.Status = updateDto.Status.Value;
                
                if (updateDto.Notes != null)
                    appointment.Notes = updateDto.Notes;
                
                if (updateDto.AppointmentDate.HasValue)
                    appointment.AppointmentDate = updateDto.AppointmentDate.Value;
            }
            else if (userType == "Patient")
            {
                // Patient can only reschedule or cancel their own appointments
                if (appointment.PatientId != currentPatientId)
                {
                    return Forbid("You can only update your own appointments");
                }
                
                // Patient can only update date and cancel
                if (updateDto.AppointmentDate.HasValue)
                {
                    if (updateDto.AppointmentDate.Value <= DateTime.Now)
                    {
                        return BadRequest("Appointment date must be in the future");
                    }
                    appointment.AppointmentDate = updateDto.AppointmentDate.Value;
                }
                
                if (updateDto.Status.HasValue && updateDto.Status.Value == AppointmentStatus.Cancelled)
                {
                    appointment.Status = AppointmentStatus.Cancelled;
                }
                else if (updateDto.Status.HasValue && updateDto.Status.Value != AppointmentStatus.Cancelled)
                {
                    return Forbid("Patients can only cancel appointments");
                }
            }

            try
            {
                await _context.SaveChangesAsync();
                return NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!AppointmentExists(id))
                {
                    return NotFound();
                }
                throw;
            }
        }

        // GET: api/appointments/my - Get current user's appointments
        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<AppointmentDto>>> GetMyAppointments([FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            var userType = User.FindFirst("UserType")?.Value;
            var currentPatientId = GetCurrentPatientId();
            var currentDoctorId = GetCurrentDoctorId();

            IQueryable<Appointment> query = _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient);

            if (userType == "Patient")
            {
                query = query.Where(a => a.PatientId == currentPatientId);
            }
            else if (userType == "Doctor")
            {
                query = query.Where(a => a.DoctorId == currentDoctorId);
            }
            else
            {
                return Forbid();
            }

            if (startDate.HasValue)
            {
                query = query.Where(a => a.AppointmentDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(a => a.AppointmentDate <= endDate.Value);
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

        private bool AppointmentExists(int id)
        {
            return _context.Appointments.Any(e => e.AppointmentId == id);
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
