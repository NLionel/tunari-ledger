namespace TunariLedger.Application;

public interface ICurrentUser
{
    Guid OwnerId { get; }
}
