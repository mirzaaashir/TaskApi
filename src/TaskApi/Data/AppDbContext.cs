using Microsoft.EntityFrameworkCore;
using TaskApi.Models;

namespace TaskApi.Data;

/// <summary>EF Core 10 database context for the Task API.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.ToTable("Tasks");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Title).IsRequired().HasMaxLength(200);
            entity.Property(t => t.CreatedAt).IsRequired();

            // EF Core 10 feature: map the TaskDetails complex type to a single
            // native SQL Server "json" column instead of table-splitting it
            // across separate relational columns.
            entity.ComplexProperty(t => t.Details, details =>
            {
                details.ToJson();
                details.Property(d => d.Priority).HasConversion<string>();
            });
        });

        base.OnModelCreating(modelBuilder);
    }
}
