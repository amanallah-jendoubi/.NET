using Microsoft.EntityFrameworkCore;

namespace tp_git.Models;

public class RentalDbContext(DbContextOptions<RentalDbContext> options) : DbContext(options)
{
    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>()
            .HasOne(customer => customer.MembershipType)
            .WithMany(membershipType => membershipType.Customers)
            .HasForeignKey(customer => customer.MembershipTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Rental>()
            .HasOne(rental => rental.Customer)
            .WithMany(customer => customer.Rentals)
            .HasForeignKey(rental => rental.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Rental>()
            .HasIndex(rental => rental.MovieId);

        modelBuilder.Entity<MembershipType>().HasData(
            new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
            new MembershipType { Id = 2, Name = "Premium", DiscountPercent = 10 },
            new MembershipType { Id = 3, Name = "Gold", DiscountPercent = 20 });

        modelBuilder.Entity<Customer>().HasData(
            new Customer
            {
                Id = 1,
                Name = "Amal Ben Salah",
                Email = "amal@example.com",
                MembershipTypeId = 2
            },
            new Customer
            {
                Id = 2,
                Name = "Youssef Trabelsi",
                Email = "youssef@example.com",
                MembershipTypeId = 1
            });

        base.OnModelCreating(modelBuilder);
    }
}
