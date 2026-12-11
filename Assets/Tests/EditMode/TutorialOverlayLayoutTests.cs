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
