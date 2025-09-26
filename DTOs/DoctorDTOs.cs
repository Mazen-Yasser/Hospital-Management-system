using System.ComponentModel.DataAnnotations;

namespace HospitalManagementAPI.DTOs
{
    public class DoctorDto
    {
        public int DoctorId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }

    public class DoctorDetailsDto : DoctorDto
    {
        public List<PatientSummaryDto> Patients { get; set; } = new List<PatientSummaryDto>();
        public int TotalPatients { get; set; }
        public int UpcomingAppointments { get; set; }
    }

    public class UpdateDoctorDto
    {
        [StringLength(100)]
        public string? FullName { get; set; }

        [StringLength(100)]
        public string? Specialization { get; set; }

        [Phone]
        public string? PhoneNumber { get; set; }
    }
}
