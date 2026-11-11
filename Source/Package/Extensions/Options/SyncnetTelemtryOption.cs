using System.ComponentModel.DataAnnotations;

namespace SyncnetPlatform.Extensions.Options;

public class SyncnetTelemetryOption
{
    public TelemetryEndpoint Logging { get; set; } = new();
    public TelemetryEndpoint Trace { get; set; } = new();
    public TelemetryEndpoint Metric { get; set; } = new();
}