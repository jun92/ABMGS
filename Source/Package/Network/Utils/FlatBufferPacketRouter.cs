using Google.FlatBuffers;
using Microsoft.Extensions.Logging;
using SyncnetPlatform.Enums;
using SyncnetPlatform.Interfaces.Actors;
using SyncnetPlatform.Interfaces.Network.Handlers;
using SyncnetPlatform.Interfaces.Network.Utils;
using SyncnetPlatform.Network.Attributes;
using SyncnetPlatform.Protocols.Generated;
using SyncnetPlatform.Utils.Telemetry;
using System;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SyncnetPlatform.Network.Utils;

public partial class FlatBufferPacketRouter : IPacketRouter
{
    private record PacketHandlerInfo(Func<object, Task> HandlerFunc, string MethodName);
    private readonly ILogger<FlatBufferPacketRouter> _logger;
    private readonly SyncnetMetricsService _metricsService;
    private static readonly ConcurrentDictionary<SystemPacket, string> _packetTypeNames = new();
    private readonly Dictionary<SystemPacket, PacketHandlerInfo> _packetHandlerTable = [];
    private readonly Dictionary<SystemPacket, Func<PacketWrapper, object>> _paramExtractionFuncTable = [];

    public FlatBufferPacketRouter(ILogger<FlatBufferPacketRouter> logger, SyncnetMetricsService metricsService)
    {
        _logger = logger;
        _metricsService = metricsService;
    }
    public async Task Execute(PacketWrapper packetWrapper)
    {
        if(_paramExtractionFuncTable.TryGetValue(packetWrapper.SystemPacketType, out var paramGetfunc))
        {
            if(_packetHandlerTable.TryGetValue(packetWrapper.SystemPacketType, out var handlerInfo))
            {
                var packetName = _packetTypeNames.GetOrAdd(packetWrapper.SystemPacketType, t => t.ToString());
                using var methodActivity = SyncnetTelemetry.Trace.StartActivity(handlerInfo.MethodName, ActivityKind.Internal);
                methodActivity?.SetTag("packet.type", packetName);

                long startTime = Stopwatch.GetTimestamp();
                try
                {
                    await handlerInfo.HandlerFunc(paramGetfunc(packetWrapper));
                    _metricsService.RecordPacketProcessed(packetName, Stopwatch.GetElapsedTime(startTime).TotalMilliseconds, "Success");
                }
                catch (Exception)
                {
                    _metricsService.RecordPacketProcessed(packetName, Stopwatch.GetElapsedTime(startTime).TotalMilliseconds, "Error");
                    throw;
                }
                return;
            }
        }
        _logger.LogError("Not found the handler function for type of {PacketType}", packetWrapper.SystemPacketType);
    }
    public Task Execute(object packet)
    {
        return Execute((PacketWrapper)packet);
    }
    public void BuildParamExtractionFuncs<PacketWrapperType>() where PacketWrapperType : IFlatbufferObject
    {
        foreach (MethodInfo method in typeof(PacketWrapper).GetMethods())
        {
            if (!method.Name.StartsWith(nameof(PacketSuffix.SystemPacket)))
            {
                continue;
            }

            if (!Enum.TryParse(method.ReturnType.Name, out SystemPacket packetType))
            {
                continue;
            }

            _paramExtractionFuncTable[packetType] = FunctionBuilder.BuildFunctionWithReturnType<PacketWrapper>(method);
            LogFoundAndStoredTheFunctionForGettingTypeOfPackettype(packetType);
        }
    }
    public void BuildPacketHandlerFunctions<PacketHandlerType>(PacketHandlerType handler) where PacketHandlerType : IPacketHandler
    {
        foreach (MethodInfo method in handler.GetType().GetMethods())
        {
            LogProcessingMethodMethodname(method.Name);
            PacketHandlerAttribute? attr = method.GetCustomAttribute<PacketHandlerAttribute>();
            if (attr == null)
            {
                continue;
            }

            if (!Enum.TryParse(attr.PacketType.Name, out SystemPacket packetType))
            {
                continue;
            }

            string methodName = $"{handler.GetType().Name}.{method.Name}";
            _packetHandlerTable[packetType] = new PacketHandlerInfo(FunctionBuilder.BuildFunctionWithParameterType(handler, method), methodName);
            LogNowBindedTheTypeOfPackettypeToTheFunctionMethodname(packetType, method.Name);
        }
       
    }

    [LoggerMessage(LogLevel.Trace, "Found and stored the function for getting type of {PacketType}")]
    partial void LogFoundAndStoredTheFunctionForGettingTypeOfPackettype(SystemPacket packetType);

    [LoggerMessage(LogLevel.Information, "Processing method: {MethodName}")]
    partial void LogProcessingMethodMethodname(string methodName);

    [LoggerMessage(LogLevel.Information, "Now binded the type of {PacketType} to the function: {MethodName}")]
    partial void LogNowBindedTheTypeOfPackettypeToTheFunctionMethodname(SystemPacket packetType, string methodName);
}
