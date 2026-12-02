using JanmaSewa.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JanmaSewa.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<BirthApplication> BirthApplications => Set<BirthApplication>();

    public DbSet<UploadedDocument> UploadedDocuments => Set<UploadedDocument>();

    public DbSet<ApplicationStatusHistory> ApplicationStatusHistory => Set<ApplicationStatusHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<BirthApplication>()
            .HasIndex(application => application.ReferenceNumber)
            .IsUnique();

        builder.Entity<BirthApplication>()
            .HasOne(application => application.Citizen)
            .WithMany(citizen => citizen.BirthApplications)
            .HasForeignKey(application => application.CitizenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<UploadedDocument>()
            .HasOne(document => document.BirthApplication)
            .WithMany(application => application.UploadedDocuments)
            .HasForeignKey(document => document.BirthApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ApplicationStatusHistory>()
            .HasOne(history => history.BirthApplication)
            .WithMany(application => application.StatusHistory)
            .HasForeignKey(history => history.BirthApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ApplicationStatusHistory>()
            .HasOne(history => history.ChangedByUser)
            .WithMany()
            .HasForeignKey(history => history.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
