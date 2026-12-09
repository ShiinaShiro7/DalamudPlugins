using System;
using System.Numerics;
using DeepDungeon.Fsd.Core;
using DeepDungeon.Fsd.Dalamud.GameState;
using DeepDungeon.Fsd.Dalamud.Runtime.Navigation;
using global::Dalamud.Game.ClientState.Conditions;
using global::Dalamud.Game.ClientState.Objects.Enums;
using global::Dalamud.Game.ClientState.Objects.Types;

namespace DeepDungeon.Fsd.Dalamud.Runtime.Floor;

internal sealed partial class TerminalRoomController
{
    private ulong _potdRewardId;
    private uint _potdRewardEntityId;
    private TerminalRewardProfile _potdRewardProfile;
    private Vector3 _potdRewardPosition;
    private int? _potdRewardCountBefore;
    private long _potdRewardCompletionBefore;
    private DateTime _potdRewardBoundAt, _potdRewardDispatchedAt, _potdAtRewardRegion;

    private void UpdatePotd200(DateTime now)
    {
        var player = Service.LocalPlayer;
        if (player == null) return;
        IGameObject? reward = null;
        float nearest = float.MaxValue;
        foreach (var obj in Service.GameObjects)
        {
            if (obj.ObjectKind != ObjectKind.EventObj || !Potd200RewardPolicy.TryGet(obj.BaseId, out _)) continue;
            if (_potdRewardId != 0)
            {
                if (obj.GameObjectId == _potdRewardId && obj.EntityId == _potdRewardEntityId &&
                    obj.BaseId == _potdRewardProfile.BaseId) reward = obj;
            }
            else if (obj.IsTargetable && !_resultOpened.Contains(obj.GameObjectId))
            {
                float distance = Vector3.DistanceSquared(player.Position, obj.Position);
                if (distance < nearest) { nearest = distance; reward = obj; }
            }
        }
        if (_potdRewardDispatchedAt != default)
        {
            bool countKnown = DeepDungeonLootTracker.TryGetItemCount(_potdRewardProfile.ItemId, out var count, out _);
            bool inventoryReceived = countKnown && _potdRewardCountBefore is int before && count > before;
            // The game can accept the reward before the in-duty inventory reflects it.
            bool rewardConsumed = reward is { IsTargetable: false } &&
                _ctx.DutyCompletionSequence > _potdRewardCompletionBefore;
            if (!_ctx.DutyFailureObserved && (inventoryReceived || rewardConsumed))
            {
                _resultOpened.Add(_potdRewardId);
                RecordReplayEvent("result-reward-received", new
                {
                    actorId = _potdRewardId, _potdRewardProfile.BaseId, _potdRewardProfile.ItemId,
                    before = _potdRewardCountBefore, after = countKnown ? (int?)count : null,
                    completionBefore = _potdRewardCompletionBefore, completionNow = _ctx.DutyCompletionSequence,
                    evidence = inventoryReceived ? "inventory-increase" : "duty-completion-and-reward-consumed"
                });
                _potdRewardId = 0;
                _potdRewardDispatchedAt = default;
            }
            else if ((now - _potdRewardDispatchedAt).TotalSeconds > 60)
            {
                StopResultReview("200层：尚未确认奖励领取；已保留现场。", now);
            }
            return;
        }
        if (_potdRewardId == 0 && reward != null)
        {
            _potdRewardId = reward.GameObjectId;
            _potdRewardEntityId = reward.EntityId;
            _potdRewardPosition = reward.Position;
            Potd200RewardPolicy.TryGet(reward.BaseId, out _potdRewardProfile);
            _potdRewardBoundAt = now;
            RecordReplayEvent("result-reward-bound", new
            {
                reward.GameObjectId, reward.EntityId, reward.BaseId, _potdRewardProfile.ItemId,
                position = new { reward.Position.X, reward.Position.Y, reward.Position.Z }
            });
        }
        if (_potdRewardId != 0)
        {
            if ((now - _potdRewardBoundAt).TotalSeconds > 180)
            {
                StopResultReview("200层：奖励对象接近逾时；已保留现场。", now);
                return;
            }
            {
                // Preserve a real observed target through streaming loss; forgetting
                // it could wrongly complete collection after an earlier reward.
                if (reward != null) _potdRewardPosition = reward.Position;
                var nav = _navHelper.Navigate(_potdRewardPosition, player.Position, 2.5f);
                Status = _ctx.StatusLine = $"200层：前往奖励 {_potdRewardProfile.BaseId}";
                if (nav is NavigationState.Failed or NavigationState.StuckGiveUp)
                    StopResultReview("200层：奖励导航失败；已保留现场。", now);
                if (reward == null || !reward.IsTargetable || nav != NavigationState.Arrived || now < _resultNextInteract ||
                    Service.Condition[ConditionFlag.OccupiedInEvent] ||
                    Service.Condition[ConditionFlag.OccupiedInQuestEvent] ||
                    Service.Condition[ConditionFlag.OccupiedInCutSceneEvent]) return;
                int? before = DeepDungeonLootTracker.TryGetItemCount(_potdRewardProfile.ItemId, out int itemCount, out _)
                    ? itemCount : null;
                long completionBefore = _ctx.DutyCompletionSequence;
                _resultNextInteract = now.Add(InteractionTiming.GetRetryInterval());
                GameInteraction.InteractWith(reward, 3f, false, out var failure, out bool sent);
                if (sent)
                {
                    _potdRewardCountBefore = before;
                    _potdRewardCompletionBefore = completionBefore;
                    _potdRewardDispatchedAt = now;
                    _navHelper.Cancel();
                    Status = _ctx.StatusLine = "200层：等待领奖确认";
                }
                RecordReplayEvent("result-reward-interaction", new
                { reward.GameObjectId, reward.BaseId, _potdRewardProfile.ItemId, before, completionBefore, sent, failure });
                return;
            }
        }
        if (_resultOpened.Count > 0)
        {
            FinishResult(stayInDuty: true);
            return;
        }

        // Missing objects at the entrance are expected: the result scene spans
        // over 200m and 55m in height. Start the load wait only at the far region.
        var navigation = _navHelper.Navigate(Potd200RewardPolicy.Approach, player.Position,
            new NavigationRange(8f, NavigationDistanceMetric.Spatial));
        Status = _ctx.StatusLine = "200层：沿终局阶梯前往奖励区，等待对象加载";
        if (navigation is NavigationState.Failed or NavigationState.StuckGiveUp)
        {
            StopResultReview("200层：终局阶梯导航失败；已保留现场。", now);
            return;
        }
        if (navigation != NavigationState.Arrived) { _potdAtRewardRegion = default; return; }
        if (_potdAtRewardRegion == default) _potdAtRewardRegion = now;
        if ((now - _potdAtRewardRegion).TotalSeconds > 45)
            StopResultReview("200层：已到奖励区，仍未观察到可领取奖励；已保留现场。", now);
    }
}
