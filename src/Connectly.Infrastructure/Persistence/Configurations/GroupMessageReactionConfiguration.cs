using Connectly.Domain.Entities.Groups;
using Connectly.Domain.Entities.Reactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Connectly.Infrastructure.Persistence.Configurations;

public class GroupMessageReactionConfiguration : IEntityTypeConfiguration<GroupMessageReaction>
{
    public void Configure(EntityTypeBuilder<GroupMessageReaction> b)
    {
        b.ToTable("GroupMessageReactions");
        b.HasKey(x => new { x.GroupMessageId, x.UserId });   // one reaction per user and message

        b.HasOne<GroupMessage>().WithMany().HasForeignKey(x => x.GroupMessageId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
