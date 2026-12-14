
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FHH_Demo_WinCC.Models
{
    [Table("MachineReadings", Schema = "dbo")]
    public class MachineLiveData
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(100)]
        public string MachineName { get; set; } = "Machine_01";

        public double Temperature { get; set; }

        public double Pressure { get; set; }

        public int MotorRPM { get; set; }

        public int ProductionCount { get; set; }

        public int MachineStatus { get; set; }

        public bool HighTemperatureAlarm { get; set; }

        public double Vibration { get; set; }

        public int RejectedProducts { get; set; }

        public double MachineSpeed { get; set; }

        public bool LowPressureAlarm { get; set; }

        public DateTime RecordedAt { get; set; }
    }
}
