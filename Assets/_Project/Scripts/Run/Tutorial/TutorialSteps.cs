using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Một bài của Tutorial Hub: dải bước [firstStep, lastStep] của Intro Stage (PHASE4_PLAN §4.1).</summary>
    public readonly struct TutorialLesson
    {
        public readonly string TitleKey;
        public readonly string DescKey;
        public readonly int FirstStep;
        public readonly int LastStep;

        public TutorialLesson(string titleKey, string descKey, int firstStep, int lastStep)
        {
            TitleKey = titleKey;
            DescKey = descKey;
            FirstStep = firstStep;
            LastStep = lastStep;
        }
    }

    /// <summary>
    /// 13 bước mặc định + 5 bài (PHASE4_PLAN §4). Chữ tối đa 1–2 dòng ngắn (GDD §10 #61). Zone hạ cánh dùng
    /// <c>zoneId = số bước</c> (Z02..Z09, xem <see cref="TutorialChunkLibrary"/>). Số tinh chỉnh lấy từ <see cref="GameBalance"/>.
    /// </summary>
    public static class TutorialSteps
    {
        public const int StepCount = 13;

        public static readonly TutorialLesson[] Lessons =
        {
            new TutorialLesson("tut.lesson.1.title", "tut.lesson.1.desc", (int)TutorialStepId.Aim, (int)TutorialStepId.Launch),
            new TutorialLesson("tut.lesson.2.title", "tut.lesson.2.desc", (int)TutorialStepId.Charges, (int)TutorialStepId.Dive),
            new TutorialLesson("tut.lesson.3.title", "tut.lesson.3.desc", (int)TutorialStepId.Fruit, (int)TutorialStepId.Combo),
            new TutorialLesson("tut.lesson.4.title", "tut.lesson.4.desc", (int)TutorialStepId.Stomp, (int)TutorialStepId.Hazard),
            new TutorialLesson("tut.lesson.5.title", "tut.lesson.5.desc", (int)TutorialStepId.Buff, (int)TutorialStepId.Portal),
        };

        private static readonly Rect LowerHalf = new Rect(0f, 0f, 1f, 0.5f);

        public static List<TutorialStepSpec> CreateDefault(GameBalance balance = null)
        {
            var minShow = balance != null ? balance.tutorialMinStepSeconds : 1f;
            var fruits = balance != null ? balance.tutorialFruitsRequired : 3;
            var coins = balance != null ? balance.tutorialCoinsRequired : 1;
            var combo = balance != null ? balance.tutorialComboRequired : 2;

            var none = InputGate.None;
            var aimOnly = new InputGate { allowAim = true }.WithPressArea(LowerHalf);
            var aimLaunch = new InputGate { allowAim = true, allowLaunch = true }.WithPressArea(LowerHalf);
            var noDive = new InputGate { allowAim = true, allowLaunch = true };
            var all = InputGate.All;

            return new List<TutorialStepSpec>
            {
                Step(TutorialStepId.Welcome, none, minShow, Req(TutorialSignalKind.Confirm)),
                Step(TutorialStepId.Aim, aimOnly, minShow, Req(TutorialSignalKind.AimHeld))
                    .WithHint(TutorialHintKind.Drag, TutorialHighlight.ScreenArea),
                Step(TutorialStepId.Launch, aimLaunch, minShow, Req(TutorialSignalKind.Landed, 1, 2))
                    .WithHint(TutorialHintKind.Drag, TutorialHighlight.WorldZone),
                Step(TutorialStepId.Charges, noDive, minShow,
                        Req(TutorialSignalKind.Launched, 1, -1, 0, 0),
                        Req(TutorialSignalKind.Landed, 1, 3))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.HudCharges).Ordered().WithHintKey("tut.hint.pass_through"),
                Step(TutorialStepId.WallBounce, noDive, minShow,
                        Req(TutorialSignalKind.WallBounced),
                        Req(TutorialSignalKind.Landed, 1, 4))
                    .WithHint(TutorialHintKind.Drag, TutorialHighlight.WorldZone).Ordered(),
                Step(TutorialStepId.Dive, all, minShow,
                        Req(TutorialSignalKind.DiveStarted),
                        Req(TutorialSignalKind.Landed, 1, 5))
                    .WithHint(TutorialHintKind.Tap, TutorialHighlight.None).Ordered(),
                Step(TutorialStepId.Fruit, all, minShow,
                        TutorialRequirement.Of(TutorialSignalKind.FruitCollected, fruits, keepOnReset: true),
                        TutorialRequirement.Of(TutorialSignalKind.CoinCollected, coins, keepOnReset: true),
                        Req(TutorialSignalKind.Landed, 1, 6))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.WorldZone),
                Step(TutorialStepId.Combo, all, minShow,
                        TutorialRequirement.Of(TutorialSignalKind.FruitCollected, 1, -1, combo),
                        Req(TutorialSignalKind.Landed, 1, 7))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.HudCombo),
                Step(TutorialStepId.Stomp, all, minShow,
                        TutorialRequirement.Of(TutorialSignalKind.EnemyKilled, keepOnReset: true), // quái đã chết không hồi lại
                        Req(TutorialSignalKind.Landed, 1, 8))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.WorldZone).Ordered().WithHintKey("tut.hint.enemy_side"),
                Step(TutorialStepId.Hazard, all, minShow, Req(TutorialSignalKind.Landed, 1, 9))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.WorldZone),
                Step(TutorialStepId.Buff, none, minShow, Req(TutorialSignalKind.BuffPicked))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.BuffCards),
                Step(TutorialStepId.Portal, all, minShow, Req(TutorialSignalKind.PortalReached))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.Portal),
                Step(TutorialStepId.Complete, none, minShow, Req(TutorialSignalKind.Confirm)),
            };
        }

        private static TutorialRequirement Req(TutorialSignalKind kind, int count = 1, int zoneId = -1,
            int min = int.MinValue, int max = int.MaxValue) =>
            TutorialRequirement.Of(kind, count, zoneId, min, max);

        private static TutorialStepSpec Step(TutorialStepId id, InputGate gate, float minShow, params TutorialRequirement[] rules)
        {
            var key = StepKey(id);
            return new TutorialStepSpec
            {
                id = id,
                titleKey = $"tut.step.{key}.title",
                bodyKey = $"tut.step.{key}.body",
                gate = gate,
                minShowSeconds = minShow,
                respawnZoneId = RespawnZone(id),
                requirements = rules,
            };
        }

        /// <summary>Zone đặt lại khi chết: bục đích của bước trước (Aim/Launch → sàn xuất phát; Portal → bục bẫy, vì bước Buff không đáp).</summary>
        private static int RespawnZone(TutorialStepId id)
        {
            switch (id)
            {
                case TutorialStepId.Welcome:
                case TutorialStepId.Complete: return -1;
                case TutorialStepId.Aim:
                case TutorialStepId.Launch: return TutorialChunkLibrary.ZoneStart;
                case TutorialStepId.Portal: return TutorialChunkLibrary.ZoneHazard;
                default: return (int)id - 1;
            }
        }

        private static TutorialStepSpec WithHint(this TutorialStepSpec s, TutorialHintKind kind, TutorialHighlight highlight)
        {
            s.hintKind = kind;
            s.highlight = highlight;
            return s;
        }

        private static TutorialStepSpec Ordered(this TutorialStepSpec s)
        {
            s.ordered = true;
            return s;
        }

        private static TutorialStepSpec WithHintKey(this TutorialStepSpec s, string key)
        {
            s.hintKey = key;
            return s;
        }

        /// <summary>Khoá chuỗi (<c>tut.step.&lt;key&gt;.title/body</c>) của một bước.</summary>
        public static string StepKey(TutorialStepId id)
        {
            switch (id)
            {
                case TutorialStepId.Welcome: return "welcome";
                case TutorialStepId.Aim: return "aim";
                case TutorialStepId.Launch: return "launch";
                case TutorialStepId.Charges: return "charges";
                case TutorialStepId.WallBounce: return "wall";
                case TutorialStepId.Dive: return "dive";
                case TutorialStepId.Fruit: return "fruit";
                case TutorialStepId.Combo: return "combo";
                case TutorialStepId.Stomp: return "stomp";
                case TutorialStepId.Hazard: return "hazard";
                case TutorialStepId.Buff: return "buff";
                case TutorialStepId.Portal: return "portal";
                default: return "complete";
            }
        }
    }
}
