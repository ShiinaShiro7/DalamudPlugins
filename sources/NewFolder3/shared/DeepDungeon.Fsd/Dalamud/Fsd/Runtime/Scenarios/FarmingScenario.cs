using Dalamud.Plugin.Services;
using DeepDungeon.Fsd.Core;
using DeepDungeon.Fsd.Dalamud.GameState;
using DeepDungeon.Fsd.Dalamud.Runtime.Entry;

namespace DeepDungeon.Fsd.Dalamud.Runtime.Scenarios;

/// <summary>One entry/exit attempt. Session owns continuation, prepared source and climb progress.</summary>
internal sealed class FarmingScenario(FarmingSession session) : IScenario
{
    private readonly DungeonData _dungeon = DungeonCatalog.TryGetByDungeonId(session.Plan.DungeonId, out var d)
        ? d
        : DungeonCatalog.PilgrimsTraverse;
    private RunContext? _context;
    private DungeonEntryController? _entry;
    private DungeonEntryController? _verification;
    private DungeonExitController? _exit;
    private GenericDeleteSaveFlow? _delete;
    private bool _creatingSave, _entered, _restDone, _complete, _recoverFailure, _aborted;
    private int _entryFloor;
    internal bool CanRequestPause => _entered && !_complete &&
        session.Plan is { Mode: FarmingMode.DeepProgression, HoldAfterClear: false, StopAfterFloor: null } &&
        _context is { Duty.IsInDuty: true, DutyFailureObserved: false, AttemptAborted: false };

    public string Name => $"{DungeonShortLabel(session.Plan.DungeonId)} {session.Plan.DisplayName} ({(session.Plan.SaveUse == SaveUse.Prepared ? session.Source.Description : $"{session.NextFloor} 层")})";
    public bool IsComplete => _complete;
    public bool ShouldLoop => !_aborted;
    public bool CountsAsCycle { get; private set; }
    public bool RecoversDutyFailure => _recoverFailure;
    public bool RequiresDutyCompletionEvent => !session.Plan.ReusesSave && !_recoverFailure && !_aborted;

    public void Initialize(RunContext context)
    {
        _context = context;
        context.ResetAttemptState();
        context.FarmingPlan = session.Plan;
        var plan = session.Plan;
        context.RunOptions.Set(new RunOptions
        {
            OpenGold = session.OpenGold,
            OpenSilver = session.OpenSilver,
            OpenBronze = session.OpenBronze,
            BandedEnabled = session.BandedEnabled,
            HarvestChestsRequired = plan.Mode == FarmingMode.Aetherpool,
            DiscoveryOnly = plan.Mode == FarmingMode.HoardDiscovery,
            LeaveMode = LeaveMode.AfterFinishDungeon,
            RequireValidatedAbandonPrompt = true
        });
        // Entry/attachment is selected from fresh observations in Update.
        // Until then no floor controller may act on this attempt.
        context.EntryReadyForDuty = false;
    }

