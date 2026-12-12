using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using PromeRotation.Data;
using PromeRotation.Helpers;
using PromeRotation.Updaters;
using PromeRotation.GreenMoveSystem;
using MasterPlayer;
using MasterPlayer.Settings;
using HostActionType = PromeRotation.Data.ActionType;
using NativeActionType = FFXIVClientStructs.FFXIV.Client.Game.ActionType;

// 青魔手机——青魔单刷魔导城（1044）全自动战斗脑。
// 阶段：准备 → 三波小怪(坐标识别) → 巨兵 → 机甲(静默) → 尼禄 → 盖乌斯。
// Boss：固定时间轴排班减伤 + 按Boss压力分档治疗 + 真眼DoT维护 + RSR式能力技织入。
// 小怪：第一二波定式连招+三技能收尾；第三波 AutoDuty 主导，脑只清漏网。
// 走位：Boss 阶段开 MP 智能走位，非 Boss 关闭；退出恢复原设置。
[MechanicScript("青魔手机", [1044u], "blu.combat.brain.001", "1.0.3", "ShiinaShiro7", "青魔单刷魔导城全自动战斗脑")]
public sealed class BluCombatBrainScript : MasterPlayerScript
{
    // ================= 技能 ID =================
    private static class S
    {
        // 常驻/治疗/减伤
        public const uint MightyGuard = 11417, BasicInstinct = 23276;
        public const uint Devour = 18320, WhiteWind = 11406, Rehydration = 34566;
        public const uint ChelonianGate = 23273, DragonForce = 23280;
        // 输出
        public const uint Bristle = 11393, BreathOfMagic = 34567, FeatherRain = 11426;
        public const uint Surpanakha = 18323, SeaShanty = 34580, TheRamsVoice = 11419;
        public const uint PhantomFlurry = 23288, PhantomFlurryEnd = 23289;
        public const uint ShockStrike = 11429, JKick = 18325;
        public const uint SonicBoom = 18308, HydroPull = 23282, Ultravibration = 23277;
        public const uint MortalFlame = 34579, OffGuard = 11411, GoblinPunch = 34563;
        public const uint Nightbloom = 23290, BeingMortal = 34582;
        // 职能技（非青魔技能书，常备）——注意：沉稳=7559，7562是醒梦
        public const uint Swiftcast = 7561, Surecast = 7559, Addle = 7560, LucidDreaming = 7562;
    }
    private static class St
    {
        public const uint MightyGuard = 1719, BasicInstinct = 2498, ChelonianGate = 2496;
    }
    // Boss NameId
    private const uint NpcColossus = 0x3872, NpcNero = 0x3873, NpcGaius = 0x3875, NpcPhantom = 0x3877;

    // ================= 阶段机 =================
    private enum Stage { Prep, Wave1, Wave2, Wave3, Colossus, Mecha, Nero, Gaius, Done }
    private Stage stage = Stage.Prep;
    private Stage lastAnnouncedStage = Stage.Done;

    // 波次坐标锚点（取自 AutoDuty 路径文件）
    private static readonly Vector3 Wave1Anchor = new(180f, 186f, -30f);
    private static readonly Vector3 Wave2Anchor = new(230f, 156f, -20f);
    private static readonly Vector3 Wave3Anchor = new(178f, 155f, -70f);
    private const float WaveRadius = 38f;

    // ================= 波次连招状态 =================
    private enum ComboKind { Self, Target, Ground, Channel }
    private readonly struct ComboStep
    {
        public readonly uint Id; public readonly ComboKind Kind;
        public ComboStep(uint id, ComboKind kind) { Id = id; Kind = kind; }
    }
    // 第一波：怒发冲冠-魔法吐息-飞翎雨-穿甲散弹×4
    private static ComboStep[] MakeWave1() =>
    [
        new(S.Bristle, ComboKind.Self), new(S.BreathOfMagic, ComboKind.Target),
        new(S.FeatherRain, ComboKind.Ground),
        new(S.Surpanakha, ComboKind.Target), new(S.Surpanakha, ComboKind.Target),
        new(S.Surpanakha, ComboKind.Target), new(S.Surpanakha, ComboKind.Target),
    ];
    // 第二波：怒发冲冠-魔法吐息-咕噜咕噜-寒冰咆哮-鬼宿脚
    private static ComboStep[] MakeWave2() =>
    [
        new(S.Bristle, ComboKind.Self), new(S.BreathOfMagic, ComboKind.Target),
        new(S.SeaShanty, ComboKind.Self), new(S.TheRamsVoice, ComboKind.Self),
        new(S.PhantomFlurry, ComboKind.Channel),
    ];
    private ComboStep[]? combo;
    private int comboIndex;
    private bool comboDone;
    private DateTime waveEnteredAt = DateTime.MinValue;
    private const double ComboStartDelaySec = 1.5; // 到位后稍等怪聚拢

    // 收尾优先级（两波共用）：轰雷-正义飞踢-寒冰咆哮
    private static readonly (uint Id, double Cd)[] FinisherPriority =
        [(S.ShockStrike, 60), (S.JKick, 60), (S.TheRamsVoice, 2.5)];
    private readonly Dictionary<uint, DateTime> cooldowns = new();

    // ================= 通道锁 =================
    // 统一纪律：锁定期内战斗脑冻结一切动作。
    private enum LockKind { None, Chelonian, Flurry }
    private LockKind lockKind = LockKind.None;
    private DateTime lockUntil = DateTime.MinValue;
    private bool lockFinalePending; // 锁定结束后需要打出的二段
    private DateTime chelonianCounterUntil = DateTime.MinValue; // 玄天武水壁反击窗口
    private bool chelonianSkipCounter; // 盖乌斯分摊#2结界：不打二段反击（反击占1GCD会推迟分摊后即刻补水）
    private System.DateTime chelonianHardUnlockAt = System.DateTime.MinValue; // 变形等待硬超时
    private readonly System.Collections.Generic.HashSet<uint> phantomBreathIds = new(); // 吃到吐息DoT的分身EntityId记账
    private bool neroPostStackHealDone; // 尼禄分摊#1后固定补水一次性标记
    private bool neroPostStackHealStarted; // 补水状态机启动标记
    private DateTime neroPostStackHealExpire; // 状态机超时
    private DateTime neroTb1HitAt = DateTime.MinValue; // 死刑#1命中时刻存档（条目会被清理）
    private bool gaiusPostStackHealDone;    // 盖乌斯分摊#2后固定补水（即刻补水只留给分摊#2后）
    private bool gaiusPostStackHealStarted;
    private DateTime gaiusPostStackHealExpire;
    private DateTime gaiusStack2HitAt = DateTime.MinValue;
    private bool neroAddSurecastUsed; // 小怪击退沉稳一次性标记
    private DateTime neroAddsFirstSeenAt = DateTime.MinValue; // 小怪首次出现时刻
    private bool neroCenterCaptured;   // 尼禄中心点已捕获（=本体开场站位，即场地中心）
    private System.Numerics.Vector3 neroCenterPos;
    private bool neroAddsSeen;         // 本次尼禄战小怪已出现过（出现过之后不再提前钉）

    // ================= Boss 时间轴 =================
    // 排班类型：对每一次被监视的大伤害读条，指定应对。
    private enum MitPlan { None, DragonForce, Chelonian, Addle, Surecast }
    // key = actionId，value = 按出现顺序的排班（第1次/第2次…）
    private static readonly Dictionary<uint, MitPlan[]> NeroPlan = new()
    {
        [28483] = [MitPlan.DragonForce, MitPlan.Addle],   // 死刑#1(连招,盖分摊#1) / 死刑#2
        [28477] = [MitPlan.None, MitPlan.Chelonian],      // 分摊#1被龙之力覆盖 / 分摊#2
    };
    private static readonly Dictionary<uint, MitPlan[]> GaiusPlan = new()
    {
        [28476] = [MitPlan.Surecast],                     // 击退
        [28494] = [MitPlan.DragonForce],                  // 无罪斩(连招,盖分摊#1)
        [28493] = [MitPlan.None, MitPlan.Chelonian],      // 分摊#1被盖 / 分摊#2
        // 28498 幻影死刑已移出排班（分身伤害不高，常规治疗处理即可）
    };
    private static readonly HashSet<uint> WatchedCasts =
        [28483, 28477, 28476, 28494, 28493, 28498, 28495, 28474, 28472, 28492];

    // ================= 固定时间轴（回到原设计：三把手动录像误差1-2s；读条观察只做校正） =================
    // (距离开战秒数, 关联actionId, 排班)。龙之力15s持续：尼禄@+5覆盖+13分摊；盖乌斯@+37.6覆盖+47分摊。
    private static readonly (float At, uint ActionId, MitPlan Plan)[] NeroTimeline =
    [
        (11f, 28483, MitPlan.DragonForce),  // 死刑#1（+19分摊靠15s持续覆盖；时间轴含开场走位修正）
        (63f, 28483, MitPlan.Addle),        // 死刑#2
        (72f, 28476, MitPlan.Surecast),     // 击退
        (81f, 28477, MitPlan.Chelonian),    // 分摊#2
    ];
    private static readonly (float At, uint ActionId, MitPlan Plan)[] GaiusTimeline =
    [
        (43.6f, 28494, MitPlan.DragonForce), // 无罪斩（+53分摊#1靠15s持续覆盖；时间轴含开场走位修正）
        (95.7f, 28493, MitPlan.Chelonian),   // 分摊#2
        // 幻影死刑不进排班（伤害不高，常规治疗处理）
    ];
    private bool timelineInjected;

    // / <summary>开战锚点 Boss本体进战（Targetable+自身InCombat）——BossMod/遭遇脚本标准信号
    // / 与Boss自身时间轴零点对齐，不受"进房间即进战"污染。校正传播留作残余误差保险。</summary>
    private void InjectTimeline(bool inCombat)
    {
        if (timelineInjected)
            return;
        if (stage is not (Stage.Nero or Stage.Gaius))
            return;
        var selfId = stage == Stage.Nero ? NpcNero : NpcGaius;
        var bc = Svc.Objects.OfType<IBattleNpc>().FirstOrDefault(o =>
            (o.NameId == selfId || o.DataId == selfId) && !o.IsDead);
        if (bc == null || !bc.IsTargetable
            || (bc.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) == 0)
            return;
        var table = stage == Stage.Nero ? NeroTimeline : GaiusTimeline;
        var anchor = DateTime.UtcNow;
        foreach (var (at, aid, plan) in table)
        {
            hits.Add(new PendingHit { ActionId = aid, SourceId = 0, HitAt = anchor.AddSeconds(at), Plan = plan });
            Log($"[青魔脑] 时间轴排班 {plan} ← {aid} 预定命中 +{at:F0}s");
        }
        timelineInjected = true;
    }

