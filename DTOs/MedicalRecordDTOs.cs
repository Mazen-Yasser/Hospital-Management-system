using System.ComponentModel.DataAnnotations;

namespace HospitalManagementAPI.DTOs
{
    public class MedicalRecordDto
    {
        public int RecordId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string Diagnosis { get; set; } = string.Empty;
        public string Treatment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? AdditionalNotes { get; set; }
    }

    public class MedicalRecordSummaryDto
    {
        public int RecordId { get; set; }
        public string Diagnosis { get; set; } = string.Empty;
        public string Treatment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string DoctorName { get; set; } = string.Empty;
    }

    public class CreateMedicalRecordDto
    {
        [Required]
        public int PatientId { get; set; }

        [Required]
        [StringLength(500)]
        public string Diagnosis { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Treatment { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? AdditionalNotes { get; set; }
    }

    public class UpdateMedicalRecordDto
    {
        [StringLength(500)]
        public string? Diagnosis { get; set; }

        [StringLength(1000)]
        public string? Treatment { get; set; }

        [StringLength(2000)]
        public string? AdditionalNotes { get; set; }
    }
}
