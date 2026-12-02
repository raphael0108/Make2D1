using UnityEngine;

namespace Poinpy.Core.Debugging
{
    /// <summary>Nút chuyển scene tạm (chỉ Editor / development build) cho tới khi có UI Hub thật.</summary>
    public class DevSceneSwitcher : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            const float w = 160f, h = 48f, pad = 8f;
            var x = pad;
            foreach (var id in new[] { SceneId.Hub, SceneId.Game })
            {
                if (GUI.Button(new Rect(x, pad, w, h), $"[DEV] {id}"))
                    SceneLoader.Load(id);
                x += w + pad;
            }
        }
#endif
    }
}
