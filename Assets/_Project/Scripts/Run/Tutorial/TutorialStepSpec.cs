using System;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    public enum TutorialHintKind { None, Tap, Drag }

    public enum TutorialHighlight { None, HudCharges, HudCombo, WorldZone, ScreenArea, BuffCards, Portal }

    /// <summary>Dữ liệu một bước (thuần, không phụ thuộc scene). Tất cả yêu cầu phải đạt; <see cref="ordered"/> = phải đạt theo thứ tự.</summary>
    [Serializable]
    public class TutorialStepSpec
    {
        public TutorialStepId id;
        public string titleKey;
        public string bodyKey;
        public string hintKey;
        public InputGate gate;
        public TutorialHintKind hintKind;
        /// <summary>Hướng kéo mẫu (units, vector kéo = ngược hướng bay) cho gợi ý Drag và bot test. Điền ở Phiên 4b.</summary>
        public Vector2 demoDrag;
        public TutorialHighlight highlight;
        /// <summary>Zone đặt lại khi chết (-1 = điểm xuất phát bước).</summary>
        public int respawnZoneId = -1;
        public float minShowSeconds = 1f;
        public bool ordered;
        public TutorialRequirement[] requirements = Array.Empty<TutorialRequirement>();

        /// <summary>Chỉ cần bấm nút (Welcome/Complete).</summary>
        public bool IsConfirmOnly =>
            requirements != null && requirements.Length == 1 && requirements[0].kind == TutorialSignalKind.Confirm;
    }
}
