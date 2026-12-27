using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CozyComfortAPI.Models;

namespace CozyComfortAPI.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Inventory> Inventories { get; set; }
        public DbSet<Order> Orders { get; set; }

        // Users is already available from IdentityDbContext
        // Remove the "public object Users { get; internal set; }" line

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Inventory → Product
            builder.Entity<Inventory>()
                .HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // Inventory → User
            builder.Entity<Inventory>()
                .HasOne(i => i.User)
                .WithMany()
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Order → Product
            builder.Entity<Order>()
                .HasOne(o => o.Product)
                .WithMany()
                .HasForeignKey(o => o.ProductId);

            // Order → FromUser
            builder.Entity<Order>()
                .HasOne(o => o.FromUser)
                .WithMany()
                .HasForeignKey(o => o.FromUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Order → ToUser
            builder.Entity<Order>()
                .HasOne(o => o.ToUser)
                .WithMany()
                .HasForeignKey(o => o.ToUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Self reference (Parent Order)
            builder.Entity<Order>()
                .HasOne(o => o.ParentOrder)
                .WithMany()
                .HasForeignKey(o => o.ParentOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        // Remove the SaveChangesAsync method - it's already in DbContext
    }
}