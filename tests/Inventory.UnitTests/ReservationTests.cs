using Warehouse.Inventory.API.Model;

namespace Warehouse.Inventory.UnitTests;

public class ReservationTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Hold_starts_active()
    {
        var reservation = Reservation.Hold(Guid.CreateVersion7(), "dc-msk-fresh-1", "MILK-1L", 2, Now);

        Assert.False(reservation.IsReleased);
        Assert.Null(reservation.ReleasedAt);
        Assert.Equal(Now, reservation.CreatedAt);
    }

    [Fact]
    public void TryRelease_releases_an_active_hold_once()
    {
        var reservation = Reservation.Hold(Guid.CreateVersion7(), "dc-msk-fresh-1", "MILK-1L", 2, Now);
        var releasedAt = Now.AddMinutes(5);

        Assert.True(reservation.TryRelease(releasedAt));
        Assert.True(reservation.IsReleased);
        Assert.Equal(releasedAt, reservation.ReleasedAt);
    }

    [Fact]
    public void TryRelease_is_idempotent_for_redelivered_events()
    {
        var reservation = Reservation.Hold(Guid.CreateVersion7(), "dc-msk-fresh-1", "MILK-1L", 2, Now);
        reservation.TryRelease(Now.AddMinutes(5));

        Assert.False(reservation.TryRelease(Now.AddMinutes(9)));
        Assert.Equal(Now.AddMinutes(5), reservation.ReleasedAt);
    }

    [Fact]
    public void Hold_rejects_a_non_positive_quantity()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => Reservation.Hold(Guid.CreateVersion7(), "dc-msk-fresh-1", "MILK-1L", 0, Now));
}
