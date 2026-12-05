using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Ô skin dùng chung cho Tủ đồ và Shop: RarityFrame + pose + tên + độ hiếm, rồi tuỳ màn: giá (Shop), nhãn trạng thái, khoá.
    /// Cấu trúc do builder dựng; script chỉ đổi nội dung và bật/tắt các khối.
    /// </summary>
    public class SkinCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private RarityFrame frame;
        [SerializeField] private Image pose;
        [SerializeField] private Image dim;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject selection;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private GameObject priceRoot;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private GameObject statusRoot;
        [SerializeField] private Image statusBackground;
        [SerializeField] private TMP_Text statusText;

        private static readonly Color PriceOk = Color.white;
        private static readonly Color PriceShort = new Color(1f, 0.35f, 0.35f, 1f);

        public SkinDefinition Skin { get; private set; }
        public UnityEvent OnClick => button.onClick;
        public bool IsLocked => lockIcon != null && lockIcon.activeSelf;
        public bool IsDimmed => dim != null && dim.gameObject.activeSelf;
        public bool PriceVisible => priceRoot != null && priceRoot.activeSelf;
        public string PriceLabel => priceText != null ? priceText.text : string.Empty;
        public Color PriceColor => priceText != null ? priceText.color : Color.clear;
        public bool StatusVisible => statusRoot != null && statusRoot.activeSelf;
        public string StatusLabel => statusText != null ? statusText.text : string.Empty;
        public bool IsSelected => selection != null && selection.activeSelf;

        /// <summary>Nội dung cố định theo skin; trạng thái (khoá/giá/nhãn) đặt riêng bằng các hàm Set…</summary>
        public void Bind(SkinDefinition skin, RarityStyle style)
        {
            Skin = skin;
            if (skin == null) return;
            pose.sprite = skin.poseSprite;
            pose.enabled = skin.poseSprite != null;
            nameText.text = Localization.Get(skin.nameKey);
            if (style != null)
            {
                rarityText.text = Localization.Get(style.nameKey);
                rarityText.color = style.frameColor;
                frame.Apply(style);
            }
        }

        /// <summary>Chưa sở hữu ở Tủ đồ: pose tối + khoá.</summary>
        public void SetLocked(bool locked)
        {
            dim.gameObject.SetActive(locked);
            lockIcon.SetActive(locked);
        }

        /// <summary>Làm mờ nhẹ (Shop: đã sở hữu), không khoá.</summary>
        public void SetOwnedDim(bool owned)
        {
            dim.gameObject.SetActive(owned);
            lockIcon.SetActive(false);
        }

        public void SetSelected(bool selected) => selection.SetActive(selected);

        public void SetPrice(int price, bool affordable)
        {
            priceRoot.SetActive(true);
            priceText.text = CoinFormat.Short(price);
            priceText.color = affordable ? PriceOk : PriceShort;
        }

        public void HidePrice() => priceRoot.SetActive(false);

        public void SetStatus(string text, Color background)
        {
            statusRoot.SetActive(true);
            statusText.text = text;
            statusBackground.color = background;
        }

        public void HideStatus() => statusRoot.SetActive(false);
    }
}
