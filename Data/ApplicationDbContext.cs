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

    public DbSet<CitizenNotification> CitizenNotifications => Set<CitizenNotification>();

    public DbSet<ApplicationReviewNote> ApplicationReviewNotes => Set<ApplicationReviewNote>();

    public DbSet<Certificate> Certificates => Set<Certificate>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<BirthApplication>()
            .HasIndex(application => application.ReferenceNumber)
            .IsUnique();

        builder.Entity<BirthApplication>()
            .HasIndex(application => application.CertificateNumber)
            .IsUnique();

        builder.Entity<BirthApplication>()
            .Property(application => application.Status)
            .IsConcurrencyToken();

        builder.Entity<BirthApplication>()
            .Property(application => application.CertificateIssuedAtUtc)
            .IsConcurrencyToken();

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

        builder.Entity<BirthApplication>()
            .HasOne(application => application.ApprovedByUser)
            .WithMany()
            .HasForeignKey(application => application.ApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<BirthApplication>()
            .HasOne(application => application.CertificateIssuedByUser)
            .WithMany()
            .HasForeignKey(application => application.CertificateIssuedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ApplicationReviewNote>()
            .HasOne(note => note.BirthApplication)
            .WithMany(application => application.ReviewNotes)
            .HasForeignKey(note => note.BirthApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ApplicationReviewNote>()
            .HasOne(note => note.OfficialUser)
            .WithMany()
            .HasForeignKey(note => note.OfficialUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Certificate>()
            .HasIndex(certificate => certificate.CertificateNumber)
            .IsUnique();

        builder.Entity<Certificate>()
            .HasIndex(certificate => certificate.BirthApplicationId)
            .IsUnique();

        builder.Entity<Certificate>()
            .Property(certificate => certificate.Status)
            .IsConcurrencyToken();

        builder.Entity<Certificate>()
            .HasOne(certificate => certificate.BirthApplication)
            .WithOne(application => application.Certificate)
            .HasForeignKey<Certificate>(certificate => certificate.BirthApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Certificate>()
            .HasOne(certificate => certificate.IssuedByUser)
            .WithMany()
            .HasForeignKey(certificate => certificate.IssuedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Certificate>()
            .HasOne(certificate => certificate.RevokedByUser)
            .WithMany()
            .HasForeignKey(certificate => certificate.RevokedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CitizenNotification>()
            .HasIndex(notification => new { notification.CitizenId, notification.CreatedAtUtc });

        builder.Entity<CitizenNotification>()
            .HasOne(notification => notification.Citizen)
            .WithMany(citizen => citizen.Notifications)
            .HasForeignKey(notification => notification.CitizenId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CitizenNotification>()
            .HasOne(notification => notification.BirthApplication)
            .WithMany()
            .HasForeignKey(notification => notification.BirthApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
