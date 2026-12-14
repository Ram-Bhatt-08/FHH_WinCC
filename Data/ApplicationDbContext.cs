
using FHH_Demo_WinCC.Models;
using Microsoft.EntityFrameworkCore;

namespace FHH_Demo_WinCC.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Existing machine readings table
        public DbSet<MachineLiveData> MachineReadings =>
            Set<MachineLiveData>();

        // New LIR reports table
        public DbSet<LIRReport> LIRReports =>
            Set<LIRReport>();
    }
}
