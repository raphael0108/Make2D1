using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Dữ liệu 12 bước (2 thẻ ghi chú) + 5 bài + chuỗi vi/en (PHASE4_PLAN §4, §6).</summary>
    public class TutorialCatalogTests
    {
        private static readonly string[] Langs = { SaveSettings.LanguageVi, SaveSettings.LanguageEn };

        private static LocalizationTable LoadTable()
        {
            var asset = Resources.Load<TextAsset>(Localization.ResourcePath);
            Assert.IsNotNull(asset, "thiếu strings.csv");
            return LocalizationTable.Parse(asset.text);
        }

        [Test]
        public void TwelveSteps_InOrder_WithRules()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.AreEqual(12, TutorialSteps.StepCount);
            Assert.AreEqual(TutorialSteps.StepCount, steps.Count);
            for (var i = 0; i < steps.Count; i++)
            {
                Assert.AreEqual(i, (int)steps[i].id);
                Assert.IsNotEmpty(steps[i].requirements, $"bước {i} không có luật hoàn thành");
            }
            Assert.IsTrue(steps[(int)TutorialStepId.Welcome].IsConfirmOnly);
            Assert.IsTrue(steps[(int)TutorialStepId.Complete].IsConfirmOnly);
            for (var i = 1; i < steps.Count - 1; i++)
                Assert.IsFalse(steps[i].IsConfirmOnly, $"bước {i} chỉ cần bấm nút");
        }

        [Test]
        public void AimAndLaunch_AreOneStep_DragThenReleaseIsEnough()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.IsFalse(System.Enum.GetNames(typeof(TutorialStepId)).Contains("Aim"), "Ngắm đã gộp vào Phóng");
            var launch = steps[(int)TutorialStepId.Launch];
            Assert.IsTrue(launch.gate.AllowsAimView);
            Assert.IsTrue(launch.gate.AllowsLaunch, "một lần kéo-thả phải phóng được ngay");
            Assert.IsTrue(launch.gate.hasPressArea);
            Assert.AreEqual(1, launch.requirements.Length, "chỉ một yêu cầu: đáp lên bục sáng");
            Assert.AreEqual(TutorialSignalKind.Landed, launch.requirements[0].kind);
            Assert.AreEqual(TutorialChunkLibrary.ZoneLaunch, launch.GoalZoneId);
            Assert.AreEqual(TutorialHintKind.Drag, launch.hintKind);
        }

        [Test]
        public void InformationalSteps_AreNotes_NoInputLock_NoAction()
        {
            var steps = TutorialSteps.CreateDefault();
            foreach (var id in new[] { TutorialStepId.Fruit, TutorialStepId.Combo })
            {
                var note = steps[(int)id];
                Assert.IsTrue(note.isNote, $"{id} phải là thẻ ghi chú");
                Assert.AreEqual(2.5f, note.noteSeconds, 0.001f);
                Assert.IsTrue(note.gate.allowAim && note.gate.allowLaunch && note.gate.allowDive && !note.gate.hasPressArea, $"{id} không được khoá input");
                Assert.IsFalse(note.IsConfirmOnly, $"{id} không có nút xác nhận");
                Assert.AreEqual(-1, note.GoalZoneId);
            }
            foreach (var id in new[] { TutorialStepId.Launch, TutorialStepId.Charges, TutorialStepId.WallBounce, TutorialStepId.Dive,
                         TutorialStepId.Stomp, TutorialStepId.Hazard, TutorialStepId.Buff, TutorialStepId.Portal })
                Assert.IsFalse(steps[(int)id].isNote, $"{id} đòi thao tác thật");
        }

        [Test]
        public void NoteSeconds_FollowBalance()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            balance.tutorialNoteSeconds = 4f;
            var steps = TutorialSteps.CreateDefault(balance);
            Assert.AreEqual(4f, steps[(int)TutorialStepId.Fruit].noteSeconds, 0.001f);
            Assert.AreEqual(4f, steps[(int)TutorialStepId.Combo].noteSeconds, 0.001f);
            Object.DestroyImmediate(balance);
        }

        [Test]
        public void Lessons_CoverStepsOneToTenExactlyOnce()
        {
            Assert.AreEqual(5, TutorialSteps.Lessons.Length);
            var next = (int)TutorialStepId.Launch;
            foreach (var lesson in TutorialSteps.Lessons)
            {
                Assert.AreEqual(next, lesson.FirstStep);
                Assert.GreaterOrEqual(lesson.LastStep, lesson.FirstStep);
                next = lesson.LastStep + 1;
            }
            Assert.AreEqual((int)TutorialStepId.Complete, next);
        }

        [Test]
        public void Gates_MatchTeachingOrder()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.IsFalse(steps[(int)TutorialStepId.Launch].gate.AllowsDive);
            Assert.IsFalse(steps[(int)TutorialStepId.Charges].gate.AllowsDive);
            Assert.IsTrue(steps[(int)TutorialStepId.Dive].gate.AllowsDive);
            Assert.IsFalse(steps[(int)TutorialStepId.Welcome].gate.allowAim);
        }

        [Test]
        public void RespawnZones_NeverAbovePreviousStepGoal()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.AreEqual(TutorialChunkLibrary.ZoneStart, steps[(int)TutorialStepId.Launch].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneLaunch, steps[(int)TutorialStepId.Charges].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneWall, steps[(int)TutorialStepId.Dive].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneDive, steps[(int)TutorialStepId.Fruit].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneCombo, steps[(int)TutorialStepId.Stomp].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneHazard, steps[(int)TutorialStepId.Portal].respawnZoneId);
        }

        [Test]
        public void AllReferencedKeys_HaveViAndEn()
        {
            var table = LoadTable();
            var keys = new List<string>
            {
                "tut.skip", "tut.skip_confirm", "tut.exit_lesson_confirm", "tut.start", "tut.continue",
                "tut.to_hub", "tut.to_tutorial_hub", "tut.hub.title", "tut.hub.subtitle",
                "tut.hub.play_all", "tut.stage_label", "tut.hint.pass_through", "tut.hint.enemy_side", "settings.replay_tutorial", "settings.music",
                "settings.sfx", "settings.language", "settings.lang_vi", "settings.lang_en"
            };
            foreach (var step in TutorialSteps.CreateDefault())
            {
                keys.Add(step.titleKey);
                keys.Add(step.bodyKey);
                if (!string.IsNullOrEmpty(step.hintKey)) keys.Add(step.hintKey);
            }
            foreach (var lesson in TutorialSteps.Lessons) { keys.Add(lesson.TitleKey); keys.Add(lesson.DescKey); }

            foreach (var key in keys)
                foreach (var lang in Langs)
                    Assert.IsTrue(table.TryGet(lang, key, out _), $"thiếu '{key}' ({lang})");
        }

        [Test]
        public void StepTexts_AreShort()
        {
            var table = LoadTable();
            foreach (var step in TutorialSteps.CreateDefault())
                foreach (var lang in Langs)
                {
                    table.TryGet(lang, step.bodyKey, out var body);
                    Assert.LessOrEqual(body.Length, 150, $"{step.bodyKey} ({lang}) quá dài cho 1–2 dòng");
                }
        }

        [Test]
        public void ComboStep_ExplainsFiveInARow()
        {
            var table = LoadTable();
            Assert.IsTrue(table.TryGet("vi", "tut.step.combo.body", out var vi));
            StringAssert.Contains("Liên tục 5 lần không chạm đất", vi);
        }

        [Test]
        public void TutorialStrings_UseOnlyFontCharacters()
        {
            var table = LoadTable();
            var chars = UiFontBuilder.VietnameseCharacters;
            var keys = new List<string>();
            foreach (var step in TutorialSteps.CreateDefault()) { keys.Add(step.titleKey); keys.Add(step.bodyKey); }
            keys.AddRange(new[] { "tut.skip_confirm", "tut.hint.pass_through", "tut.hint.enemy_side", "settings.language" });
            foreach (var key in keys)
                foreach (var lang in Langs)
                {
                    table.TryGet(lang, key, out var text);
                    foreach (var c in text)
                        Assert.IsTrue(chars.IndexOf(c) >= 0, $"'{c}' trong {key} ({lang}) không có trong font");
                }
        }
    }
}
