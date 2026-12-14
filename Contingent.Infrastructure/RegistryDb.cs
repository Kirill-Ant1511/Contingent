using Contingent.Domain;
using Microsoft.EntityFrameworkCore;

namespace Contingent.Infrastructure;

public sealed class RegistryDb(DbContextOptions<RegistryDb> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudyGroup> Groups => Set<StudyGroup>();
    public DbSet<EducationalProgram> Programs => Set<EducationalProgram>();
    public DbSet<CatalogOption> CatalogOptions => Set<CatalogOption>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<CatalogOption>().HasKey(option => new { option.Kind, option.Name });
        var students = model.Entity<Student>();
        students.HasIndex(s => s.SearchNumber).IsUnique();
        students.HasIndex(s => new { s.StudyGroupId, s.Status });
        students.Property(s => s.Revision).IsConcurrencyToken();
        students.OwnsOne(s => s.Details);
        students.OwnsOne(s => s.ContactInfo);
        students.OwnsMany(s => s.PreviousEducations, collection =>
        {
            collection.ToTable("PreviousEducations");
            collection.Property<Guid>("Id").ValueGeneratedOnAdd();
            collection.HasKey("Id");
        });
        students.HasOne<StudyGroup>().WithMany().HasForeignKey(s => s.StudyGroupId).OnDelete(DeleteBehavior.Restrict);
        students.HasMany(s => s.Movements).WithOne().HasForeignKey("StudentId").IsRequired();
        model.Entity<ContingentMovement>().HasIndex("StudentId", nameof(ContingentMovement.Sequence)).IsUnique();
        model.Entity<ContingentMovement>().HasOne(m => m.Order).WithMany().HasForeignKey(m => m.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<ContingentMovement>().HasOne<StudyGroup>().WithMany().HasForeignKey(m => m.FromGroupId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<ContingentMovement>().HasOne<StudyGroup>().WithMany().HasForeignKey(m => m.ToGroupId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<StudyGroup>().HasOne<EducationalProgram>().WithMany().HasForeignKey(g => g.EducationalProgramId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Order>().HasIndex(o => new { o.Number, o.OrderDate }).IsUnique();

        var programId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        model.Entity<EducationalProgram>().HasData(
            new EducationalProgram(programId, "09.03.02", "Информационные системы и технологии", "Бакалавриат", 4));
        model.Entity<StudyGroup>().HasData(
            new StudyGroup(Guid.Parse("20000000-0000-0000-0000-000000000001"), "ИСТ-361", 2024, 3, programId),
            new StudyGroup(Guid.Parse("20000000-0000-0000-0000-000000000002"), "ИСТ-362", 2024, 3, programId));
    }
}
