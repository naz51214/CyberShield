using CyberShield.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberShield.Infrastructure.Persistence.Configurations;

// Table rules (Fluent API). Enums are saved as text so the database is easy to read.
// ValueGeneratedNever: our entities make their own Guid, so EF knows a new child (e.g. IncidentAnalysis) must be INSERTed.

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever(); // the domain creates the Guid, not the database
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Email).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Email).IsUnique(); // one account per email
        b.Property(x => x.PasswordHash).HasMaxLength(300).IsRequired();
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
    }
}

public class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> b)
    {
        b.ToTable("Incidents");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever(); // the domain creates the Guid, not the database
        b.Property(x => x.Title).HasMaxLength(Incident.MaxTitleLength).IsRequired();
        b.Property(x => x.Description).HasMaxLength(Incident.MaxDescriptionLength).IsRequired();
        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Severity).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.AnalysisState).HasConversion<string>().HasMaxLength(20);

        b.HasOne<User>().WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);

        // One incident has at most one analysis.
        b.HasOne(x => x.Analysis).WithOne().HasForeignKey<IncidentAnalysis>(a => a.IncidentId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.ReporterId);
        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.CreatedAt);
    }
}

public class IncidentAnalysisConfiguration : IEntityTypeConfiguration<IncidentAnalysis>
{
    public void Configure(EntityTypeBuilder<IncidentAnalysis> b)
    {
        b.ToTable("IncidentAnalyses");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever(); // the domain creates the Guid, not the database
        b.HasIndex(x => x.IncidentId).IsUnique();
        b.Property(x => x.Type).HasMaxLength(100).IsRequired();
        b.Property(x => x.Severity).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Reason).HasMaxLength(2000).IsRequired();
        b.Property(x => x.Step1).HasMaxLength(500).IsRequired();
        b.Property(x => x.Step2).HasMaxLength(500).IsRequired();
        b.Property(x => x.Step3).HasMaxLength(500).IsRequired();
        b.Property(x => x.Sources).HasMaxLength(1000);
    }
}

public class PolicyDocumentConfiguration : IEntityTypeConfiguration<PolicyDocument>
{
    public void Configure(EntityTypeBuilder<PolicyDocument> b)
    {
        b.ToTable("PolicyDocuments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever(); // the domain creates the Guid, not the database
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UploadedById).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Chunks).WithOne().HasForeignKey(c => c.DocumentId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class PolicyChunkConfiguration : IEntityTypeConfiguration<PolicyChunk>
{
    public void Configure(EntityTypeBuilder<PolicyChunk> b)
    {
        b.ToTable("PolicyChunks");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever(); // the domain creates the Guid, not the database
        b.Property(x => x.Text).IsRequired();
        b.Property(x => x.Embedding).HasColumnType("real[]"); // PostgreSQL float array
        b.HasIndex(x => new { x.DocumentId, x.ChunkIndex }).IsUnique();
    }
}
