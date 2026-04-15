namespace BatteryPowerLogger;

internal sealed record BatterySample(
    DateTime TimestampLocal,
    string BatteryName,
    string SensorName,
    float? DisplayPowerWatts,
    float SignedPowerWatts,
    string Status);
