using System.Text.Json;

namespace WoodRun.Admin.Paging;

internal sealed record KeyedRow(byte[] Key, JsonElement Row);
