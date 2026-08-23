namespace Warehouse.Orders.Domain.SeedWork;

public abstract class Entity
{
    private List<INotification>? _domainEvents;

    public virtual Guid Id { get; protected set; }

    public IReadOnlyCollection<INotification> DomainEvents => _domainEvents?.AsReadOnly() ?? [];

    public void AddDomainEvent(INotification domainEvent)
    {
        _domainEvents ??= [];
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents() => _domainEvents?.Clear();

    public bool IsTransient() => Id == default;

    public override bool Equals(object? obj)
    {
        if (obj is not Entity other || obj.GetType() != GetType())
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return !other.IsTransient() && !IsTransient() && other.Id == Id;
    }

    public override int GetHashCode() => IsTransient() ? base.GetHashCode() : Id.GetHashCode();

    public static bool operator ==(Entity? left, Entity? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(Entity? left, Entity? right) => !(left == right);
}