    private sealed class PendingHit
    {
        public uint ActionId; public ulong SourceId; public DateTime HitAt;
        public MitPlan Plan; public bool Mitigated; public bool HealedAfter; public bool AddleDone;
    }
    private readonly List<PendingHit> hits = new();
    private readonly Dictionary<uint, int> castCounts = new(); // actionId → 已见次数（按当前 Boss 重置）
    private ulong castCountBossId;

    // ================= 执行器 =================
    private readonly HashSet<uint> spellbook = new();
    private DateTime spellbookRefreshAt = DateTime.MinValue;
    private uint pendingId, pendingAdjusted, lastSequence;
    private DateTime attemptedAt;
    private static readonly TimeSpan PendingTimeout = TimeSpan.FromSeconds(2.5);

    private bool pausedAcr;
    private bool? movementOriginal;
    private bool movementTouched;
    private string status = "待机";
    private DateTime nextStatusLogAt = DateTime.MinValue;

    // 修复状态
    private bool basicInstinctLatched;          // 斗争本能每副本只放一次（效果确认后）
    private Vector3 lastPos;                    // 移动速度估计（防止移动中读条被打断）
    private DateTime lastPosAt;
    private float playerSpeed;
    private enum DispatchOutcome { None, Confirmed, Timeout }
    private DispatchOutcome lastOutcome = DispatchOutcome.None;
    private bool comboStepInFlight;             // 连招步骤已派发未确认 → 不前进，超时重试
    private bool wave3UvDone;                   // 第三波：观察到超振动后才允许清漏网
    private DateTime wave3UvAt = DateTime.MinValue; // 超振动观察时刻（结算宽限起点）
    private DateTime wave3EnteredAt = DateTime.MinValue;

    // ================= 生命周期 =================
    protected override void OnStart()
    {
        Log("[青魔脑] 阶段化战斗脑启动");
        movementOriginal = MasterPlayerPlugin.Instance != null && MasterPlayerSettings.Instance.EnableSmartMovement;
        OnStartCast(e =>
        {
            if (!WatchedCasts.Contains(e.ActionId))
                return;
            // 按 Boss 重置计数器（换 Boss 时 actionId 计数重新从0开始）
            if (castCountBossId != e.SourceId && IsBossId(e.SourceId))
                ResetCastCounts(e.SourceId);
            castCounts.TryGetValue(e.ActionId, out var n);
            castCounts[e.ActionId] = n + 1;
            var plan = LookupPlan(e.ActionId, n);
            var hitAt = DateTime.UtcNow.AddSeconds(Math.Max(0f, e.CastTime) + 0.3);
            // ±10s内同actionId条目即校正——不论是否已减伤
            var existing = hits.FirstOrDefault(h => h.ActionId == e.ActionId
                && Math.Abs((h.HitAt - hitAt).TotalSeconds) < 10);
            if (existing != null)
            {
                var drift = (hitAt - existing.HitAt).TotalSeconds;
                existing.HitAt = hitAt;
                existing.SourceId = e.SourceId;
                if (Math.Abs(drift) > 1.0)
                {
                    Log($"[青魔脑] 时间轴校正 {e.ActionId} 漂移 {drift:+0.0;-0.0}s，传播到未来条目");
                    // 漂移传播——锚点误差是系统性的，所有未执行的未来条目同步平移
                    foreach (var h in hits.Where(h => !h.Mitigated && h != existing))
                        h.HitAt = h.HitAt.AddSeconds(drift);
                }
            }
            else
            {
                hits.RemoveAll(h => h.SourceId == e.SourceId && h.ActionId == e.ActionId);
                hits.Add(new PendingHit { ActionId = e.ActionId, SourceId = e.SourceId, HitAt = hitAt, Plan = plan });
                if (plan != MitPlan.None)
                    Log($"[青魔脑] 监视读条 {e.ActionId} 第{n + 1}次（轴外）→ 排班 {plan}，命中 {e.CastTime + 0.3:F1}s 后");
            }
        });
        OnCancelCast(e => hits.RemoveAll(h => h.SourceId == e.SourceId && h.ActionId == e.ActionId));
        OnInterruptCast(e => hits.RemoveAll(h => h.SourceId == e.SourceId && h.ActionId == e.ActionId));
        OnActionEffect(e =>
        {
            if (Svc.Objects.LocalPlayer is not { } player)
                return;
            if (e.SourceId != player.EntityId && e.SourceId != player.GameObjectId)
                return;
            // 与派发确认无关的全局观察：AutoDuty 借玩家之手放的超振动也算
            if (e.ActionId == S.Ultravibration)
            {
                wave3UvDone = true;
                wave3UvAt = DateTime.UtcNow;
            }
            if (e.ActionId == S.BasicInstinct)
                basicInstinctLatched = true;
            if (pendingId == 0)
                return;
            if (e.ActionId != pendingId && e.ActionId != pendingAdjusted)
                return;
            if (e.GlobalSequence != 0 && e.GlobalSequence == lastSequence)
                return;
            lastSequence = e.GlobalSequence;
            pendingId = pendingAdjusted = 0;
            lastOutcome = DispatchOutcome.Confirmed;
        });
    }

    protected override void OnStop()
    {
        ReleaseAcr();
        RestoreMovement();
        Log("[青魔脑] 停止");
    }

    private bool IsBossId(ulong entityId)
        => Svc.Objects.OfType<IBattleNpc>().Any(o => o.GameObjectId == entityId
            && (o.NameId == NpcNero || o.NameId == NpcGaius || o.NameId == NpcPhantom));

    private void ResetCastCounts(ulong bossId)
    {
        // 幻影与盖乌斯共享排班，不把幻影当新 Boss 重置
        var isPhantom = Svc.Objects.OfType<IBattleNpc>().Any(o => o.GameObjectId == bossId && o.NameId == NpcPhantom);
        var curIsGaiusFight = Svc.Objects.OfType<IBattleNpc>().Any(o => o.GameObjectId == castCountBossId
            && (o.NameId == NpcGaius || o.NameId == NpcPhantom));
        if (isPhantom && curIsGaiusFight)
            return;
        castCounts.Clear();
        castCountBossId = bossId;
    }

    private MitPlan LookupPlan(uint actionId, int index)
    {
        var table = stage == Stage.Gaius ? GaiusPlan : NeroPlan;
        if (!table.TryGetValue(actionId, out var plans))
            return MitPlan.None;
        return index < plans.Length ? plans[index] : MitPlan.None;
    }

    // ================= 主循环 =================
    protected override void OnUpdate(float deltaTime)
    {
        try { Tick(deltaTime); }
        catch (Exception ex) { LogError("[青魔脑] 更新异常：" + ex.Message); }
    }

