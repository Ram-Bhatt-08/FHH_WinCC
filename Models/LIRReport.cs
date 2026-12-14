
using System.ComponentModel.DataAnnotations;

namespace FHH_Demo_WinCC.Models
{
    public class LIRReport
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string ReportNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string MachineName { get; set; } = string.Empty;

        public DateTime MachineStopDateTime { get; set; }

        public double Temperature { get; set; }

        public double Pressure { get; set; }

        public int MotorRPM { get; set; }

        public double Vibration { get; set; }

        public int ProductionCount { get; set; }

        public int RejectedProducts { get; set; }

        public double MachineSpeed { get; set; }

        [MaxLength(30)]
        public string MachineStatus { get; set; } = "Stopped";

        public string AlarmDetails { get; set; } = string.Empty;

        // Generated PDF stored directly in SQL Server
        public byte[] PdfFile { get; set; } = Array.Empty<byte>();

        [MaxLength(100)]
        public string PdfFileName { get; set; } = string.Empty;

        public DateTime GeneratedAt { get; set; }

        public bool EmailSent { get; set; } = false;
    }
}
