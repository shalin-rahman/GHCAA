using GHCAA.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GHCAA.Infrastructure.Data.Configurations
{
    public class MemberConfiguration : IEntityTypeConfiguration<Member>
    {
        public void Configure(EntityTypeBuilder<Member> builder)
        {
            builder.HasKey(m => m.Id);

            builder.Property(m => m.FullName)
                .HasMaxLength(200);

            builder.HasIndex(m => m.Email).IsUnique();
            builder.HasIndex(m => m.NID).IsUnique();
            builder.HasIndex(m => m.MobileNo).IsUnique();
            // 88.1: many members have no number yet, so only filled numbers must be unique.
            builder.HasIndex(m => m.MembershipNumber).IsUnique().HasFilter("\"MembershipNumber\" IS NOT NULL");

            // 24.37: Admin member listing queries filter heavily on both Status and IsArchived.
            builder.HasIndex(m => new { m.Status, m.IsArchived });

            // 98.11: the member list ranks a page by counting members with more points.
            builder.HasIndex(m => m.ContributionPoints);

            builder.HasQueryFilter(m => !m.IsArchived);
        }
    }
}
