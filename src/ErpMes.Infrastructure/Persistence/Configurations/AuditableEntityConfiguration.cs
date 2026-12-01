using ErpMes.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations;

internal abstract class AuditableEntityConfiguration<TEntity> : IEntityTypeConfiguration<TEntity>
    where TEntity : BaseAuditableEntity
{
    public void Configure(EntityTypeBuilder<TEntity> builder)
    {
        builder.HasKey(entity => entity.Id);
        builder.Property(entity => entity.Id).UseIdentityColumn();

        builder.Property(entity => entity.CreatedAtUtc).IsRequired();
        builder.Property(entity => entity.CreatedBy).HasMaxLength(200);

        builder.Property(entity => entity.UpdatedAtUtc);
        builder.Property(entity => entity.UpdatedBy).HasMaxLength(200);

        builder.Property(entity => entity.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(entity => entity.DeletedAtUtc);
        builder.Property(entity => entity.DeletedBy).HasMaxLength(200);

        ConfigureEntity(builder);
    }

    protected abstract void ConfigureEntity(EntityTypeBuilder<TEntity> builder);
}