    public void Update(IFramework framework)
    {
        var ctx = _context;
        if (ctx == null || _complete) return;
        if (ctx.StatusIsError) { _complete = true; return; }
        if (ctx.TerminalReviewRequested)
        {
            _aborted = true;
            _complete = true;
            return;
        }
        if (!_entered && !TryEnterDuty(ctx)) return;
        if (ctx.Duty.StateReadFailed || ctx.Duty.IsTransitioning || DutyState.IsClientTransitioning) return;
        ObserveDutyCompletion(ctx);
        if (session.Plan.HoldAfterClear && ctx.DutyCompletionObserved &&
            !ctx.DutyFailureObserved && !ctx.TerminalRewardsRequired)
        {
            ctx.EntryReadyForDuty = false;
            ctx.Navigator.CancelAll();
            ctx.StatusLine = "王战已通关；保留副本现场，未退本、未清理存盘。";
            _aborted = true;
            _complete = true;
            Service.Log.Info("[Farming] HoldAfterClear: retaining duty and owned save for exit validation");
            return;
        }
        if (ctx.Duty.IsInDuty)
        {
            if (ctx.AttemptAborted)
            {
                _aborted = true;
                if (ctx.TryHoldFailedAttempt(ctx.AttemptAbortReason)) return;
                RequestLeave();
                return;
            }
            if (ctx.DutyFailureObserved)
            {
                if (ctx.TryHoldFailedAttempt("攻略失败")) return;
                if (session.Plan.Mode == FarmingMode.DeepProgression)
                {
                    _recoverFailure = true;
                    RequestLeave();
                }
                return;
            }
            if (session.Plan.ReusesSave && (ctx.Duty.IsBossFloor || ctx.Duty.Floor >= 30 || ctx.HarvestComplete))
            {
                if (!ctx.HarvestComplete)
                {
                    _aborted = true;
                    ctx.AttemptAborted = true;
                    ctx.AttemptAbortReason = "已到存盘保护边界；停止速刷，不计完成轮数。";
                }
                else ctx.HarvestComplete = true;
                RequestLeave();
            }
            return;
        }

        if (ctx.TerminalRewardsRequired && ctx.DutyCompletionObserved && !ctx.DutyFailureObserved)
        {
            ctx.StatusLine = ctx.TerminalRoomObserved
                ? "最终奖励房尚未完成验收；FSD 已停止，请检查终局奖励纪录。"
                : "尚未观测到最终奖励房；FSD 已停止并保留现场，请检查终局对象与奖励。";
            ctx.StatusIsError = true;
            _complete = true;
            return;
        }
        _exit ??= new(returnToEntrance: true, entranceNpcBaseId: _dungeon.NpcDataId);
        if (!_restDone)
        {
            if (!_exit.IsPrepared) _exit.Prepare(ctx);
            if (_exit.Update() != ExitOutcome.Completed) return;
            _restDone = true;
        }
        _aborted |= ctx.AttemptAborted;
        var result = new FarmingAttemptResult(
            _entryFloor, ctx.DutyCompletionObserved, ctx.DutyFailureObserved, ctx.HarvestComplete, _aborted);
        if (FarmingSessionPolicy.ReachedStopBoundary(session.Plan, result))
        {
            _aborted = true; // Stop the host before it can construct the next entry attempt.
            _complete = true;
            ctx.StatusLine = $"已通过 {session.Plan.StopAfterFloor} 层；停止并保留存盘，等待验收。";
            Service.Log.Info($"[Farming] Progression stop boundary reached: cleared={_entryFloor + 9}, next={_entryFloor + 10}, ownedSlot={session.OwnedSlot}");
            return;
        }
        var decision = FarmingSessionPolicy.Decide(session.Plan, result);
        if (session.PersistPause is { } persistPause)
        {
            if (!result.DutyCompleted || result.DutyFailed || result.Aborted || decision.Error.Length > 0)
            {
                FinishPause(ctx, "本组未正常通关，没有可续跑的存盘。", error: true);
                return;
            }
            if (!decision.CountCycle)
            {
                VerifyPauseSave(ctx, decision.NextFloor, persistPause);
                return;
            }
        }
        if (session.Plan.ReusesSave)
        {
            _verification ??= new(_dungeon, session.Source.ExpectedFloor ?? 0, prepared: session.Source, verifyOnly: true);
            if (!_verification.IsPrepared) _verification.Prepare(ctx);
            if (_verification.Update().Outcome == EntryOutcome.Pending) return;
            if (ctx.StatusIsError) { _complete = true; return; }
        }
        if (decision.DeleteOwnedSave)
        {
            if (session.OwnedSlot < 0)
            {
                ctx.StatusLine = "无法识别本任务创建的存盘；停止清理。";
                ctx.StatusIsError = true;
                _complete = true;
                return;
            }
            if (_delete == null)
            {
                _delete = new GenericDeleteSaveFlow(_dungeon,
                    session.OwnedSlot, slots => ValidateOwnedSave(slots));
                _delete.Prepare(ctx);
            }
            if (!_delete.Update(framework)) return;
            if (ctx.StatusIsError) { _complete = true; return; }
            session.ConfirmOwnedSaveDeleted();
        }
        CountsAsCycle = decision.CountCycle;
        _recoverFailure = decision.RecoverFailure;
        session.CompleteAttempt(decision, ctx.HoardDiscoveries);
        if (session.PersistPause != null)
        {
            FinishPause(ctx, "已完成最终层与收尾，任务已停止。");
            return;
        }
        if (decision.Error.Length > 0)
        {
            ctx.StatusLine = ctx.AttemptAbortReason + decision.Error + " FSD 已停止。";
            ctx.StatusIsError = true;
        }
        else if (decision.RecoverFailure && session.Failures >= 3)
        {
            ctx.StatusLine = ctx.AttemptAbortReason + "连续 3 次攻略失败；FSD 已停止。";
            ctx.StatusIsError = true;
        }
        else
            ctx.StatusLine = decision.RecoverFailure ? $"攻略失败 {session.Failures} 次；从第 {session.NextFloor} 层重开。"
                : decision.CountCycle ? "本轮完成；存盘收尾已验证。"
                : $"本组通关；将接续 {session.NextFloor} 层。";
        Service.Log.Info($"[Farming] mode={session.Plan.Mode}, entry={_entryFloor}, clear={ctx.DutyCompletionObserved}, failure={ctx.DutyFailureObserved}, harvest={ctx.HarvestComplete}, discoveries={ctx.HoardDiscoveries}, aborted={_aborted}, reason={ctx.AttemptAbortReason}, cycle={CountsAsCycle}, next={session.NextFloor}, deleteOwned={decision.DeleteOwnedSave}, source={session.Source.Description}");
        _complete = true;
    }

