namespace MidstreamHub.Domain.Common;

public abstract class EntityBase<TId>
    where TId : notnull
{
    public TId Id { get; set; } = default!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
