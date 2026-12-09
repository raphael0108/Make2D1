using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>
    /// Vẽ <see cref="RopeLink"/> bằng LineRenderer ~16 đoạn: chùng = võng xuống theo <see cref="RopeRules.SagDepth"/>, căng = thẳng và sáng/mảnh hơn.
    /// Sprite <c>COOP_Rope</c> là ảnh minh hoạ cả hai mèo + dây (không tile được) nên dây vẽ bằng gradient cam–tím lấy từ ảnh đó.
    /// Cập nhật ở <c>LateUpdate</c> (sau nội suy Rigidbody2D) nên không giật.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class RopeRenderer : MonoBehaviour
    {
        public const int Segments = 16;

        private static readonly Color Core = new Color(1f, 0.68f, 0.12f, 1f);
        private static readonly Color Edge = new Color(0.62f, 0.25f, 0.85f, 1f);
        private static readonly Color TautCore = new Color(1f, 0.92f, 0.55f, 1f);
        private const float SlackWidth = 0.14f;
        private const float TautWidth = 0.1f;

        private static readonly Gradient SlackGradient = MakeGradient(Core);
        private static readonly Gradient TautGradient = MakeGradient(TautCore);

        private RopeLink rope;
        private LineRenderer line;
        private readonly Vector3[] points = new Vector3[Segments + 1];

        public static RopeRenderer Attach(RopeLink rope)
        {
            var go = rope.gameObject;
            var line = go.AddComponent<LineRenderer>();
            var view = go.AddComponent<RopeRenderer>();
            view.rope = rope;
            view.Setup(line);
            return view;
        }

        private void Awake()
        {
            if (line == null) Setup(GetComponent<LineRenderer>());
        }

        private void Setup(LineRenderer l)
        {
            line = l;
            line.useWorldSpace = true;
            line.positionCount = Segments + 1;
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            line.sortingOrder = 9; // dưới player (10), trên nền
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) line.sharedMaterial = new Material(shader);
        }

        private static Gradient MakeGradient(Color core)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Edge, 0f), new GradientColorKey(core, 0.5f), new GradientColorKey(Edge, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        private void LateUpdate()
        {
            if (rope == null) { enabled = false; return; }
            line.enabled = rope.Active;
            if (!rope.Active) return;

            var pa = rope.AnchorA;
            var pb = rope.AnchorB;
            var taut = rope.Tension == RopeTension.Taut;
            var depth = taut ? 0f : RopeRules.SagDepth(rope.Distance, rope.SlackLength);
            for (var i = 0; i <= Segments; i++)
            {
                var t = i / (float)Segments;
                var p = Vector2.Lerp(pa, pb, t);
                p.y -= RopeRules.SagOffset(t, depth);
                points[i] = new Vector3(p.x, p.y, 0f);
            }
            line.SetPositions(points);
            line.widthMultiplier = taut ? TautWidth : SlackWidth;

            line.colorGradient = taut ? TautGradient : SlackGradient;
        }
    }
}
