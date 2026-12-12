using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo slot calendars of the executors: demo and interview slots for the next working days.
/// Idempotent: any slot stops it.
/// </summary>
public static class DemoSlotSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.DemoSlots.AnyAsync(cancellationToken))
        {
            return;
        }

        var sellers = await db.Sellers
            .Where(seller => seller.State == SellerState.Active)
            .OrderBy(seller => seller.Name)
            .ToListAsync(cancellationToken);
        if (sellers.Count == 0)
        {
            return;
        }

        // The demo calendar starts from the next day at 10:00 UTC and gives every executor two demo
        // slots and one interview slot, so the booking flow always has free slots.
        var start = DateTime.UtcNow.Date.AddDays(1).AddHours(10);
        var slots = new List<DemoSlot>();
        for (var index = 0; index < sellers.Count; index++)
        {
            var seller = sellers[index];
            slots.Add(new DemoSlot(seller.Name, DemoSlotKind.Demo, start.AddDays(index % 2), 45));
            slots.Add(new DemoSlot(seller.Name, DemoSlotKind.Demo, start.AddDays(index % 2).AddHours(3), 45));
            slots.Add(new DemoSlot(seller.Name, DemoSlotKind.Interview, start.AddDays(1 + index % 2).AddHours(1), 30));
        }

        db.DemoSlots.AddRange(slots);
        await db.SaveChangesAsync(cancellationToken);
    }
}
