using System;
using Glasswork;

namespace ShiroAutoTreasureMaps.Windows;

internal readonly record struct ThemeChoice(string Id, string Name, Func<Look> Dark, Func<Look> Light);