    private void VerifyPauseSave(RunContext ctx, int nextFloor, Func<SaveSlotSnapshot, string?> persist)
    {
        if (session.OwnedSlot < 0)
        {
            FinishPause(ctx, "无法辨认本任务的存盘槽位。", error: true);
            return;
        }
        if (_verification == null)
        {
            session.Source.ConfigureForEntry(false, nextFloor, session.OwnedSlot, session.Plan.MaxFloor);
            _verification = new(_dungeon, nextFloor, prepared: session.Source, verifyOnly: true);
            _verification.Prepare(ctx);
        }
        var result = _verification.Update();
        if (result.Outcome == EntryOutcome.Pending) return;
        if (result.Outcome != EntryOutcome.SourceVerified || session.Source.Pinned is not { } slot)
        {
            FinishPause(ctx, result.Reason, error: true);
            return;
        }
        var error = persist(slot);
        FinishPause(ctx, error ?? $"已暂停。继续时从第 {nextFloor} 层开始。", error != null);
    }

    private void FinishPause(RunContext ctx, string status, bool error = false)
    {
        _aborted = true;
        _complete = true;
        ctx.StatusLine = status;
        ctx.StatusIsError = error;
        ctx.RecordDiagnostic?.Invoke(error ? "farming-pause-failed" : "farming-pause-complete",
            new { floor = _entryFloor, slot = session.OwnedSlot, status });
    }

    private bool TryEnterDuty(RunContext ctx)
    {
        if (session.ResumeCharacter is { } character && Service.PlayerState.ContentId != character)
        {
            ctx.StatusLine = "继续期间角色已变更，请使用暂停时的角色重试。";
            ctx.StatusIsError = true;
            return false;
        }

        // An entry controller owns its selected source and UI confirmation.
        // Do not bypass it by attaching when its own entry arrives in-game.
        if (_entry == null)
        {
            var facts = new FarmingEntryFacts(
                !ctx.Duty.StateReadFailed && !ctx.Duty.IsTransitioning && !DutyState.IsClientTransitioning,
                ctx.Duty.IsInDuty, ctx.Duty.DungeonId, ctx.Duty.Floor);
            var decision = FarmingEntryPolicy.Decide(facts, _dungeon.DutyDungeonId, session.NextFloor, session.OwnedSlot);
            ctx.StatusLine = decision.Reason;
            if (decision.Action == FarmingEntryAction.Wait) return false;
            ctx.RecordDiagnostic?.Invoke("farming-entry-observed", new
            {
                action = decision.Action.ToString(), facts, expectedDungeon = _dungeon.DutyDungeonId,
                entryFloor = session.NextFloor, ownedSlot = session.OwnedSlot
            });
            if (decision.Action == FarmingEntryAction.Conflict)
            {
                ctx.StatusIsError = true;
                return false;
            }
            if (decision.Action == FarmingEntryAction.Attach)
            {
                if (session.ConfirmResume != null)
                {
                    ctx.StatusLine = "继续前须在副本外验证原存盘。";
                    ctx.StatusIsError = true;
                    return false;
                }
                BeginDuty(ctx, session.NextFloor);
                ctx.PreparedSaveDescription = $"原副本接续，存盘 {session.OwnedSlot + 1}，起点 {_entryFloor} 层";
                ctx.StatusLine = $"原副本接续：第 {ctx.Duty.Floor} 层。";
                Service.Log.Info($"[Farming] Resumed existing duty: floor={ctx.Duty.Floor}, entryFloor={_entryFloor}, ownedSlot={session.OwnedSlot}, holdOnFailure={session.Plan.HoldOnFailure}");
                return true;
            }
            if (session.Plan.SaveUse == SaveUse.Prepared || session.OwnedSlot >= 0)
            {
                bool needsJobMatch = session.Plan.Mode == FarmingMode.DeepProgression &&
                    session.Plan.SaveUse == SaveUse.Prepared && session.OwnedSlot < 0;
                string? jobName = needsJobMatch ? CurrentJobName() : null;
                if (needsJobMatch && jobName == null)
                {
                    ctx.StatusLine = "无法读取当前职业，无法匹配既有存盘。";
                    ctx.StatusIsError = true;
                    return false;
                }
                var source = session.PrepareSource(jobName);
                _entry = new(_dungeon, source.ExpectedFloor ?? 0, prepared: source);
            }
            else
            {
                _creatingSave = true;
                _entry = new(_dungeon, session.NextFloor, preferredSlot: 0);
            }
            _entry.Prepare(ctx);
        }
        var entry = _entry.Update();
        if (entry.Outcome == EntryOutcome.SourceConflict)
            session.RejectResumeSource?.Invoke(entry.Reason);
        if (entry.Outcome != EntryOutcome.Entered) return false;
        if (ctx.Duty.DungeonId != _dungeon.DutyDungeonId || ctx.Duty.Floor != entry.Floor)
        {
            ctx.StatusLine = "入场地宫／楼层与来源不符；请手动退本并检查存盘。";
            ctx.StatusIsError = true;
            return false;
        }
        if (_creatingSave && !session.BindCreatedSave(entry.Slot))
        {
            ctx.StatusLine = "入场来源未由本任务创建；停止自动化，请手动退本。";
            ctx.StatusIsError = true;
            return false;
        }
        if (!_creatingSave && session.OwnedSlot < 0 &&
            session.Plan.Mode == FarmingMode.DeepProgression && session.Plan.SaveUse == SaveUse.Prepared)
        {
            session.BindCreatedSave(entry.Slot);
            Service.Log.Info($"[Farming] Prepared progression source bound: slot={entry.Slot}, floor={entry.Floor}");
        }
        if (session.ConfirmResume is { } confirmResume)
        {
            if (confirmResume() is { } error)
            {
                ctx.StatusLine = error;
                ctx.StatusIsError = true;
                return false;
            }
            session.MarkResumed();
        }
        BeginDuty(ctx, entry.Floor);
        return true;
    }

