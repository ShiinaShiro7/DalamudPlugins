using System.Security.Cryptography;
using System.Text.Json;
using DeepDungeon.Fsd.Core;
using DeepDungeon.Fsd.Dalamud.GameState;
using DeepDungeon.Fsd.Dalamud.Runtime;
using DeepDungeon.Fsd.Dalamud.Runtime.Scenarios;

namespace DeepDungeon.Fsd.Dalamud;

internal partial class FsdEngine
{
    private sealed record ProgressionCheckpoint(ulong Character, FarmingPlan Plan, SaveSlotSnapshot Slot,
        int CompletedCycles, int Failures, string SettingsFingerprint, string? InvalidSourceReason = null);

    private readonly string _checkpointPath;
    private ProgressionCheckpoint? _checkpoint;
    private (string Message, bool CanReplace)? _checkpointIssue;

    private bool ProgressionPauseLocked => _checkpoint != null ||
        _ddHost?.ActiveFarming?.Session.PersistPause != null;

    private bool CanRequestProgressionPause => !ProgressionPauseLocked &&
        _ddHost?.ActiveFarming?.CanRequestPause == true;

    private void LoadProgressionCheckpoint()
    {
        try
        {
            var checkpoint = ReadProgressionCheckpoint();
            if (checkpoint.InvalidSourceReason is { } reason)
            {
                _checkpointIssue = (reason, true);
                return;
            }
            _checkpoint = checkpoint;
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception ex)
        {
            _checkpointIssue = ($"无法读取暂停纪录：{ex.Message}",
                ex is JsonException or InvalidDataException);
            Service.Log.Error(ex, "[FSD] Progression checkpoint read failed");
        }
    }

    private ProgressionCheckpoint ReadProgressionCheckpoint()
    {
        var checkpoint = JsonSerializer.Deserialize<ProgressionCheckpoint>(File.ReadAllBytes(_checkpointPath));
        if (checkpoint is not { Character: > 0, CompletedCycles: >= 0, Failures: >= 0,
                Plan: { Mode: FarmingMode.DeepProgression, DungeonId: 1 or 2 or 4,
                    TargetCycles: > 0, HoldAfterClear: false, StopAfterFloor: null },
                Slot: { Index: >= 0, Empty: false, Enterable: true, RowFingerprint.Length: 64 },
                SettingsFingerprint.Length: 64 } ||
            checkpoint.Plan.SaveUse is not (SaveUse.Create or SaveUse.Prepared) ||
            checkpoint.Slot.StartFloor <= checkpoint.Plan.StartFloor ||
            checkpoint.Slot.StartFloor > checkpoint.Plan.TerminalEntryFloor ||
            checkpoint.Slot.StartFloor % 10 != 1 ||
            !checkpoint.Plan.Infinite && checkpoint.CompletedCycles >= checkpoint.Plan.TargetCycles)
            throw new InvalidDataException("暂停纪录内容无效。");
        return checkpoint;
    }

