using System;

namespace ShiroAutoTreasureMaps.Core;

public readonly record struct RunLogLine(long Sequence, DateTime AtUtc, RunLogLevel Level, string Source, string Message, string? Detail, int Repeat);
