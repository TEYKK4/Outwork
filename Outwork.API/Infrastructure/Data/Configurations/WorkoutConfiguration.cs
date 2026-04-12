using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Outwork.API.Domain.Entities;

namespace Outwork.API.Infrastructure.Data.Configurations;

public class WorkoutConfiguration : IEntityTypeConfiguration<Workout>
{
    public void Configure(EntityTypeBuilder<Workout> builder)
    {
        builder.HasKey(w => w.Id);
        builder.HasIndex(w => w.UserId);
        builder.Property(w => w.PlanJson).IsRequired();
        builder.Property(w => w.PromptUsed).IsRequired();
    }
}
