using System;

namespace TheOmenDen.TimeSeriesDeserializer.Generator.Shared;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public sealed class GenerateTimeSeriesContextAttribute : Attribute { }