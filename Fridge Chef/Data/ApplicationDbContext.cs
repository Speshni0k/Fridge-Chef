using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Fridge_Chef.Data
{
    // Also stores the keys that encrypt login cookies, so restarts and redeploys don't log everyone out.
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options), IDataProtectionKeyContext
    {
        public DbSet<Recipe> Recipes => Set<Recipe>();
        public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Recipe>().HasIndex(r => new { r.OwnerId, r.CreatedAt });
            builder.Entity<Recipe>().HasOne(r => r.Owner).WithMany()
                .HasForeignKey(r => r.OwnerId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<Recipe>().ToTable(t => t.HasCheckConstraint("CK_Recipes_Stars", "\"Stars\" BETWEEN 1 AND 5"));
        }
    }
}
