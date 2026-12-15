using Connectly.Domain.Entities.Groups;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Connectly.Infrastructure.Persistence.Configurations;

public class GroupMessageConfiguration : IEntityTypeConfiguration<GroupMessage>
{
    public void Configure(EntityTypeBuilder<GroupMessage> b)
    {
        b.ToTable("GroupMessages");
        b.Property(x => x.Content).IsRequired().HasMaxLength(2000);
        b.Property(x => x.AttachmentKey).HasMaxLength(260);
        b.Property(x => x.AttachmentFileName).HasMaxLength(255);
        b.Property(x => x.AttachmentContentType).HasMaxLength(100);
        b.Property(x => x.AttachmentWaveform).HasMaxLength(200);
        b.HasIndex(x => new { x.GroupId, x.CreatedAtUtc });
        b.HasOne<Group>().WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
    }
}
