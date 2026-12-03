using System.IO;
using Poinpy.Editor.Art;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>Hàm dựng uGUI dùng chung cho builder Game UI và Hub (canvas 1080×1920, TMP + LocalizedText).</summary>
    internal static class UiFactory
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        public const string RoundedSpritePath = "Assets/_Project/Art/UI/Rounded.png";

        public static readonly Color Card = new Color(0.20f, 0.13f, 0.38f, 1f);
        public static readonly Color Orange = new Color(1f, 0.58f, 0.12f);
        public static readonly Color Blue = new Color(0.22f, 0.58f, 0.98f);
        public static readonly Color Purple = new Color(0.55f, 0.34f, 0.95f);
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.45f);

        private static TMP_FontAsset font;

        public static TMP_FontAsset Font => font != null ? font : font = UiFontBuilder.LoadDefaultFont();

        /// <summary>Sprite bo góc trắng 9-slice, tô màu bằng Image.color (không dùng ảnh có chữ vẽ sẵn).</summary>
        public static Sprite Rounded()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
            if (existing != null) return existing;

            AnimationGenerator.EnsureFolder(Path.GetDirectoryName(RoundedSpritePath));
            const int size = 64;
            const float radius = 22f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                var dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                var alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            tex.Apply();
            File.WriteAllBytes(RoundedSpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(RoundedSpritePath, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(RoundedSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(24f, 24f, 24f, 24f);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
        }

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Đặt theo anchor + pivot cùng một điểm (0..1), vị trí và kích thước tuyệt đối.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static Image Panel(Transform parent, string name, Color color, bool rounded)
        {
            var rt = Rect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            if (rounded)
            {
                image.sprite = Rounded();
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        public static TMP_Text Text(Transform parent, string name, string key, int size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rt = Rect(parent, name);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) text.font = Font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            if (!string.IsNullOrEmpty(key)) rt.gameObject.AddComponent<LocalizedText>().Key = key;
            return text;
        }

        /// <summary>Nút bo góc tô màu + chữ localize; <paramref name="icon"/> (tuỳ chọn) đặt bên trái chữ.</summary>
        public static Button Button(Transform parent, string name, string key, Color color, Vector2 size, Sprite icon = null,
            bool labelRightOfIcon = false)
        {
            var image = Panel(parent, name, color, true);
            image.rectTransform.sizeDelta = size;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var label = Text(image.transform, "Label", key, Mathf.RoundToInt(size.y * 0.38f), Color.white);
            Stretch(label.rectTransform);
            label.enableAutoSizing = true; // chữ dài (vd. "Hồi sinh (Xem video)") tự co, không tràn nút
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = Mathf.RoundToInt(size.y * 0.2f);
            label.enableWordWrapping = false;
            label.margin = new Vector4(24f, 0f, 24f, 0f);
            if (icon != null)
            {
                var iconRt = Rect(image.transform, "Icon");
                var iconImage = iconRt.gameObject.AddComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                Place(iconRt, new Vector2(0f, 0.5f), new Vector2(size.y * 0.15f, 0f), Vector2.one * size.y * 0.7f);
                // Rect chữ vẫn full bề rộng, căn Center; lề đối xứng chừa chỗ cho icon nên tâm chữ trùng tâm nút (thẳng hàng với nút không icon).
                var inset = size.y * 0.9f;
                label.margin = new Vector4(inset, 0f, inset, 0f);
                if (labelRightOfIcon) // chữ dài: bắt đầu sau icon + 16px, lề phải nhỏ (không còn căn tâm nút)
                    label.margin = new Vector4(size.y * 0.15f + size.y * 0.7f + 16f, 0f, 24f, 0f);
            }
            return button;
        }

        /// <summary>
        /// Xếp <paramref name="children"/> (đã là con của <paramref name="card"/>, theo thứ tự) thành cột đều nhau
        /// bằng VerticalLayoutGroup và đặt chiều cao thẻ vừa nội dung. Mỗi con giữ kích thước riêng.
        /// </summary>
        public static void Stack(RectTransform card, float spacing, float paddingTop, float paddingBottom, params RectTransform[] children)
        {
            var group = card.gameObject.AddComponent<VerticalLayoutGroup>();
            group.childAlignment = TextAnchor.UpperCenter;
            group.childControlWidth = false;
            group.childControlHeight = false;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
            group.spacing = spacing;
            group.padding = new RectOffset(0, 0, Mathf.RoundToInt(paddingTop), Mathf.RoundToInt(paddingBottom));

            var height = paddingTop + paddingBottom + spacing * Mathf.Max(0, children.Length - 1);
            foreach (var child in children) height += child.sizeDelta.y;
            card.sizeDelta = new Vector2(card.sizeDelta.x, height);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        public static Sprite Role(System.Collections.Generic.IReadOnlyDictionary<string, string> roles, string role) =>
            SpriteRoles.RequireAt(roles, role);
    }
}
