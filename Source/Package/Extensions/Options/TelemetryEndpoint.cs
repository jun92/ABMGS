using OpenTelemetry.Exporter;

namespace SyncnetPlatform.Extensions.Options;
public class TelemetryEndpoint
{
    public string Endpoint { get; set; } = String.Empty;
    public OtlpExportProtocol Protocol { get; set; } = OtlpExportProtocol.Grpc;
}
