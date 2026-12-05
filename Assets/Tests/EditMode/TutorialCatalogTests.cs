using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Dữ liệu 13 bước + 5 bài + chuỗi vi/en (PHASE4_PLAN §4, §6).</summary>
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
        public void ThirteenSteps_InOrder_WithRules()
        {
            var steps = TutorialSteps.CreateDefault();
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
        public void Lessons_CoverStepsOneToElevenExactlyOnce()
        {
            Assert.AreEqual(5, TutorialSteps.Lessons.Length);
            var next = (int)TutorialStepId.Aim;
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
            var aim = steps[(int)TutorialStepId.Aim].gate;
            Assert.IsTrue(aim.AllowsAimView);
            Assert.IsFalse(aim.AllowsLaunch, "bước Ngắm không cho phóng");
            Assert.IsTrue(aim.hasPressArea);
            Assert.IsTrue(steps[(int)TutorialStepId.Launch].gate.AllowsLaunch);
            Assert.IsFalse(steps[(int)TutorialStepId.Launch].gate.AllowsDive);
            Assert.IsTrue(steps[(int)TutorialStepId.Dive].gate.AllowsDive);
            Assert.IsFalse(steps[(int)TutorialStepId.Welcome].gate.allowAim);
        }

        [Test]
        public void BalanceValues_FeedFruitAndComboRules()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            balance.tutorialFruitsRequired = 4;
            balance.tutorialComboRequired = 3;
            var steps = TutorialSteps.CreateDefault(balance);
            Assert.AreEqual(4, steps[(int)TutorialStepId.Fruit].requirements[0].count);
            Assert.AreEqual(3, steps[(int)TutorialStepId.Combo].requirements[0].minValue);
            Object.DestroyImmediate(balance);
        }

        [Test]
        public void AllReferencedKeys_HaveViAndEn()
        {
            var table = LoadTable();
            var keys = new List<string>
            {
                "tut.skip", "tut.skip_confirm", "tut.exit_lesson_confirm", "tut.start", "tut.continue",
                "tut.to_hub", "tut.to_tutorial_hub", "tut.placeholder", "tut.placeholder_done", "tut.hub.title", "tut.hub.subtitle",
                "tut.hub.play_all", "tut.hint.pass_through", "tut.hint.enemy_side", "settings.replay_tutorial", "settings.music",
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