    private void Tick(float dt)
    {
        if (pendingId != 0 && DateTime.UtcNow - attemptedAt > PendingTimeout)
        {
            pendingId = pendingAdjusted = 0;
            if (lastOutcome == DispatchOutcome.None)
                lastOutcome = DispatchOutcome.Timeout;
        }

        if (Svc.ClientState.IsPvP || Svc.Objects.LocalPlayer is not { IsDead: false } player || player.ClassJob.RowId != 36)
        {
            ReleaseAcr();
            return;
        }
        var inDuty = Svc.Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.BoundByDuty];
        var inCombat = Svc.Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat];
        if (!inDuty)
        {
            ReleaseAcr();
            return;
        }

        HoldAcr();
        RefreshSpellbook(player);
        UpdateSpeed(player);
        UpdateStage(player, inCombat);
        ApplyMovementPolicy();

        TickFacing();

        // 通道锁：冻结一切行为
        if (lockKind != LockKind.None)
        {
            TickLock(player);
            return;
        }

        if (!CanAct(player))
        {
            SetStatus("执行中…");
            return;
        }

        var statuses = player.StatusList.Select(s => s.StatusId).ToHashSet();
        var hpPct = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;

        // 准备阶段：补常驻 buff
        if (stage == Stage.Prep)
        {
            if (!statuses.Contains(St.BasicInstinct) && !basicInstinctLatched && Active(S.BasicInstinct)
                && Cast(S.BasicInstinct, player, null, true, out _))
            {
                SetStatus("准备：斗争本能");
                return;
            }
            if (!statuses.Contains(St.MightyGuard) && Active(S.MightyGuard)
                && Cast(S.MightyGuard, player, null, true, out _))
            {
                SetStatus("准备：强力守护");
                return;
            }
            SetStatus("准备就绪");
            return;
        }

        // 乘骑全局静默（机甲段：不占阶段机，乘骑即静默）
        if (Svc.Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.Mounted])
        {
            SetStatus("乘骑中：静默");
            return;
        }

        // 减伤排班执行（Boss 阶段，最高优先级）
        if (stage is Stage.Nero or Stage.Gaius or Stage.Colossus)
        {
            InjectTimeline(inCombat);
            if (TickMitigation(player, statuses, hpPct))
                return;
            // 承伤后1s窗口内压制其他技能等二段——变形即打，超时放弃
            if (DateTime.UtcNow < chelonianCounterUntil)
            {
                if (CanAct(player) && ActionHelper.GetAdjustedActionId(S.ChelonianGate) != S.ChelonianGate
                    && CastRaw(S.ChelonianGate, player, null, true, out _))
                {
                    Log("[青魔脑] 玄天武水壁反击（窗口抢打）");
                    SetStatus("玄天武水壁反击");
                    chelonianCounterUntil = DateTime.MinValue;
                }
                else
                {
                    SetStatus("等玄结界二段");
                }
                return;
            }
        }

        // 治疗策略：按Boss压力分档——
        // 巨兵(低压)：白风<60%，<40%有即刻才补水否则白风；
        // 尼禄(中压)：白风<60%（小怪期30%），窗口内<40%即刻补水/40-70%白风，分摊#1后固定补水；
        // 盖乌斯(高压)：白风<70%，即刻补水只在分摊#2后用，分摊#2走白风-昏乱-玄结界组合。
        // 非Boss：<10% 即刻+补水保命。减伤窗口=命中前6s~命中后4s。
        var now2 = DateTime.UtcNow;
        var inWindow = hits.Any(h => h.Plan != MitPlan.None && now2 > h.HitAt.AddSeconds(-6) && now2 < h.HitAt.AddSeconds(4));
        var inBossStage = stage is Stage.Colossus or Stage.Nero or Stage.Gaius;
        if (inBossStage)
        {
            // 尼禄分摊#1（死刑#1+8s）后固定即刻补水——最高治疗优先级
            // 即刻是分步的（第一tick即刻第二tick补水），完成标记只在补水真正落地时置位，否则下tick继续推进
            // hits条目命中+6s即被清理，触发窗口(+8~22s)查不到——命中时刻需先存档
            var tb1e = hits.FirstOrDefault(h => h.Plan == MitPlan.DragonForce && h.ActionId == 28483);
            if (tb1e != null)
                neroTb1HitAt = tb1e.HitAt;
            // 状态机——启动后锁死推进直到补水落地或8s超时
            if (!neroPostStackHealStarted && stage == Stage.Nero && inCombat && hpPct < 0.9f
                && neroTb1HitAt != DateTime.MinValue
                && (now2 - neroTb1HitAt).TotalSeconds is > 8.0 and < 22.0)
            {
                neroPostStackHealStarted = true;
                neroPostStackHealExpire = now2.AddSeconds(8);
            }
            if (neroPostStackHealStarted && !neroPostStackHealDone && stage == Stage.Nero)
            {
                if (now2 > neroPostStackHealExpire)
                {
                    neroPostStackHealDone = true; // 超时放弃防卡死
                    Log("[青魔脑] 分摊后补水超时放弃");
                }
                else if (TryEmergencyHeal(player, out var psn))
                {
                    if (psn == "补水")
                    {
                        neroPostStackHealDone = true;
                        Log($"[青魔脑] 分摊后固定补水 HP={hpPct:P0}");
                    }
                    SetStatus($"分摊后补水：{psn} HP={hpPct:P0}");
                    return;
                }
                else
                {
                    SetStatus("分摊后补水推进中");
                    return; // 锁死：失败也按住其他动作继续推进
                }
            }
            // 盖乌斯：即刻补水只用在分摊#2后（其余时间只有白风，抢救交给减伤纪律）
            var st2e = hits.FirstOrDefault(h => h.Plan == MitPlan.Chelonian && h.ActionId == 28493);
            if (st2e != null)
                gaiusStack2HitAt = st2e.HitAt;
            if (!gaiusPostStackHealStarted && stage == Stage.Gaius && inCombat && hpPct < 0.9f
                && gaiusStack2HitAt != DateTime.MinValue
                && (now2 - gaiusStack2HitAt).TotalSeconds is > 2.0 and < 15.0)
            {
                gaiusPostStackHealStarted = true;
                gaiusPostStackHealExpire = now2.AddSeconds(8);
            }
            if (gaiusPostStackHealStarted && !gaiusPostStackHealDone && stage == Stage.Gaius)
            {
                if (now2 > gaiusPostStackHealExpire)
                {
                    gaiusPostStackHealDone = true;
                    Log("[青魔脑] 盖乌斯分摊后补水超时放弃");
                }
                else if (TryEmergencyHeal(player, out var psn2))
                {
                    if (psn2 == "补水")
                    {
                        gaiusPostStackHealDone = true;
                        Log($"[青魔脑] 盖乌斯分摊后固定补水 HP={hpPct:P0}");
                    }
                    SetStatus($"分摊后补水：{psn2} HP={hpPct:P0}");
                    return;
                }
                else
                {
                    SetStatus("分摊后补水推进中");
                    return;
                }
            }
            // 按Boss压力分档
            // 盖乌斯(高压)：白风<70%保持血线——高压必须趁血高效带奶，无窗口急救（补水留给分摊#2后）
            // 尼禄(中压)：窗口策略不变（<40%即刻补水/40-70%白风），平血白风<60%
            // 巨兵(低压)：白风<60%，<40%有即刻才补水、没即刻白风顶着（5s硬读不值得）。
            // 尼禄小怪存活期白风阈值降至30%——集火杀小怪第一优先，治疗让位（
            // 判据与钉点逻辑同款：60m内有非尼禄/非分身的敌人存活即算小怪期）
            var neroAddsUp = stage == Stage.Nero && inCombat && EnemiesNear(player.Position, 60f)
                .Any(o => o is IBattleNpc { IsTargetable: true, IsDead: false } npc
                    && npc.NameId != NpcNero && npc.DataId != NpcNero
                    && npc.NameId != NpcPhantom && npc.DataId != NpcPhantom);
            var wwThreshold = stage == Stage.Gaius ? 0.70f : (neroAddsUp ? 0.30f : 0.60f);
            var noHitWithin8s = !hits.Any(h => !h.Mitigated && h.Plan != MitPlan.None && (h.HitAt - now2).TotalSeconds is > 0 and < 8.0);
            if (stage == Stage.Colossus && inCombat && hpPct < 0.4f && SwiftcastUp(now2)
                && TryEmergencyHeal(player, out var cen))
            {
                SetStatus($"急救：{cen} HP={hpPct:P0}");
                return;
            }
            if (stage != Stage.Gaius && inWindow)
            {
                if (hpPct < 0.4f && TryEmergencyHeal(player, out var en))
                {
                    SetStatus($"窗口急救：{en} HP={hpPct:P0}");
                    return;
                }
                if (hpPct is >= 0.4f and < 0.7f && TryWhiteWind(player, out var wn))
                {
                    Log($"[青魔脑] 窗口白风 HP={hpPct:P0} inWindow=true");
                    SetStatus($"窗口治疗：{wn} HP={hpPct:P0}");
                    return;
                }
            }
            else if (inCombat && hpPct < wwThreshold && noHitWithin8s
                && TryWhiteWind(player, out var wn2))
            {
                Log($"[青魔脑] 平血白风 HP={hpPct:P0} inWindow=false");
                SetStatus($"平血治疗：{wn2} HP={hpPct:P0}");
                return;
            }
        }
        else if (inCombat && hpPct < 0.1f && TryEmergencyHeal(player, out var en2))
        {
            SetStatus($"保命治疗：{en2} HP={hpPct:P0}");
            return;
        }

        // 魔力管理：MP < 7000 用醒梦（60s CD）
        if (inCombat && player.CurrentMp < 7000)
        {
            if (!cooldowns.TryGetValue(S.LucidDreaming, out var lucidNext) || DateTime.UtcNow >= lucidNext)
            {
                if (CastRoleOrSpell(S.LucidDreaming, player, null, true))
                {
                    cooldowns[S.LucidDreaming] = DateTime.UtcNow.AddSeconds(60);
                    SetStatus($"醒梦 MP={player.CurrentMp}");
                    return;
                }
                cooldowns[S.LucidDreaming] = DateTime.UtcNow.AddSeconds(3);
            }
        }

        // 阶段行为
        switch (stage)
        {
            case Stage.Wave1:
            case Stage.Wave2:
                TickWave(player, inCombat);
                return;
            case Stage.Wave3:
                TickWave3Support(player, inCombat);
                return;
            case Stage.Nero:
                TickNero(player, inCombat);
                return;
            case Stage.Colossus:
            case Stage.Gaius:
                TickBossFiller(player, inCombat);
                return;
        }
        SetStatus($"观察中 [{stage}]");
    }

    // ================= 阶段识别（重构：严格单调 + 战斗计数兜底 + 位置识别Boss） =================
    // 原则：阶段只前进不回退。
    // 波次：坐标为主、进战计数兜底（参考AutoDuty——它只用进战/脱战驱动流程）。
    // Boss：竞技场位置识别（对象ID在数据里不稳定，降级为辅助）。
    private static readonly Vector3 ColossusArena = new(192f, 76f, 0f);
    private static readonly Vector3 NeroArena = new(-164f, -104f, 0f);
    private static readonly Vector3 GaiusArena = new(-566f, -268f, 220f);
    private bool wasInCombat;
    private int combatCount;

    private static int WaveIndex(Stage s) => s switch
    {
        Stage.Prep => 0, Stage.Wave1 => 1, Stage.Wave2 => 2, Stage.Wave3 => 3, _ => 99,
    };

    private void UpdateStage(IBattleChara player, bool inCombat)
    {
        var pos = player.Position;

        // 进战计数（仅在 Boss 之前的波次段统计）
        if (inCombat && !wasInCombat && (int)stage <= (int)Stage.Wave3)
        {
            combatCount++;
            Log($"[青魔脑] 第 {combatCount} 次进战");
        }
        wasInCombat = inCombat;

        var detected = stage;
        if (stage == Stage.Gaius || stage == Stage.Done)
        {
            // 终局：不再变更
        }
        // Boss 段：位置识别（单调：只许前进）
        else if ((int)stage < (int)Stage.Gaius && Vector3.Distance(pos, GaiusArena) <= 50f)
            detected = Stage.Gaius;
        else if ((int)stage < (int)Stage.Nero && Vector3.Distance(pos, NeroArena) <= 45f)
            detected = Stage.Nero;
        else if ((int)stage < (int)Stage.Colossus && Vector3.Distance(pos, ColossusArena) <= 45f)
            detected = Stage.Colossus;
        // 波次段
        else if ((int)stage <= (int)Stage.Wave3)
        {
            // 坐标推进（严格单调）
            if (stage == Stage.Prep && Near(pos, Wave1Anchor))
                detected = Stage.Wave1;
            else if (stage == Stage.Wave1 && Near(pos, Wave2Anchor))
                detected = Stage.Wave2;
            else if (stage == Stage.Wave2 && Near(pos, Wave3Anchor))
                detected = Stage.Wave3;
            // 进战计数兜底：坐标漏了也能推进
            else if (inCombat && combatCount >= 1 && combatCount <= 3 && combatCount > WaveIndex(stage))
            {
                detected = combatCount switch { 1 => Stage.Wave1, 2 => Stage.Wave2, _ => Stage.Wave3 };
                Log($"[青魔脑] 战斗计数兜底推进 → {detected}");
            }
        }

        if (detected != stage)
        {
            Log($"[青魔脑] 阶段 {stage} → {detected}");
            if (detected == Stage.Wave1)
                StartWave(MakeWave1());
            else if (detected == Stage.Wave2)
                StartWave(MakeWave2());
            else if (detected is Stage.Colossus or Stage.Nero or Stage.Gaius)
                ResetBossOffense();
            stage = detected;
        }

        if (stage != lastAnnouncedStage)
        {
            lastAnnouncedStage = stage;
            Log($"[青魔脑] 当前阶段：{stage}");
        }
    }

    private static bool Near(Vector3 pos, Vector3 anchor) => Vector3.Distance(pos, anchor) <= WaveRadius;

    private void StartWave(ComboStep[] steps)
    {
        combo = steps;
        comboIndex = 0;
        comboDone = false;
        waveEnteredAt = DateTime.UtcNow;
        cooldowns.Clear();
    }

    // ================= 走位开关 =================
    private void ApplyMovementPolicy()
    {
        // 乘骑（机甲段）强制关闭自动躲避——机甲段寻路冲突；下boss战再开
        var mounted = Svc.Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.Mounted];
        var wantMove = (stage is Stage.Colossus or Stage.Nero or Stage.Gaius) && !mounted;
        if (MasterPlayerSettings.Instance.EnableSmartMovement == wantMove)
            return;
        MasterPlayerPlugin.Instance?.SetSmartMovementEnabled(wantMove);
        movementTouched = true;
        Log($"[青魔脑] 智能走位 → {(wantMove ? "开" : "关")}（阶段 {stage}）");
    }

    private void RestoreMovement()
    {
        if (!movementTouched || movementOriginal == null)
            return;
        if (MasterPlayerSettings.Instance.EnableSmartMovement != movementOriginal.Value)
        {
            MasterPlayerPlugin.Instance?.SetSmartMovementEnabled(movementOriginal.Value);
            Log($"[青魔脑] 已恢复智能走位原状（{movementOriginal.Value}）");
        }
    }

    // ================= 减伤排班 =================
    private bool TickMitigation(IBattleChara player, HashSet<uint> statuses, float hpPct)
    {
        var now = DateTime.UtcNow;
        hits.RemoveAll(h => now > h.HitAt.AddSeconds(6));
        // 减伤要命——未确认派发（filler确认丢失）会阻塞CanAct导致减伤迟到，临近命中直接作废
        if (pendingId != 0 && hits.Any(h => !h.Mitigated && h.Plan != MitPlan.None
                && (h.HitAt - now).TotalSeconds is > 0 and < 5.5))
        {
            pendingId = pendingAdjusted = 0;
        }
        foreach (var hit in hits.Where(h => !h.Mitigated && h.Plan != MitPlan.None).OrderBy(h => h.HitAt))
        {
            var secs = (hit.HitAt - now).TotalSeconds;
            switch (hit.Plan)
            {
                case MitPlan.DragonForce when secs <= 3.5:
                    // hit-3.5s才开——漂移只会为正（Boss比进战晚激活），晚开让15s持续顺漂移方向盖住真实命中+后续分摊
                    if (CastRoleOrSpell(S.DragonForce, player, null, true))
                    {
                        hit.Mitigated = true;
                        Log($"[青魔脑] 龙之力 ← {hit.ActionId} 命中还有 {secs:F1}s");
                        return true;
                    }
                    break;
                case MitPlan.Addle when secs <= 4.5:
                {
                    var caster = Svc.Objects.OfType<IBattleChara>().FirstOrDefault(o => o.GameObjectId == hit.SourceId);
                    if (CastRoleOrSpell(S.Addle, player, caster, false))
                    {
                        hit.Mitigated = true;
                        Log($"[青魔脑] 昏乱 ← {hit.ActionId} 命中还有 {secs:F1}s");
                        return true;
                    }
                    break;
                }
                case MitPlan.Surecast when secs <= 5.5:
                    if (CastRoleOrSpell(S.Surecast, player, null, true))
                    {
                        hit.Mitigated = true;
                        Log($"[青魔脑] 沉稳咏唱 ← 击退 命中还有 {secs:F1}s");
                        return true;
                    }
                    break;
                case MitPlan.Chelonian when secs <= (stage == Stage.Gaius ? 9.0 : 6.0):
                    if (stage == Stage.Gaius)
                    {
                        // 盖乌斯分摊#2组合：白风→昏乱→玄结界。
                        // 时序预算：hit-9~5.5白风抬血线（一发）；hit-5.5昏乱（瞬发不占GCD）；
                        // hit-4.5必须开结界（2s读条=hit-2.5落地，余量2.2s——
                        // 读条窗口必须留足，一个GCD抢占就会导致结界迟到）。
                        if (secs > 5.5)
                        {
                            if (!hit.HealedAfter)
                            {
                                if (hpPct < 0.95f && TryWhiteWind(player, out _))
                                {
                                    hit.HealedAfter = true;
                                    Log($"[青魔脑] 分摊#2组合·白风 HP={hpPct:P0}");
                                    return true;
                                }
                                if (hpPct >= 0.95f)
                                    hit.HealedAfter = true;
                            }
                            return false;
                        }
                        if (!hit.AddleDone)
                        {
                            var caster2 = Svc.Objects.OfType<IBattleChara>().FirstOrDefault(o => o.GameObjectId == hit.SourceId)
                                ?? FindBossChara();
                            if (caster2 != null && CastRoleOrSpell(S.Addle, player, caster2, false))
                            {
                                hit.AddleDone = true;
                                Log($"[青魔脑] 分摊#2组合·昏乱 ← 命中还有 {secs:F1}s");
                            }
                        }
                        if (secs > 4.5)
                            return false; // 昏乱打完等其他事，4.5s再开结界
                    }
                    else
                    {
                        // 严格时序：hit-6s起只允许回血一发（<75%白风/<40%即刻补水），hit-3.4s必须开结界
                        // 迟到保护：剩<2.2s放弃回血直接裸开——减伤优先于回血
                        if (secs > 3.4f)
                        {
                            if (!hit.HealedAfter)
                            {
                                if (hpPct < 0.4f && TryEmergencyHeal(player, out _))
                                {
                                    hit.HealedAfter = true;
                                    return true;
                                }
                                if (hpPct is >= 0.4f and < 0.75f && TryWhiteWind(player, out _))
                                {
                                    hit.HealedAfter = true;
                                    return true;
                                }
                                if (hpPct >= 0.75f)
                                    hit.HealedAfter = true; // 血量健康不需要那一发
                            }
                            return false; // 回血窗口期其他事照做，等3.4s开结界
                        }
                    }
                    if (Active(S.ChelonianGate) && Cast(S.ChelonianGate, player, null, true, out _))
                    {
                        hit.Mitigated = true;
                        lockKind = LockKind.Chelonian;
                        lockUntil = hit.HitAt.AddSeconds(0.9);
                        lockFinalePending = true;
                        chelonianSkipCounter = stage == Stage.Gaius;
                        if (chelonianSkipCounter)
                            chelonianHardUnlockAt = hit.HitAt.AddSeconds(3.0);
                        Log($"[青魔脑] 玄结界 ← {hit.ActionId} 命中还有 {secs:F1}s，冻结至命中");
                        return true;
                    }
                    break;
            }
        }
        return false;
    }

    // ================= 通道锁 =================
    private void TickLock(IBattleChara player)
    {
        var now = DateTime.UtcNow;
        if (now < lockUntil)
        {
            // 鬼宿脚通道检测：移动即断——通道已死就别空等4.6s再放二段
            if (lockKind == LockKind.Flurry && playerSpeed > 1.2f)
            {
                Log("[青魔脑] 鬼宿脚通道被移动打断，锁定提前解除");
                lockKind = LockKind.None;
                lockFinalePending = false;
                return;
            }
            // 鬼宿脚在 Boss 阶段可被更重要的事项打断（减伤/急救优先，提前二段收尾）
            if (lockKind == LockKind.Flurry && stage is Stage.Colossus or Stage.Nero or Stage.Gaius)
            {
                var hpPctNow = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;
                var urgent = hits.Any(h => !h.Mitigated && h.Plan != MitPlan.None
                        && (h.HitAt - now).TotalSeconds is > 0 and < 5.5) // 兜底提前（原4s零余量）
                    || hpPctNow < 0.35f;
                if (urgent)
                {
                    Log("[青魔脑] 鬼宿脚被紧急事项打断，提前二段收尾");
                    lockUntil = now; // 落到下方收尾逻辑
                }
                else
                {
                    SetStatus("鬼宿脚通道中");
                    return;
                }
            }
            else
            {
                SetStatus(lockKind == LockKind.Chelonian ? "玄结界保持（禁止行动）" : "鬼宿脚通道中");
                return;
            }
        }
        // 锁定期结束：打二段
        var kind = lockKind;
        lockKind = LockKind.None;
        if (!lockFinalePending)
            return;
        lockFinalePending = false;
        if (kind == LockKind.Chelonian)
        {
            var skipChelonianCounter = chelonianSkipCounter;
            chelonianSkipCounter = false;
            if (skipChelonianCounter)
            {
                // 盖乌斯分摊#2：不打反击，变形事件驱动——变形=伤害结算已确认吃下，
                // 立即解封进即刻补水；未变形继续冻结等结算（任何动作都会顶掉姿态）。
                // 硬超时兜底：减伤后伤害不足30%阈值不变形属正常，血线安全晚解封无妨
                var transformedNow = ActionHelper.GetAdjustedActionId(S.ChelonianGate) != S.ChelonianGate;
                if (!transformedNow && now < chelonianHardUnlockAt)
                {
                    lockKind = LockKind.Chelonian;
                    lockUntil = now.AddSeconds(0.15);
                    SetStatus("玄结界等结算确认");
                    return;
                }
                Log(transformedNow ? "[青魔脑] 玄结界变形确认分摊已吃下，解封" : "[青魔脑] 玄结界等结算硬超时，解封");
                // 解封即武装补水状态机：状态机优先于通用白风，下一帧即刻+补水启动——
                // 原版等hit+2s触发窗口，空窗期低血白风抢GCD反把补水堵住
                var hpPctAtRelease = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;
                if (hpPctAtRelease < 0.9f && !gaiusPostStackHealStarted && !gaiusPostStackHealDone)
                {
                    gaiusPostStackHealStarted = true;
                    gaiusPostStackHealExpire = now.AddSeconds(8);
                }
            }
            // 承伤后技能会变形（调整 ID 变化），打出反击；未变形则跳过。
            // 注意变形条件：结界期间承受超过最大生命30%的伤害——减伤后可能达不到，属正常。
            // 开启6s反击窗口——变形可能晚于锁定结束，窗口内主循环最优先抢打
            if (!skipChelonianCounter)
                chelonianCounterUntil = DateTime.UtcNow.AddSeconds(1.0); // 1s不等候
            var adjusted = ActionHelper.GetAdjustedActionId(S.ChelonianGate);
            if (adjusted == S.ChelonianGate)
                Log("[青魔脑] 玄结界未变形（伤害未达30%阈值或调整ID机制不适用），无反击");
            if (!skipChelonianCounter && adjusted != S.ChelonianGate && CanAct(player) && CastRaw(S.ChelonianGate, player, null, true, out _))
            {
                Log("[青魔脑] 玄天武水壁反击");
                SetStatus("玄天武水壁反击");
            }
        }
        else if (kind == LockKind.Flurry && CanAct(player))
        {
            // 二段 23289 不在技能书里（技能书装的是23288）——必须绕过装备检查走 CastRaw
            if (CastRaw(S.PhantomFlurryEnd, player, null, true, out var flurryReason))
            {
                Log("[青魔脑] 鬼宿脚二段收尾");
                SetStatus("鬼宿脚二段");
            }
            else
            {
                Log($"[青魔脑] 鬼宿脚二段释放失败：{flurryReason}");
            }
        }
    }

    // ================= 波次行为 =================
    private void TickWave(IBattleChara player, bool inCombat)
    {
        if (!inCombat)
        {
            SetStatus($"{stage} 等待接敌");
            return;
        }
        var enemies = EnemiesNear(player.Position, 45f).ToList();
        if (enemies.Count == 0)
        {
            SetStatus($"{stage} 已清空");
            return; // 阶段推进由坐标驱动，这里只停手
        }
        var target = ResolveTarget(player.Position);
        if (target == null)
        {
            SetStatus($"{stage} 无目标");
            return;
        }

        // 转场中：不在本波锚点附近则停手（防止把收尾/连招带进下一波）
        var anchor = stage == Stage.Wave1 ? Wave1Anchor : Wave2Anchor;
        if (Vector3.Distance(player.Position, anchor) > WaveRadius + 8f)
        {
            SetStatus($"{stage} 转场中（停手）");
            return;
        }

        // 连招阶段
        if (!comboDone && combo != null)
        {
            // 上一步确认/超时裁决：确认才前进，超时重试同一步
            if (comboStepInFlight)
            {
                if (lastOutcome == DispatchOutcome.Confirmed)
                {
                    comboStepInFlight = false;
                    lastOutcome = DispatchOutcome.None;
                    comboIndex++;
                    if (comboIndex >= combo.Length)
                        comboDone = true;
                }
                else if (lastOutcome == DispatchOutcome.Timeout)
                {
                    comboStepInFlight = false;
                    lastOutcome = DispatchOutcome.None;
                    Log($"[青魔脑] {stage} 连招第{comboIndex + 1}步未确认（被打断？），重试");
                    // 不前进 → 下方重新派发同一步
                }
                else
                {
                    SetStatus($"{stage} 连招确认中 {comboIndex + 1}/{combo.Length}");
                    return;
                }
            }
            if (!comboDone)
            {
                var waited = (DateTime.UtcNow - waveEnteredAt).TotalSeconds;
                if (waited < ComboStartDelaySec)
                {
                    SetStatus($"{stage} 等待聚拢");
                    return;
                }
                // 移动中不读条（防打断）；超过 12s 仍不停则放弃等待强行开始
                if (playerSpeed > 1.2f && waited < 12.0)
                {
                    SetStatus($"{stage} 等待停稳（v={playerSpeed:F1}）");
                    return;
                }
                while (comboIndex < combo.Length && !Active(combo[comboIndex].Id))
                    comboIndex++;
                if (comboIndex >= combo.Length)
                {
                    comboDone = true;
                }
                else
                {
                    var step = combo[comboIndex];
                    if (ExecuteComboStep(step, player, target, out var reason))
                    {
                        comboStepInFlight = true;
                        if (step.Kind == ComboKind.Channel)
                        {
                            lockKind = LockKind.Flurry;
                            lockUntil = DateTime.UtcNow.AddSeconds(4.6);
                            lockFinalePending = true;
                        }
                        SetStatus($"{stage} 连招派发 {comboIndex + 1}/{combo.Length}");
                        return;
                    }
                    SetStatus($"{stage} 连招等待：{reason}");
                    return;
                }
            }
        }

        // 收尾阶段：三技能循环直到脱战（不等DoT跳完，残血直接灌伤害）
        foreach (var (id, cd) in FinisherPriority)
        {
            if (!Active(id))
                continue;
            if (cooldowns.TryGetValue(id, out var nextAt) && DateTime.UtcNow < nextAt)
                continue;
            var selfCast = id == S.TheRamsVoice;
            if (Cast(id, player, target, selfCast, out _))
            {
                cooldowns[id] = DateTime.UtcNow.AddSeconds(cd);
                SetStatus($"{stage} 收尾 {id}");
                return;
            }
            cooldowns[id] = DateTime.UtcNow.AddSeconds(3);
        }
        // 收尾限定三技能——收尾期1s读条纯属浪费，全CD就干等
        SetStatus($"{stage} 收尾观察");
    }

    private bool ExecuteComboStep(ComboStep step, IBattleChara player, IBattleChara target, out string reason)
    {
        switch (step.Kind)
        {
            case ComboKind.Self:
                return Cast(step.Id, player, null, true, out reason);
            case ComboKind.Ground:
                return CastGround(step.Id, player, target, out reason);
            default:
                return Cast(step.Id, player, target, false, out reason);
        }
    }

    // 第三波：AutoDuty 主导冻结连招。脑全程静默，直到观察到超振动（或 35s 兜底超时）后才清漏网。
    private void TickWave3Support(IBattleChara player, bool inCombat)
    {
        if (!inCombat)
        {
            SetStatus("第三波 等待");
            return;
        }
        if (wave3EnteredAt == DateTime.MinValue)
            wave3EnteredAt = DateTime.UtcNow;
        var waited = (DateTime.UtcNow - wave3EnteredAt).TotalSeconds;
        if (!wave3UvDone && waited < 35.0) // 窗口加宽
        {
            SetStatus($"第三波 静默（等AutoDuty连招 {waited:F0}s）");
            return;
        }
        // 超振动后强制静默5s再清漏网——观察到动作≠死亡结算完成
        // 2s读条+服务器死亡延迟期间小怪"看着还活着"，此时读条音爆必卡。
        // 5s宽限后仍站着的才是真·漏网（未冻结）。
        if (wave3UvDone && (DateTime.UtcNow - wave3UvAt).TotalSeconds < 5.0)
        {
            SetStatus("第三波 超振动结算中");
            return;
        }
        // 连招已结算：漏网之鱼都是未冻结的，安全输出
        var target = ResolveTarget(player.Position);
        if (target != null && Cast(S.SonicBoom, player, target, false, out _))
            SetStatus("第三波 清漏网");
        else
            SetStatus("第三波 观察");
    }

    // ================= 尼禄行为 =================
    private void TickNero(IBattleChara player, bool inCombat)
    {
        if (!inCombat)
        {
            SetStatus("尼禄 等待开战");
            return;
        }
        // 魔导爪优先转火：Boss=ID匹配或场内血量最高者，其余皆为爪 → 音爆点杀
        var all = EnemiesNear(player.Position, 60f).ToList();
        var nero = all.FirstOrDefault(o => o is IBattleNpc n && (n.NameId == NpcNero || n.DataId == NpcNero))
            ?? all.OrderByDescending(o => o.MaxHp).FirstOrDefault();
        var add = all.Where(o => nero == null || o.GameObjectId != nero.GameObjectId)
            .OrderBy(o => Vector3.DistanceSquared(player.Position, o.Position))
            .FirstOrDefault();
        if (add != null)
        {
            if (Svc.Targets.Target?.GameObjectId != add.GameObjectId)
                Svc.Targets.Target = add;
            if (Cast(S.SonicBoom, player, add, false, out _))
            {
                SetStatus($"转火魔导爪 HP={add.CurrentHp}");
                return;
            }
        }
        TickBossFiller(player, inCombat);
    }

    // ================= Boss 输出体系 =================
    // 结构：开场定番 → (DoT维护 + 能力技好了就用 + 乱拳/音爆按距离混合填充)。
    // 纪律：瞬发为骨架不怕走位打断；减伤窗口前6s停止一切输出动作。
    // 鬼宿脚不进Boss循环（以躲为主通道必断）；穿甲散弹攒满4层再一次泄完。

    // 定番序列：怒发冲冠→死亡烈焰→怒发冲冠→魔法吐息→破防→捕食
    private static readonly (uint Id, bool Self)[] OpenerSeq =
        [(S.Bristle, true), (S.MortalFlame, false), (S.Bristle, true), (S.BreathOfMagic, false), (S.Devour, false)];
    // DoT 维护序列：怒发冲冠→魔法吐息（60s DoT，没了就补）
    private static readonly (uint Id, bool Self)[] DotSeq =
        [(S.Bristle, true), (S.BreathOfMagic, false)];
    // 55s盲计时器废除——改真眼：每秒读当前目标StatusList里BreathOfMagic(3712)剩余时间，<=10s才续

    private (uint Id, bool Self)[]? seq;
    private int seqIndex;
    private bool seqInFlight;
    private DateTime seqStepStartedAt = DateTime.MinValue;
    private bool openerDone;
    private float breathDotRemaining;   // 当前目标身上3712剩余秒数；<=0=缺失
    private DateTime nextDotPollAt = DateTime.MinValue;
    private DateTime breathCastSuppressUntil = DateTime.MinValue; // 吐息派发后压制期，等debuff落地

    // 穿甲散弹充能估算（30s/层，满4层才泄）
    private int surgeCharges = 4;

    // 能力技排班（CD好了就用）：(id, CD秒, 自身AoE范围[0=目标型无脑放])
    private static readonly (uint Id, double Cd, float SelfRange)[] BossWeaves =
    [
        (S.Devour, 60, 0f),         // 提到首位——贴身窗口稀缺，60sCD最长，必须最高优先抢GCD
        (S.FeatherRain, 30, -1f),   // 1 = 地面定位特殊处理
        (S.ShockStrike, 60, 0f),
        (S.Nightbloom, 120, 0f),
        (S.SeaShanty, 120, 10f),
        (S.BeingMortal, 120, 10f),
    ];

    private void ResetBossOffense()
    {
        timelineInjected = false;
        hits.Clear(); // 换Boss清掉上一场的排班
        seq = OpenerSeq;
        seqIndex = 0;
        seqInFlight = false;
        openerDone = false;
        breathDotRemaining = 0f;
        nextDotPollAt = DateTime.MinValue;
        breathCastSuppressUntil = DateTime.MinValue;
        surgeCharges = 4;
        neroPostStackHealDone = false; // 换Boss重置
        neroPostStackHealStarted = false;
        neroTb1HitAt = DateTime.MinValue;
        neroAddSurecastUsed = false;
        neroAddsFirstSeenAt = DateTime.MinValue;
        neroCenterCaptured = false;
        neroAddsSeen = false;
        gaiusPostStackHealDone = false;
        gaiusPostStackHealStarted = false;
        gaiusStack2HitAt = DateTime.MinValue;
        chelonianSkipCounter = false;
        phantomBreathIds.Clear();
    }

    // 小怪原地钉住（原理：机制站位优先于接近跟随——AGENTS.md契约）
    private SafeZoneAreaHandle? addPinGoal;

    private void TickAddPin(IBattleChara player, Stage stage, bool inCombat)
    {
        // 中心点跟踪：持续记录尼禄本体位置——召唤读条时他必在场地中心，
        // 小怪出现时即冻结为钉点（开场站位并非中心，不能开战时捕获）
        if (stage == Stage.Nero && inCombat && !neroAddsSeen)
        {
            var nero0 = EnemiesNear(player.Position, 60f).FirstOrDefault(o => o is IBattleNpc npc
                && (npc.NameId == NpcNero || npc.DataId == NpcNero));
            if (nero0 != null)
            {
                neroCenterPos = nero0.Position;
                neroCenterCaptured = true;
            }
        }
        var addsAlive = stage == Stage.Nero && inCombat && EnemiesNear(player.Position, 60f)
            .Any(o => o is IBattleNpc { IsTargetable: true, IsDead: false } npc
                && npc.NameId != NpcNero && npc.DataId != NpcNero
                && npc.NameId != NpcPhantom && npc.DataId != NpcPhantom);
        if (addsAlive && !neroAddsSeen)
        {
            neroAddsSeen = true;
            if (addPinGoal != null) // 预钉位置可能偏——按召唤完成后的本体位置重建
            {
                SafeZone.Remove(addPinGoal.Value);
                addPinGoal = null;
            }
        }
        // 提前钉：死刑#1命中后8s（≈分摊#1落地、召唤读条窗口）即钉场地中心，等小怪爬全场；
        // 小怪出现后维持；小怪清空解除。小怪见过一次后不再提前钉（第二波已被输出压没，
        // 若真出现 addsAlive 仍会重新触发钉）。
        var stackWindowOpen = neroTb1HitAt != DateTime.MinValue
            && (DateTime.Now - neroTb1HitAt).TotalSeconds >= 8;
        var pinWanted = stage == Stage.Nero && inCombat && neroCenterCaptured
            && (addsAlive || (stackWindowOpen && !neroAddsSeen));
        if (pinWanted)
        {
            if (addPinGoal == null)
            {
                addPinGoal = SafeZone.AddPersistentSafeArea(
                    new CircleTemplate(2.0f), new StaticTransform(neroCenterPos, 0f));
                Log(addsAlive ? "[青魔脑] 小怪出现：中心钉住远程集火" : "[青魔脑] 分摊后预钉场地中心");
            }
        }
        else if (addPinGoal != null)
        {
            SafeZone.Remove(addPinGoal.Value);
            addPinGoal = null;
            Log("[青魔脑] 小怪清空：解除钉住");
        }
    }

    private void TickBossFiller(IBattleChara player, bool inCombat)
    {
        if (!inCombat)
        {
            SetStatus($"{stage} 等待开战");
            return;
        }
        // Boss 对象识别不可靠（同一只 Boss 可能有两个 ID）——匹配不到就取场内血最多的敌人
        // 近旁小怪优先于Boss——尼禄召唤魔导爪时AutoDuty会抢目标转火
        // 脑主动认账优先点小怪（AoE顺手清），两个系统目标一致就不再拉锯
        var boss = FindBossChara()
            ?? EnemiesNear(player.Position, 60f).OrderByDescending(o => o.MaxHp).FirstOrDefault();
        if (boss != null && stage is Stage.Nero or Stage.Gaius or Stage.Colossus)
        {
            // 击退是小怪近身触发的——绝不能让它贴脸！
            // 正确战术=不限距离选最近小怪远程集火（音爆25m），在它爬到脸上之前打死
            var add = EnemiesNear(player.Position, 60f)
                .Where(o => o.GameObjectId != boss.GameObjectId && o is IBattleNpc { IsTargetable: true, IsDead: false }
                    && !(o is IBattleNpc an && (an.NameId == NpcPhantom || an.DataId == NpcPhantom)))
                .OrderBy(o => Vector3.DistanceSquared(player.Position, o.Position))
                .FirstOrDefault();
            if (add != null && stage == Stage.Nero)
                boss = add;
        }
        // 分身阶段：优先选最近的幻影（分身提前存在于场边但仅分身阶段可选中）
        var phantom = EnemiesNear(player.Position, 60f)
            .Where(o => o is IBattleNpc { IsTargetable: true, IsDead: false } npc
                && (npc.NameId == NpcPhantom || npc.DataId == NpcPhantom))
            .OrderBy(o => Vector3.DistanceSquared(player.Position, o.Position))
            .FirstOrDefault();
        if (stage == Stage.Gaius && phantom != null)
            boss = phantom;
        if (boss == null)
        {
            SetStatus($"{stage} 找不到目标");
            return;
        }
        // 采纳仅限Boss级单位——小怪目标一律不采纳并强制改回Boss（MP接近的是目标
        // 目标=小怪就会被近战模式拖向场边；小怪自己追人，AoE顺手清）
        if (Svc.Targets.Target is IBattleChara { IsDead: false, IsTargetable: true } cur && IsEnemy(cur))
        {
            var curIsBossUnit = cur is IBattleNpc cn
                && (cn.NameId == NpcColossus || cn.NameId == NpcNero || cn.NameId == NpcGaius || cn.NameId == NpcPhantom
                    || cn.DataId == NpcColossus || cn.DataId == NpcNero || cn.DataId == NpcGaius || cn.DataId == NpcPhantom);
            if ((curIsBossUnit || stage == Stage.Nero) && (phantom == null || cur.GameObjectId == boss.GameObjectId))
                boss = cur;
        }
        if (Svc.Targets.Target?.GameObjectId != boss.GameObjectId && boss != null)
            Svc.Targets.Target = boss;
        // 减伤窗口临近时停止一切输出——防占用导致减伤赶不上
        var hitNear = hits.Any(h => !h.Mitigated && h.Plan != MitPlan.None
            && (h.HitAt - DateTime.UtcNow).TotalSeconds is > 0 and < 6.0);
        if (hitNear)
        {
            SetStatus($"{stage} 等待减伤窗口");
            return;
        }

        // 尼禄小怪期原地钉住——目标圈=机制站位，优先于MP接近跟随
        // 近战模式也走不了，站桩远程集火。小怪清完立即撤钉恢复自由
        TickAddPin(player, stage, inCombat);

        // 移动中不起新读条（躲机制移动时抑制）
        var repositioning = playerSpeed > 1.2f;

        // 充能读取（FFCS GetCurrentCharges 真实值，不用时间估算）
        unsafe
        {
            surgeCharges = (int)ActionManager.Instance()->GetCurrentCharges(S.Surpanakha);
        }

        // 序列执行（定番 / DoT 维护）：确认制+超时重试
        if (seq != null)
        {
            if (seqInFlight)
            {
                if (lastOutcome == DispatchOutcome.Confirmed)
                {
                    seqInFlight = false;
                    lastOutcome = DispatchOutcome.None;
                    seqIndex++;
                }
                else if (lastOutcome == DispatchOutcome.Timeout)
                {
                    seqInFlight = false;
                    lastOutcome = DispatchOutcome.None;
                    Log($"[青魔脑] {stage} 序列第{seqIndex + 1}步未确认，重试");
                }
                else
                {
                    SetStatus($"{stage} 序列确认中 {seqIndex + 1}/{seq.Length}");
                    return;
                }
            }
            // CD未好的步骤直接跳过（典型：捕食60sCD在尼禄用掉，死等会卡死定番）
            while (seqIndex < seq.Length && (!Active(seq[seqIndex].Id)
                || (cooldowns.TryGetValue(seq[seqIndex].Id, out var cdNext) && DateTime.UtcNow < cdNext)))
                seqIndex++;
            if (seqIndex >= seq.Length)
            {
                // 序列完成
                if (!openerDone)
                {
                    openerDone = true;
                    Log($"[青魔脑] {stage} 定番完成");
                }
                seq = null;
            }
            else
            {
                var step = seq[seqIndex];
                // 走位阻塞冻结卡步逃逸时钟——长时间躲机制不该误跳定番步骤
                if (playerSpeed > 1.2f && CastTimeSpells.Contains(step.Id) && !HasSwiftcast(player))
                {
                    seqStepStartedAt = DateTime.MinValue;
                    SetStatus($"{stage} 序列等待走位结束");
                    return;
                }
                if (seqStepStartedAt == DateTime.MinValue)
                    seqStepStartedAt = DateTime.UtcNow;
                // 卡步逃逸：同一步超过8s放不出来（典型：捕食射程不够），跳过不阻塞整个序列
                if ((DateTime.UtcNow - seqStepStartedAt).TotalSeconds > 8.0)
                {
                    Log($"[青魔脑] {stage} 序列第{seqIndex + 1}步卡住超8s，跳过");
                    seqIndex++;
                    seqStepStartedAt = DateTime.MinValue;
                    return;
                }
                if (Cast(step.Id, player, step.Self ? null : boss, step.Self, out var seqReason))
                {
                    if (step.Id == S.BreathOfMagic)
                        breathCastSuppressUntil = DateTime.UtcNow.AddSeconds(6.0);
                    seqInFlight = true;
                    seqStepStartedAt = DateTime.MinValue;
                    SetStatus($"{stage} 序列派发 {seqIndex + 1}/{seq.Length}");
                    return;
                }
                SetStatus($"{stage} 序列等待：{seqReason}");
                return;
            }
        }
        // DoT 真眼维护（死亡烈焰仅开场永久；分身阶段也吐息
        // HP<10%不续；提前量10s——续dot常撞走位机制需要容错）
        // 每秒轮询当前目标StatusList的BreathOfMagic(3712)剩余时间
        // 分身阶段boss变量已=分身，天然只看当前目标。缺失(<=0)即触发——开场/打空/转场全覆盖。
        var bossHpPct = boss.MaxHp > 0 ? (float)boss.CurrentHp / boss.MaxHp : 1f;
        // 分身识别：前两个吃到DoT的分身才续吐息——后两个分身时大威力能力技已转好，
        // 直接秒杀，DoT跳不满纯浪费（按吃到个体记账，锥形扫到/打空重试都自然正确）
        var targetIsPhantom = boss is IBattleNpc pbn && (pbn.NameId == NpcPhantom || pbn.DataId == NpcPhantom);
        if (DateTime.UtcNow >= nextDotPollAt)
        {
            nextDotPollAt = DateTime.UtcNow.AddSeconds(1.0);
            var st = boss.StatusList.FirstOrDefault(s => s.StatusId == 3712u);
            breathDotRemaining = st != null ? st.RemainingTime : 0f;
            if (targetIsPhantom && breathDotRemaining > 0f)
                phantomBreathIds.Add(boss.EntityId);
        }
        if (seq == null && bossHpPct > 0.10f && breathDotRemaining <= 10.0f
            && !(targetIsPhantom && phantomBreathIds.Count >= 2)
            && DateTime.UtcNow >= breathCastSuppressUntil)
        {
            seq = DotSeq;
            seqIndex = 0;
            seqInFlight = false;
            return;
        }

        // 穿甲散弹：攒满4层一次性泄空（泄弹启动后锁定直到打空
        // GCD未就绪不算失败等下tick，硬失败/超时才放弃）
        if (!surgeBurstActive && surgeCharges >= 4 && Active(S.Surpanakha))
        {
            surgeBurstActive = true;
            surgeBurstExpire = DateTime.UtcNow.AddSeconds(12);
        }
        if (surgeBurstActive)
        {
            if (DateTime.UtcNow >= surgeBurstExpire || surgeCharges <= 0 || !Active(S.Surpanakha))
            {
                surgeBurstActive = false;
            }
            else if (CanAct(player))
            {
                if (Cast(S.Surpanakha, player, boss, false, out _))
                {
                    SetStatus($"{stage} 穿甲散弹泄 {4 - surgeCharges}/4");
                    return;
                }
                // 放不出来不退出——可能是GCD/动画锁，下tick继续；12s总超时兜底
                SetStatus($"{stage} 穿甲泄弹待发");
                return;
            }
        }

        // 鬼宿脚（高伤害通道技，Boss循环内——保留；紧急事项会提前二段打断）
        var dist = Vector3.Distance(player.Position, boss.Position);
        // 排班命中8s内不开通道（通道6s+减伤提前量，8s是平衡值）
        var hitImminent = hits.Any(h => !h.Mitigated && h.Plan != MitPlan.None
            && (h.HitAt - DateTime.UtcNow).TotalSeconds is > 0 and < 8.0);
        if (!hitImminent && !repositioning && Active(S.PhantomFlurry) && dist <= 8f + boss.HitboxRadius
            && (!cooldowns.TryGetValue(S.PhantomFlurry, out var flurryNext) || DateTime.UtcNow >= flurryNext))
        {
            if (Cast(S.PhantomFlurry, player, null, true, out _))
            {
                cooldowns[S.PhantomFlurry] = DateTime.UtcNow.AddSeconds(120);
                lockKind = LockKind.Flurry;
                lockUntil = DateTime.UtcNow.AddSeconds(4.6);
                lockFinalePending = true;
                SetStatus($"{stage} 鬼宿脚通道开始");
                return;
            }
            cooldowns[S.PhantomFlurry] = DateTime.UtcNow.AddSeconds(4);
        }

        // 能力技排班（RSR式织入，参考RotationSolverReborn的架构）
        // 能力技不占GCD流水线：fire-and-forget不进pending确认槽，填充等确认期间照织。
        // 三门禁：读条中不织（织入必打断）；GCD就绪/末尾0.6s不织（anti-clipping——织入动画锁
        // 会卡下一个GCD起手，贪能力反亏GCD uptime，RSR用0.5s红线）；游戏GetActionStatus自验兜底。
        // 注：RSR靠hook改动画锁计时，脚本层做不到，织入时机保守半秒级。
        var gcdRemain = ActionHelper.GetGcdRemain();
        var canWeave = !player.IsCasting && gcdRemain > 0.6f && !PromeRotation.Core.GameData.IsPlayerOccupied();
        if (canWeave)
        {
            foreach (var (wid, cd, selfRange) in BossWeaves)
            {
                if (!Active(wid))
                    continue;
                if (cooldowns.TryGetValue(wid, out var nextAt) && DateTime.UtcNow < nextAt)
                    continue;
                if (wid == S.ShockStrike && stage == Stage.Nero && !neroAddsSeen)
                    continue; // 轰雷预留小怪：60sCD，小怪出现前用掉=召唤时必在CD
                if (selfRange > 0 && dist > selfRange + boss.HitboxRadius)
                    continue; // 射程不够不算失败，等贴近
                if (wid == S.Devour && dist > 3f + boss.HitboxRadius)
                    continue; // 捕食3m射程预检——够不着就不尝试（不算失败不占用判断）
                bool fired;
                if (selfRange < 0)
                    fired = CastGround(wid, player, boss, out _, true);
                else
                    fired = Cast(wid, player, selfRange > 0 ? null : boss, selfRange > 0, out _, true);
                if (fired)
                {
                    cooldowns[wid] = DateTime.UtcNow.AddSeconds(cd);
                    SetStatus($"{stage} 能力 {wid}");
                    return;
                }
                cooldowns[wid] = DateTime.UtcNow.AddSeconds(1.0); // 硬失败短罚1s即可
            }
        }

        // 正义飞踢：纯伤害瞬发，仅目标未读条的安全期使用（不作突进用）
        if (canWeave && !boss.IsCasting && Active(S.JKick)
            && (!cooldowns.TryGetValue(S.JKick, out var jkNext) || DateTime.UtcNow >= jkNext))
        {
            if (Cast(S.JKick, player, boss, false, out _, true))
            {
                cooldowns[S.JKick] = DateTime.UtcNow.AddSeconds(60);
                SetStatus($"{stage} 正义飞踢");
                return;
            }
            cooldowns[S.JKick] = DateTime.UtcNow.AddSeconds(4);
        }

        // 填充：贴身乱拳 / 远程音爆
        var meleeRange = 3f + player.HitboxRadius + boss.HitboxRadius;
        if (dist <= meleeRange && Active(S.GoblinPunch))
        {
            if (Cast(S.GoblinPunch, player, boss, false, out _))
            {
                SetStatus($"{stage} 乱拳");
                return;
            }
        }
        string reason = "";
        if (!repositioning && Cast(S.SonicBoom, player, boss, false, out reason))
            SetStatus($"{stage} 音爆");
        else if (repositioning)
            SetStatus($"{stage} 移动就位中");
        else
            SetStatus($"{stage} 等待：{reason}");
    }

    private bool surgeBurstActive;
    private DateTime surgeBurstExpire;

    // 身位主动带位已删除（目标区解算与自动躲避冲突）。
    // 保留被动模式：近战范围乱拳（正面加成靠运气）、远程音爆。



    // ================= 治疗辅助（：捕食移出治疗体系，仅作输出） =================
    private DateTime lastHealAt = DateTime.MinValue;
    private const double HealDebounceSec = 3.5; // 治疗去抖：血量还没抬上来之前不重复读

    private bool HealDebounced()
        => (DateTime.UtcNow - lastHealAt).TotalSeconds < HealDebounceSec;

    // 急救：即刻+补水。即刻只是前置不算治疗，不触发去抖阻塞紧随的补水。
    private bool TryEmergencyHeal(IBattleChara player, out string name)
    {
        name = "";
        if (!Active(S.Rehydration))
            return false;
        if (!player.IsCasting && CastRoleOrSpell(S.Swiftcast, player, null, true, silentFail: true))
        {
            cooldowns[S.Swiftcast] = DateTime.UtcNow.AddSeconds(60);
            name = "即刻咏唱(补水前置)";
            return true;
        }
        if (HealDebounced())
            return false;
        if (Cast(S.Rehydration, player, null, true, out _))
        {
            lastHealAt = DateTime.UtcNow;
            name = "补水";
            return true;
        }
        return false;
    }

    // 即刻CD记账（60s）——低压Boss"没即刻就白风"需要可查的可得性
    private bool SwiftcastUp(DateTime now)
        => !cooldowns.TryGetValue(S.Swiftcast, out var scNext) || now >= scNext;

    private bool TryWhiteWind(IBattleChara player, out string name)
    {
        name = "";
        if (HealDebounced() || !Active(S.WhiteWind))
            return false;
        if (Cast(S.WhiteWind, player, null, true, out _))
        {
            lastHealAt = DateTime.UtcNow;
            name = "白风";
            return true;
        }
        return false;
    }

    // ================= 执行层 =================
    private void UpdateSpeed(IBattleChara player)
    {
        var now = DateTime.UtcNow;
        var dt = (now - lastPosAt).TotalSeconds;
        if (dt > 0.05)
        {
            var inst = Vector3.Distance(player.Position, lastPos) / (float)dt;
            playerSpeed = playerSpeed * 0.6f + inst * 0.4f; // 平滑
            lastPos = player.Position;
            lastPosAt = now;
        }
    }

    // 锥形技能面向（魔法吐息/鬼宿脚/穿甲散弹）
    private static readonly uint[] ConeSpells = [S.BreathOfMagic, S.PhantomFlurry, S.Surpanakha];

    // 读条技能表（读条时间源自上游 ActionQueue/BLU.cs）——移动中不起读条（必被打断）
    // 瞬发不在表内不受影响。未收录的技能默认不拦，宁可放过不可错杀。
    private static readonly HashSet<uint> CastTimeSpells =
    [
        S.Bristle,          // 1.0s
        S.WhiteWind,        // 2.0s
        S.OffGuard,         // 1.0s
        S.MightyGuard,      // 2.0s
        S.TheRamsVoice,     // 2.0s
        S.SonicBoom,        // 1.0s
        S.Devour,           // 1.0s
        S.ChelonianGate,    // 2.0s
        S.BasicInstinct,    // 2.0s
        S.Ultravibration,   // 2.0s
        S.DragonForce,      // 2.0s
        S.HydroPull,        // 2.0s
        S.Rehydration,      // 5.0s
        S.BreathOfMagic,    // 2.0s
        S.MortalFlame,      // 2.0s
    ];

    // 即刻咏唱(167)在位时读条变瞬发，不拦（分摊后即刻补水走位中也能用）
    private static bool HasSwiftcast(IBattleChara player) => player.StatusList.Any(s => s.StatusId == 167u);
    private float faceHeading;
    private DateTime faceUntil = DateTime.MinValue;

    private void FaceTargetNow(IBattleChara player, IBattleChara target)
    {
        var dx = target.Position.X - player.Position.X;
        var dz = target.Position.Z - player.Position.Z;
        faceHeading = MathF.Atan2(dx, dz); // FFXIV朝向约定：facing=(sin,cos)
        faceUntil = DateTime.UtcNow.AddSeconds(3.0); // 覆盖读条全程，每tick刷新续租
        Hints.SetFacing(faceHeading);
    }

    // / <summary>每tick调用：面向租约500ms需持续刷新；过期自动释放。</summary>
    private void TickFacing()
    {
        if (DateTime.UtcNow >= faceUntil)
            return;
        Hints.SetFacing(faceHeading);
    }

    private bool CanAct(IBattleChara player)
    {
        if (player.IsCasting || pendingId != 0)
            return false;
        if (PromeRotation.Core.GameData.IsPlayerOccupied())
            return false;
        return ActionHelper.GetAnimationLock() <= 0;
    }

    // 职能技或青魔通用入口：职能技不在技能书里，跳过装备检查
    private bool CastRoleOrSpell(uint actionId, IBattleChara player, IBattleChara? target, bool targetSelf, bool silentFail = false)
    {
        var isRole = actionId is S.Swiftcast or S.Surecast or S.Addle or S.LucidDreaming;
        if (!isRole && !Active(actionId))
            return false;
        return CastRaw(actionId, player, target, targetSelf, out _);
    }

    private bool Cast(uint actionId, IBattleChara player, IBattleChara? target, bool targetSelf, out string reason, bool asWeave = false)
    {
        // 移动中不起读条——MP拖着躲机制时起读条必断
        // 停下来再读才是有效尝试。减伤/治疗同理：拖着走时读了也白读，不亏任何真实机会。
        if (playerSpeed > 1.2f && CastTimeSpells.Contains(actionId) && !HasSwiftcast(player))
        {
            reason = "移动中（读条技能）";
            return false;
        }
        if (!targetSelf && target != null && ConeSpells.Contains(actionId) && Active(actionId))
            FaceTargetNow(player, target);
        if (!Active(actionId))
        {
            reason = "未装备";
            return false;
        }
        return CastRaw(actionId, player, target, targetSelf, out reason, asWeave);
    }

    // asWeave=织入类能力技——青魔能力技在Lumina分类是"魔法"会被误判Gcd
    // 但它们冷却组独立、实战可织入，必须跳过GCD检查；且fire-and-forget不占pending确认槽
    private bool CastRaw(uint actionId, IBattleChara player, IBattleChara? target, bool targetSelf, out string reason, bool asWeave = false)
    {
        reason = "";
        var adjusted = ActionHelper.GetAdjustedActionId(actionId);
        var type = ActionHelper.ResolveActionType(adjusted);
        var gcd = ActionHelper.GetGcdRemain();
        if (!asWeave && type == HostActionType.Gcd && gcd > 0.5f)
        {
            reason = "GCD 未就绪";
            return false;
        }
        var actualTarget = targetSelf ? player : target;
        if (actualTarget == null)
        {
            reason = "无目标";
            return false;
        }
        unsafe
        {
            var manager = ActionManager.Instance();
            if (manager == null)
            {
                reason = "ActionManager 不可用";
                return false;
            }
            var st = manager->GetActionStatus(NativeActionType.Action, adjusted, actualTarget.GameObjectId, checkRecastActive: asWeave || type != HostActionType.Gcd);
            if (st != 0)
            {
                reason = $"技能不可用（{st}）";
                return false;
            }
        }
        if (!asWeave)
        {
            pendingId = actionId;
            pendingAdjusted = adjusted;
            attemptedAt = DateTime.UtcNow;
        }
        ActionUpdaterRouter.UseAction(new PAction(adjusted, type, ActionTargetType.Self) { NetworkTid = actualTarget.EntityId });
        return true;
    }

    // 地面定位技能（飞翎雨）：直接走 FFCS UseActionLocation
    private bool CastGround(uint actionId, IBattleChara player, IBattleChara target, out string reason, bool asWeave = false)
    {
        reason = "";
        if (!Active(actionId))
        {
            reason = "未装备";
            return false;
        }
        var adjusted = ActionHelper.GetAdjustedActionId(actionId);
        if (!asWeave && ActionHelper.GetGcdRemain() > 0.5f)
        {
            reason = "GCD 未就绪";
            return false;
        }
        unsafe
        {
            var manager = ActionManager.Instance();
            if (manager == null)
            {
                reason = "ActionManager 不可用";
                return false;
            }
            var pos = target.Position;
            var st = manager->GetActionStatus(NativeActionType.Action, adjusted, target.GameObjectId, checkRecastActive: asWeave);
            if (st != 0)
            {
                reason = $"技能不可用（{st}）";
                return false;
            }
            if (!asWeave)
            {
                pendingId = actionId;
                pendingAdjusted = adjusted;
                attemptedAt = DateTime.UtcNow;
            }
            var ok = manager->UseActionLocation(NativeActionType.Action, adjusted, target.GameObjectId, &pos, 0);
            if (!ok)
            {
                if (!asWeave)
                    pendingId = pendingAdjusted = 0;
                reason = "地面施放失败";
                return false;
            }
            return true;
        }
    }

    // ================= 辅助 =================
    private bool Active(uint actionId) => spellbook.Contains(actionId);

    private void RefreshSpellbook(IBattleChara player)
    {
        if (DateTime.UtcNow < spellbookRefreshAt)
            return;
        spellbookRefreshAt = DateTime.UtcNow.AddSeconds(5);
        if (player.ClassJob.RowId != 36)
            return;
        unsafe
        {
            var ids = Enumerable.Range(0, 24)
                .Select(slot => ActionManager.Instance()->GetActiveBlueMageActionInSlot(slot))
                .Where(id => id != 0)
                .ToArray();
            if (ids.Length > 0)
            {
                spellbook.Clear();
                spellbook.UnionWith(ids);
            }
        }
    }

    private static IEnumerable<IBattleChara> EnemiesNear(Vector3 pos, float radius)
        => Svc.Objects.OfType<IBattleChara>()
            .Where(o => !o.IsDead && o.IsTargetable && IsEnemy(o) && Vector3.Distance(pos, o.Position) <= radius);

    private static IBattleNpc? FindBoss()
        => Svc.Objects.OfType<IBattleNpc>()
            .FirstOrDefault(o => !o.IsDead && o.IsTargetable
                && (o.NameId == NpcColossus || o.NameId == NpcNero || o.NameId == NpcGaius || o.NameId == NpcPhantom
                    || o.DataId == NpcColossus || o.DataId == NpcNero || o.DataId == NpcGaius || o.DataId == NpcPhantom));

    private static IBattleChara? FindBossChara() => FindBoss() as IBattleChara;

    private static IBattleChara? ResolveTarget(Vector3 position)
    {
        if (Svc.Targets.Target is IBattleChara { IsDead: false, IsTargetable: true } current && IsEnemy(current))
            return current;
        var nearest = EnemiesNear(position, 60f)
            .OrderBy(o => Vector3.DistanceSquared(position, o.Position))
            .FirstOrDefault();
        if (nearest != null)
            Svc.Targets.Target = nearest;
        return nearest;
    }

    private static unsafe bool IsEnemy(IBattleChara target) => target.Address != 0
        && ActionManager.ClassifyTarget((FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)target.Address) == ActionManager.TargetCategory.Enemy;

    private void HoldAcr()
    {
        if (pausedAcr)
            return;
        if (PromeSettings.Instance.EnableAcr == AcrState.On)
        {
            PromeSettings.Instance.EnableAcr = AcrState.Hold;
            pausedAcr = true;
            Log("[青魔脑] 已暂停 PR ACR");
        }
    }

    private void ReleaseAcr()
    {
        if (!pausedAcr)
            return;
        pausedAcr = false;
        if (PromeSettings.Instance.EnableAcr == AcrState.Hold)
        {
            PromeSettings.Instance.EnableAcr = AcrState.On;
            Log("[青魔脑] 已恢复 PR ACR");
        }
    }

    private void SetStatus(string s)
    {
        status = s;
        if (DateTime.UtcNow >= nextStatusLogAt)
        {
            nextStatusLogAt = DateTime.UtcNow.AddSeconds(10);
            Log($"[青魔脑] {s}");
        }
    }
}
