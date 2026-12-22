using Games.Domain.PersonalGoals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.PersonalGoals;

internal static class PersonalGoalConfiguration
{
    public static void ConfigurePersonalGoals(this ModelBuilder builder)
    {
        ConfigurePersonalGoal(builder.Entity<PersonalGoal>());
    }

    private static void ConfigurePersonalGoal(EntityTypeBuilder<PersonalGoal> goal)
    {
        goal.Property(item => item.Id).ValueGeneratedNever();
        goal.Property(item => item.Type).HasConversion<string>();
        goal.Property(item => item.Status).HasConversion<string>();
        goal.Property(item => item.Version).IsConcurrencyToken();
        goal.HasIndex(item => new { item.UserId, item.ActiveSlot }).IsUnique();
    }
}
