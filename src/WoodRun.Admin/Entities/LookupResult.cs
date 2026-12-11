using System.Text.Json;
using WoodRun.Schema.Errors;

namespace WoodRun.Admin.Entities;

internal sealed record LookupResult(JsonElement? Row, DaoError? Error);
