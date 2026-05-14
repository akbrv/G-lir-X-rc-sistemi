using Microsoft.EntityFrameworkCore;
using Gelir_Xerc_Backend.Models;

namespace Gelir_Xerc_Backend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<User> Users { get; set; }

        // YENİ ƏLAVƏ OLUNAN HESABLAR (ACCOUNTS) CƏDVƏLİ
        public DbSet<Account> Accounts { get; set; }
    }
}