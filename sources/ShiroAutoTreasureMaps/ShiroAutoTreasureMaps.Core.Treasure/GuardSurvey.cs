using Dalamud.Game.ClientState.Objects.Types;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal readonly record struct GuardSurvey(int Ours, int Others, IBattleNpc? Nearest);
