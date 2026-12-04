using System;
using System.Collections.Generic;
using System.Text;

namespace SyncnetPlatform.Utils;

public static class Constants
{
    public static class Telemetry
    {
        public const string TraceSource = "Syncnet.Trace"; 
        public const string ConnectionMeterName = "SyncnetPlatform";
    }
    public static class Endpoints
    {
        public const string GameSessionWebSocket = "/ws/gamesession";
    }

    public static class Database
    {
        public const string PostgresConnectionName = "postgres";
        public const string RedisConnectionName = "redis";
    }
}
