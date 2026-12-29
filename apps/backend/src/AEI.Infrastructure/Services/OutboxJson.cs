using System.Text.Json;
using System.Text.Json.Serialization;

namespace AEI.Infrastructure.Services;

/// <summary>
/// Serialização partilhada entre o writer (DomainEventService) e o reader
/// (OutboxDispatcher) — enums como string para payload legível.
/// </summary>
public static class OutboxJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
