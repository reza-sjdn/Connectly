using Connectly.Domain.Entities.Chats;
using Connectly.Domain.Entities.UserProfiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Connectly.Infrastructure.Persistence.Configurations;

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> b)
    {
        b.ToTable("Messages");
        b.Property(x => x.Content).IsRequired().HasMaxLength(2000);
        b.Property(x => x.AttachmentKey).HasMaxLength(260);
        b.Property(x => x.AttachmentFileName).HasMaxLength(255);
        b.Property(x => x.AttachmentContentType).HasMaxLength(100);
        b.Property(x => x.AttachmentWaveform).HasMaxLength(200);
        b.HasIndex(x => new { x.ConversationId, x.CreatedAtUtc });

        b.HasOne(x => x.Conversation).WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<UserProfile>().WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
    }
}
