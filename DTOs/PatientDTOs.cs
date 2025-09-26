using System.ComponentModel.DataAnnotations;

namespace HospitalManagementAPI.DTOs
{
    public class PatientDto
    {
        public int PatientId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
    }

    public class PatientSummaryDto
    {
        public int PatientId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    public class PatientDetailsDto : PatientDto
    {
        public int Age { get; set; }
        public List<AppointmentSummaryDto> RecentAppointments { get; set; } = new List<AppointmentSummaryDto>();
        public List<MedicalRecordSummaryDto> RecentMedicalRecords { get; set; } = new List<MedicalRecordSummaryDto>();
    }

    public class UpdatePatientDto
    {
        [StringLength(100)]
        public string? FullName { get; set; }

        [Phone]
        public string? PhoneNumber { get; set; }

        public int? DoctorId { get; set; }
    }
}
