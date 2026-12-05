using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Khung buff của skin: mỗi dòng từ <see cref="SkinLoadout.BuffLines"/>; không có buff → "Không có buff".</summary>
    public class SkinBuffPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] lines;
        [SerializeField] private TMP_Text noneLine;

        public int VisibleLines { get; private set; }

        public void Show(SkinLoadout loadout)
        {
            var buffs = loadout.BuffLines();
            VisibleLines = Mathf.Min(buffs.Count, lines.Length);
            for (var i = 0; i < lines.Length; i++)
            {
                var visible = i < buffs.Count;
                lines[i].gameObject.SetActive(visible);
                if (visible) lines[i].text = Localization.Format(buffs[i].LocalizationKey, buffs[i].Value);
            }
            if (noneLine != null)
            {
                noneLine.gameObject.SetActive(buffs.Count == 0);
                noneLine.text = Localization.Get("buff.skin.none");
            }
        }
    }
}
