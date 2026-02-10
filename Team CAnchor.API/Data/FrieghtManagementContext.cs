using Microsoft.EntityFrameworkCore;
using System.Diagnostics.Contracts;
using Team_CAnchor.API.Models;

namespace Team_CAnchor.Models.Data
{
    public class FrieghtManagementContext : DbContext
    {
        public FrieghtManagementContext(DbContextOptions<FrieghtManagementContext> options)
          : base(options) { }

        public DbSet<User> Users { get; set; }
    }
}