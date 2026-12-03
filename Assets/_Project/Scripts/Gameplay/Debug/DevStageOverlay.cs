using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>TẠM: chữ debug góc trái (điểm, combo, coin, lượt phóng) – HUD thật làm ở phiên 2.</summary>
    public class DevStageOverlay : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private StageSession session;
        [SerializeField] private PlayerLauncher launcher;
        [SerializeField] private int fontSize = 36;

        private GUIStyle style;

        private void OnGUI()
        {
            if (session == null || launcher == null || launcher.Charges == null) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { fontSize = fontSize, normal = { textColor = Color.white } };
            var line = fontSize * 1.3f;
            GUI.Label(new Rect(20, 20, 900, 60), $"Điểm {session.Score.DisplayScore}   (cao {session.Score.MaxHeight:0.0})", style);
            GUI.Label(new Rect(20, 20 + line, 900, 60), $"Combo {session.Combo.Count}  x{session.Combo.Multiplier:0.0#}", style);
            GUI.Label(new Rect(20, 20 + line * 2f, 900, 60), $"Coin {session.Coins}", style);
            GUI.Label(new Rect(20, 20 + line * 3f, 900, 60), $"Lượt phóng {launcher.Charges.Remaining}/{launcher.Charges.Max}", style);
        }
#endif
    }
}