    private void BeginDuty(RunContext ctx, int entryFloor)
    {
        _entryFloor = entryFloor;
        _entered = true;
        ctx.TerminalRewardsRequired =
            _entryFloor == 91 && ResultAltarPolicy.TryGet(_dungeon.DungeonId, 100, out _) ||
            _entryFloor == 191 && Potd200RewardPolicy.IsTerminal(_dungeon.DungeonId, 200);
        ctx.EntryReadyForDuty = true;
    }

    private void ObserveDutyCompletion(RunContext ctx)
    {
        // This result can predate FSD attachment. Use the same current evidence
        // for normal entry and attachment, then retain it through exit/cleanup.
        if (ctx.DutyCompletionObserved || ctx.DutyFailureObserved || !ctx.Duty.IsInDuty ||
            ctx.Duty.DungeonId != _dungeon.DutyDungeonId || ctx.Duty.Floor < _entryFloor ||
            ctx.Duty.Floor >= _entryFloor + 10 || !ctx.Duty.IsBossFloor || !ctx.Duty.PassageOpen ||
            Service.DutyState.IsDutyStarted ||
            Service.Condition[global::Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat] ||
            Service.LocalPlayer is not { IsDead: false }) return;
        ctx.MarkDutyCompleted();
        ctx.RecordDiagnostic?.Invoke("observed-completed-duty", new
        {
            floor = ctx.Duty.Floor, passageOpen = ctx.Duty.PassageOpen, ownedSlot = session.OwnedSlot
        });
    }

    internal FarmingSession Session => session;
    private static string? CurrentJobName()
    {
        try
        {
            if (Service.LocalPlayer is not { } player) return null;
            var row = player.ClassJob.ValueNullable;
            if (!row.HasValue) return null;
            var name = row.Value.Name.ExtractText().Trim();
            return name.Length > 0 ? name : null;
        }
        catch { return null; }
    }
    private static string DungeonShortLabel(uint dungeonId) => dungeonId switch
    {
        1 => "死宫",
        2 => "天宫",
        _ => "PT"
    };
    private string? ValidateOwnedSave(IReadOnlyList<SaveSlotSnapshot> slots) =>
        OwnedSavePolicy.ValidateForDeletion(slots, session.OwnedSlot, _entryFloor, session.Source.Pinned);
    private void RequestLeave() => _context?.RunOptions.Update(o => o.LeaveMode = LeaveMode.Immediate);
    public void Dispose()
    {
        _entry?.Dispose();
        _verification?.Dispose();
        _exit?.Dispose();
        _context = null;
    }
}
