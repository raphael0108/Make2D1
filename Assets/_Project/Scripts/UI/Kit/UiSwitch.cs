using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Công tắc Bật/Tắt: nền đổi sprite On/Off theo <see cref="UiSkin"/>, núm tròn trượt trái/phải.</summary>
    public class UiSwitch : MonoBehaviour, IPointerClickHandler
    {
        public const float KnobMargin = 6f;

        [SerializeField] private Image track;
        [SerializeField] private RectTransform knob;
        [SerializeField] private bool isOn;

        public event Action<bool> Changed;

        public bool IsOn => isOn;

        public void Bind(Image trackImage, RectTransform knobRect)
        {
            track = trackImage;
            knob = knobRect;
        }

        private void Awake() => Refresh();

        public void SetIsOn(bool value, bool notify = true)
        {
            if (isOn == value)
            {
                Refresh();
                return;
            }
            isOn = value;
            Refresh();
            if (notify) Changed?.Invoke(isOn);
        }

        public void OnPointerClick(PointerEventData eventData) => SetIsOn(!isOn);

        public void Refresh()
        {
            if (track == null || knob == null) return;
            var skin = UiSkin.Current;
            if (skin != null)
            {
                var sprite = skin.Get(isOn ? UiSkinSlot.SwitchOn : UiSkinSlot.SwitchOff);
                if (sprite != null) track.sprite = sprite;
            }
            var width = ((RectTransform)track.transform).rect.width;
            if (width <= 0f) width = ((RectTransform)track.transform).sizeDelta.x;
            var x = isOn ? width - knob.rect.width - KnobMargin : KnobMargin;
            knob.anchoredPosition = new Vector2(x, 0f);
        }
    }
}
