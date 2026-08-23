using System.Text.Json;

namespace Warehouse.EventBus.Events;

// Wire format for everything that goes through the bus.
public static class EventJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
