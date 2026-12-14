
using FHH_Demo_WinCC.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace FHH_Demo_WinCC.Data
{
    public class MachineDataRepository
    {
        private readonly IConfiguration _configuration;

        public MachineDataRepository(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SaveMachineDataAsync(MachineLiveData machine)
        {
            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection is missing in appsettings.json.");

            string query = @"
                INSERT INTO dbo.MachineReadings
                (
                    MachineName,
                    Temperature,
                    Pressure,
                    MotorRPM,
                    ProductionCount,
                    MachineStatus,
                    HighTemperatureAlarm,
                    Vibration,
                    RejectedProducts,
                    MachineSpeed,
                    LowPressureAlarm,
                    RecordedAt
                )
                VALUES
                (
                    @MachineName,
                    @Temperature,
                    @Pressure,
                    @MotorRPM,
                    @ProductionCount,
                    @MachineStatus,
                    @HighTemperatureAlarm,
                    @Vibration,
                    @RejectedProducts,
                    @MachineSpeed,
                    @LowPressureAlarm,
                    @RecordedAt
                )";

            using SqlConnection connection =
                new SqlConnection(connectionString);

            using SqlCommand command =
                new SqlCommand(query, connection);

            command.Parameters.Add("@MachineName", SqlDbType.NVarChar, 100)
                .Value = machine.MachineName;

            command.Parameters.Add("@Temperature", SqlDbType.Float)
                .Value = machine.Temperature;

            command.Parameters.Add("@Pressure", SqlDbType.Float)
                .Value = machine.Pressure;

            command.Parameters.Add("@MotorRPM", SqlDbType.Int)
                .Value = machine.MotorRPM;

            command.Parameters.Add("@ProductionCount", SqlDbType.Int)
                .Value = machine.ProductionCount;

            command.Parameters.Add("@MachineStatus", SqlDbType.Int)
                .Value = machine.MachineStatus;

            command.Parameters.Add("@HighTemperatureAlarm", SqlDbType.Bit)
                .Value = machine.HighTemperatureAlarm;

            command.Parameters.Add("@Vibration", SqlDbType.Float)
                .Value = machine.Vibration;

            command.Parameters.Add("@RejectedProducts", SqlDbType.Int)
                .Value = machine.RejectedProducts;

            command.Parameters.Add("@MachineSpeed", SqlDbType.Float)
                .Value = machine.MachineSpeed;

            command.Parameters.Add("@LowPressureAlarm", SqlDbType.Bit)
                .Value = machine.LowPressureAlarm;

            command.Parameters.Add("@RecordedAt", SqlDbType.DateTime2)
                .Value = machine.RecordedAt;

            await connection.OpenAsync();

            await command.ExecuteNonQueryAsync();
        }
    }
}
