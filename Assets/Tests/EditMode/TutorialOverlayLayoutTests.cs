using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Bố cục khung hướng dẫn (Phiên 4c) + việc lưu các trường tutorial* vào GameBalance.asset.</summary>
    public class TutorialOverlayLayoutTests
    {
        private static readonly Rect PanelRect = new Rect(0.04f, 0.14f, 0.92f, 0.12f);

        [Test]
        public void PanelHeight_ShrinksToContent_NoSpareSpace()
        {
            var oneLine = TutorialPanelPlacement.PanelHeight(55f, 43f, 0f, false);
            var twoLines = TutorialPanelPlacement.PanelHeight(55f, 86f, 0f, false);
            Assert.AreEqual(43f, twoLines - oneLine, 0.001f, "mỗi dòng mô tả thêm đúng chiều cao dòng đó");
            Assert.Less(twoLines, 230f, "thẻ 1–2 dòng thấp hơn nhiều so với khung cố định 300 cũ");
            Assert.AreEqual(TutorialPanelPlacement.PadTop + 55f + TutorialPanelPlacement.LineGap + 43f + TutorialPanelPlacement.PadBottom, oneLine, 0.001f);
        }

        [Test]
        public void PanelHeight_AddsHintAndConfirmOnlyWhenPresent()
        {
            var plain = TutorialPanelPlacement.PanelHeight(55f, 43f, 0f, false);
            Assert.AreEqual(plain + TutorialPanelPlacement.LineGap + 38f, TutorialPanelPlacement.PanelHeight(55f, 43f, 38f, false), 0.001f);
            Assert.AreEqual(plain + TutorialPanelPlacement.LineGap + TutorialPanelPlacement.ConfirmHeight, TutorialPanelPlacement.PanelHeight(55f, 43f, 0f, true), 0.001f);
        }

        [Test]
        public void SkipButton_FitsBesideTheTitle_AndInsideTheHeader()
        {
            Assert.Greater(TutorialPanelPlacement.TitleWidth(990f), 600f, "tiêu đề vẫn đủ rộng khi nhường chỗ cho Bỏ qua");
            Assert.GreaterOrEqual(TutorialPanelPlacement.HeaderHeight(0f) + TutorialPanelPlacement.PadTop,
                TutorialPanelPlacement.SkipHeight + TutorialPanelPlacement.SkipMargin * 0.5f, "nút Bỏ qua nằm trọn trong hàng đầu của thẻ");
        }

        [Test]
        public void Dims_WhenPlayerOrHighlightIsBehindPanel()
        {
            var behind = TutorialPanelPlacement.Around(PanelRect.center, new Vector2(0.12f, 0.07f));
            Assert.AreEqual(0.35f, TutorialPanelPlacement.TargetAlpha(false, PanelRect, behind, null, 0.35f));
            Assert.AreEqual(0.35f, TutorialPanelPlacement.TargetAlpha(false, PanelRect, null, new Rect(0.2f, 0.15f, 0.6f, 0.08f), 0.35f));
        }

        [Test]
        public void StaysOpaque_WhenNothingBehind_OrOnNoteAndConfirmSteps()
        {
            var far = TutorialPanelPlacement.Around(new Vector2(0.5f, 0.6f), new Vector2(0.12f, 0.07f));
            Assert.AreEqual(1f, TutorialPanelPlacement.TargetAlpha(false, PanelRect, far, null, 0.35f));
            Assert.AreEqual(1f, TutorialPanelPlacement.TargetAlpha(false, PanelRect, null, null, 0.35f));
            var behind = TutorialPanelPlacement.Around(PanelRect.center, new Vector2(0.12f, 0.07f));
            Assert.AreEqual(1f, TutorialPanelPlacement.TargetAlpha(true, PanelRect, behind, null, 0.35f));
        }

        [Test]
        public void GrazingTheEdge_DoesNotDim()
        {
            var graze = new Rect(0.5f, PanelRect.yMax - 0.002f, 0.05f, 0.05f);
            Assert.IsFalse(TutorialPanelPlacement.Blocks(PanelRect, graze, null));
        }

        // Canvas 1080 rộng, match 0.5 (xem GameUiBuilder): chiều cao canvas theo tỉ lệ màn; safe area ~ toàn màn (trừ tai thỏ ~ 0..100).
        private static float CanvasHeight(float aspectW, float aspectH)
        {
            var screenW = 1080f;
            var screenH = 1080f * aspectH / aspectW;
            var scale = Mathf.Pow(screenW / 1080f, 0.5f) * Mathf.Pow(screenH / 1920f, 0.5f);
            return screenH / scale;
        }

        [TestCase(9f, 16f)]
        [TestCase(9f, 19.5f)]
        [TestCase(9f, 20f)]
        [TestCase(3f, 4f)]
        public void Card_CenteredThenDocked_StaysBetweenLabelAndLaunchBox_OnEveryAspect(float w, float h)
        {
            var canvasH = CanvasHeight(w, h);
            var safeH = canvasH - 100f; // chừa tai thỏ
            var labelBottom = safeH - 214f; // nhãn "Hướng dẫn": đáy ở -214 so với đỉnh safe (GameUiBuilder)
            const float launchBoxTop = 30f + 110f;
            const float maxCard = 400f; // thẻ 2 dòng + dòng nhắc, chữ tiếng Anh dài
            var docked = TutorialPanelPlacement.DockedTopOffset(safeH, labelBottom);
            Assert.AreEqual(214f + TutorialPanelPlacement.GapBelowStageLabel, docked, 0.01f, "đỉnh thẻ ngay dưới nhãn");
            Assert.Less(docked + maxCard, safeH - launchBoxTop, "thẻ neo trên không chạm ô Lượt phóng/khu kéo phóng phía dưới");

            var welcomeH = TutorialPanelPlacement.PanelHeight(55f, 130f, 0f, true) * TutorialPanelPlacement.WelcomeScale;
            var centered = TutorialPanelPlacement.CenteredTopOffset(safeH, welcomeH);
            Assert.GreaterOrEqual(centered, docked, "thẻ Chào mừng ở giữa màn, thấp hơn vị trí neo → trượt LÊN");
            Assert.AreEqual(safeH * 0.5f, centered + welcomeH * 0.5f, 0.01f, "tâm thẻ Chào mừng đúng giữa màn");
            Assert.Less(centered + welcomeH, safeH, "thẻ Chào mừng nằm trọn trong màn");
        }

        [Test]
        public void SlideEase_StartsAtZero_EndsAtOne_AndIsMonotonic()
        {
            Assert.AreEqual(0f, TutorialPanelPlacement.SlideEase(0f));
            Assert.AreEqual(1f, TutorialPanelPlacement.SlideEase(1f));
            Assert.AreEqual(1f, TutorialPanelPlacement.SlideEase(3f));
            var prev = 0f;
            for (var t = 0.05f; t <= 1f; t += 0.05f)
            {
                var v = TutorialPanelPlacement.SlideEase(t);
                Assert.GreaterOrEqual(v, prev);
                prev = v;
            }
        }

        [Test]
        public void GameBalanceAsset_StoresEveryTutorialField()
        {
            var yaml = File.ReadAllText(GameBalance.AssetPath);
            var fields = typeof(GameBalance).GetFields().Select(f => f.Name).Where(n => n.StartsWith("tutorial")).ToList();
            Assert.IsNotEmpty(fields);
            var missing = fields.Where(n => !yaml.Contains($"\n  {n}:")).ToList();
            Assert.IsEmpty(missing,
                $"GameBalance.asset thiếu: {string.Join(", ", missing)} – chạy menu Poinpy/Build/Apply Tutorial Balance (hoặc -executeMethod Poinpy.Editor.Build.TutorialBalanceSync.ApplyBatch).");
        }
    }
}
