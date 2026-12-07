using System;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Màn chọn 1/3 buff sau ải 1–3 (GDD §7): 3 thẻ to xếp dọc, chạm thẻ = chọn, không có nút bỏ qua.
    /// Game đã đóng băng bởi <see cref="RunDirector"/>; panel chỉ hiện thẻ và báo lựa chọn.
    /// </summary>
    public class BuffChoicePanel : MonoBehaviour
    {
        [Serializable]
        public class CardView
        {
            public Button button;
            public Image icon;
            public TMP_Text title;
            public TMP_Text description;
        }

        [SerializeField] private CardView[] cards;
        [Tooltip("Mọi buff có thể rút (RunDirector lọc theo chế độ + buff đã đủ).")]
        [SerializeField] private RoguelikeBuff[] pool;

        private readonly List<RoguelikeBuff> shown = new List<RoguelikeBuff>();
        private Action<RoguelikeBuff> onPicked;

        public IReadOnlyList<RoguelikeBuff> Pool => pool;
        /// <summary>Buff đang hiện trên các thẻ (theo thứ tự thẻ).</summary>
        public IReadOnlyList<RoguelikeBuff> Shown => shown;
        public int CardCount => cards.Length;

        private void OnEnable() => transform.SetAsLastSibling(); // luôn phủ lên HUD (đồng hồ, nhãn ải)

        private void Awake()
        {
            for (var i = 0; i < cards.Length; i++)
            {
                var index = i;
                cards[i].button.onClick.AddListener(() => Pick(index));
            }
        }

        public void Show(IReadOnlyList<RoguelikeBuff> choices, BuffRules rules, Action<RoguelikeBuff> picked)
        {
            onPicked = picked;
            shown.Clear();
            shown.AddRange(choices);
            for (var i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                var has = i < shown.Count;
                card.button.gameObject.SetActive(has);
                if (!has) continue;
                var buff = shown[i];
                card.icon.sprite = buff.icon;
                card.icon.enabled = buff.icon != null;
                card.title.text = Localization.Get(buff.nameKey);
                card.description.text = BuffText.Description(buff, rules);
            }
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            onPicked = null;
            gameObject.SetActive(false);
        }

        /// <summary>Chọn thẻ thứ <paramref name="index"/> (nút bấm hoặc test).</summary>
        public void Pick(int index)
        {
            var callback = onPicked;
            if (callback == null || index < 0 || index >= shown.Count) return;
            onPicked = null; // chống bấm đúp
            AudioManager.Play(SfxId.BuffPick);
            callback(shown[index]);
        }
    }
}
