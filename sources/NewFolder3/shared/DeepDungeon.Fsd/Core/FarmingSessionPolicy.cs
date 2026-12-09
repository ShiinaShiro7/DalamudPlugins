namespace DeepDungeon.Fsd.Core;

public readonly record struct FarmingAttemptResult(int EntryFloor, bool DutyCompleted,
    bool DutyFailed, bool HarvestCompleted, bool Aborted);

public readonly record struct FarmingSessionDecision(bool CountCycle, int NextFloor,
    bool DeleteOwnedSave, bool RecoverFailure, string Error);

public static class FarmingSessionPolicy
{
    public static bool ReachedStopBoundary(FarmingPlan plan, in FarmingAttemptResult result) =>
        plan.Mode == FarmingMode.DeepProgression && plan.StopAfterFloor is { } limit &&
        result.DutyCompleted && !result.DutyFailed && !result.Aborted && result.EntryFloor + 9 >= limit;

    public static FarmingSessionDecision Decide(FarmingPlan plan, in FarmingAttemptResult result)
    {
        bool ownsSave = plan.SaveUse == SaveUse.Create;
        bool preparedProgression = plan.Mode == FarmingMode.DeepProgression && plan.SaveUse == SaveUse.Prepared;
        if (plan.HoldOnFailure && (result.DutyFailed || result.Aborted))
            return new(false, result.EntryFloor, false, false, "诊断已停止；保留副本与存盘，等待人工处理。");
        if (result.Aborted)
            return preparedProgression
                ? new(false, result.EntryFloor, false, false, "本组未正常通关；既有存盘不做删除，请检查后手动处理。")
                : new(false, plan.StartFloor, ownsSave, true, string.Empty);
        if (result.DutyFailed)
            return preparedProgression
                ? new(false, result.EntryFloor, false, false, "攻略失败；既有存盘不做删除，请检查后手动处理。")
                : plan.Mode == FarmingMode.DeepProgression
                    ? new(false, plan.StartFloor, true, true, string.Empty)
                    : new(false, plan.StartFloor, ownsSave, true, string.Empty);
        if (plan.ReusesSave)
            return new(result.HarvestCompleted, 0, false, false,
                result.HarvestCompleted ? string.Empty : "采集未正常收尾，未计完成次数。");
        if (!result.DutyCompleted)
            return preparedProgression
                ? new(false, result.EntryFloor, false, false, "本组通关状态无法确认；既有存盘不做删除，请检查后手动处理。")
                : new(false, plan.StartFloor, ownsSave, true, string.Empty);
        if (plan.Mode == FarmingMode.DeepProgression)
        {
            int terminalEntry = plan.DungeonId == 1 ? 191 : 91;
            if (result.EntryFloor < 1 || result.EntryFloor > terminalEntry || result.EntryFloor % 10 != 1)
                return new(false, result.EntryFloor, false, false, "攻略起点无效，停止接续。");
            return result.EntryFloor >= terminalEntry
                ? new(true, plan.StartFloor, !preparedProgression, false, string.Empty)
                : new(false, result.EntryFloor + 10, false, false, string.Empty);
        }
        return new(true, plan.StartFloor, ownsSave, false, string.Empty);
    }
}
