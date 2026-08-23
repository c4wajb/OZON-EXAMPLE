using System.Text.Json;

namespace Warehouse.Shared;

public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