    private void WriteProgressionCheckpoint(ProgressionCheckpoint checkpoint, bool overwrite)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_checkpointPath)!);
        var temporary = _checkpointPath + ".tmp";
        File.WriteAllBytes(temporary, JsonSerializer.SerializeToUtf8Bytes(checkpoint));
        File.Move(temporary, _checkpointPath, overwrite);
    }

    private string SettingsFingerprint() =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(_configuration)));

    private void RequestProgressionPause()
    {
        if (!CanRequestProgressionPause || _ddHost is not { ActiveFarming: { } farming } host) return;
        ulong character = Service.PlayerState.ContentId;
        if (character == 0)
        {
            _farmingError = "无法辨认目前角色，请稍后再要求暂停。";
            return;
        }
        var session = farming.Session;
        var plan = session.Plan with
        {
            TargetCycles = host.TargetLoops, Infinite = host.Infinite,
            BandedEnabled = session.BandedEnabled, OpenGold = session.OpenGold,
            OpenSilver = session.OpenSilver, OpenBronze = session.OpenBronze
        };
        var completedCycles = host.CompletedLoops;
        var settings = SettingsFingerprint();
        session.PersistPause = slot => PersistProgressionCheckpoint(
            new(character, plan, slot, completedCycles, session.Failures, settings));
        _farmingError = null;
    }

    private string? PersistProgressionCheckpoint(ProgressionCheckpoint checkpoint)
    {
        if (Service.PlayerState.ContentId != checkpoint.Character || checkpoint.Slot.RowFingerprint is not { Length: 64 })
            return "无法验证目前角色与存盘数据，暂停纪录未写入。";

        _checkpoint = checkpoint;
        try
        {
            // A new pause can only be requested when no resumable checkpoint is loaded.
            WriteProgressionCheckpoint(checkpoint, overwrite: _checkpointIssue?.CanReplace == true);
            _checkpointIssue = null;
            return null;
        }
        catch (Exception ex)
        {
            Service.Log.Error(ex, "[FSD] Progression checkpoint write failed");
            return "写入暂停纪录失败。本次仍可尝试继续，重新加载前请先检查日志。";
        }
    }

    private FsdControlResult ResumeProgression()
    {
        if (_checkpoint is not { } checkpoint)
            return new(false, _checkpointIssue?.Message ?? "没有暂停中的死灵术士任务。");
        if (_currentInDeepDungeon || _dutyState?.IsInDuty == true || DutyState.IsClientTransitioning)
            return new(false, "请在副本外、过图完成后继续。");
        if (Service.LocalPlayer is not { IsDead: false } player || Service.PlayerState.ContentId != checkpoint.Character)
            return new(false, "请使用暂停任务时的角色继续。");
        if (checkpoint.Plan.DungeonId is 1 or 2 && player.ClassJob.RowId is not (23 or 31 or 38))
            return new(false, "死宫／天宫死灵术士模式仅支持机工士、吟游诗人、舞者。");
        if (SettingsFingerprint() != checkpoint.SettingsFingerprint)
            return new(false, "FSD 设置与暂停时不同。请还原原本的设置后重试。");

        var session = new FarmingSession(checkpoint.Plan);
        session.RestoreCheckpoint(checkpoint.Slot, checkpoint.Failures, checkpoint.Character, ConfirmProgressionResume,
            reason => InvalidateProgressionSource(checkpoint, reason));
        var started = TryStartOutsideDutyFsd(() => new FarmingScenario(session),
            checkpoint.Plan.TargetCycles, checkpoint.Plan.Infinite, null, out var error,
            resumePausedProgression: true, completedLoops: checkpoint.CompletedCycles);
        return new(started, error);
    }

    private void AbandonProgressionPause()
    {
        _checkpoint = null;
        _checkpointIssue = null;
        _farmingError = null;
        try
        {
            if (File.Exists(_checkpointPath))
                File.Delete(_checkpointPath);
            Service.Log.Info("[FSD] Progression pause abandoned by user.");
        }
        catch (Exception ex)
        {
            _farmingError = $"无法删除暂停纪录文件：{ex.Message}";
            Service.Log.Error(ex, "[FSD] Progression checkpoint delete failed");
        }
    }

    private void InvalidateProgressionSource(ProgressionCheckpoint checkpoint, string reason)
    {
        if (_checkpoint != checkpoint || Service.PlayerState.ContentId != checkpoint.Character)
            return;
        _checkpoint = null;
        string issue = $"原任务不可继续：{reason}";
        _checkpointIssue = (issue, false);
        try
        {
            if (File.Exists(_checkpointPath))
            {
                var contents = File.ReadAllBytes(_checkpointPath);
                if (JsonSerializer.Deserialize<ProgressionCheckpoint>(contents) != checkpoint)
                    throw new InvalidDataException("本机暂停纪录已由其他操作变更。");
                WriteProgressionCheckpoint(checkpoint with { InvalidSourceReason = issue }, overwrite: true);
                _checkpointIssue = (issue, true);
            }
        }
        catch (Exception ex)
        {
            _checkpointIssue = ($"{issue} 暂停纪录更新失败：{ex.Message}", false);
            Service.Log.Error(ex, "[FSD] Could not mark the checkpoint source invalid.");
        }
    }

    private string? ConfirmProgressionResume()
    {
        if (_checkpoint is not { } checkpoint || Service.PlayerState.ContentId != checkpoint.Character ||
            SettingsFingerprint() != checkpoint.SettingsFingerprint)
            return "入场期间角色或 FSD 设置已变更，请检查暂停纪录。";

        try
        {
            if (File.Exists(_checkpointPath) &&
                JsonSerializer.Deserialize<ProgressionCheckpoint>(File.ReadAllBytes(_checkpointPath)) != checkpoint)
                return "入场期间本机暂停纪录已变更，请检查后重试。";
            File.Delete(_checkpointPath);
            _checkpoint = null;
            _checkpointIssue = null;
            return null;
        }
        catch (Exception ex)
        {
            Service.Log.Error(ex, "[FSD] Progression checkpoint could not be consumed");
            return "已入场，但无法清除暂停纪录。FSD 已停止。";
        }
    }
}
