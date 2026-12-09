using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>
    /// Đóng khung camera Co-op (5d): bám giữa hai người theo trục dọc (<see cref="GameCameraRig"/> vẫn lo X cố định + chỉ-đi-lên + Cinemachine),
    /// zoom theo khoảng cách dọc (<see cref="CoopCameraMath"/>), làm mượt bằng thời gian thật (không phụ thuộc slow-mo/fps).
    /// Là "TargetGroup" tối giản: không dùng CinemachineTargetGroup vì X cố định và rig Solo đã giữ Confiner/Warp.
    /// </summary>
    public sealed class CoopCameraRig : ICameraFramingProvider
    {
        private const float ZoomSmoothing = 4f;

        private readonly PlayerRoster roster;
        private readonly GameBalance balance;
        private readonly RopeLink rope;
        private float smoothedSize;

        public CoopCameraRig(PlayerRoster roster, GameBalance balance, RopeLink rope)
        {
            this.roster = roster;
            this.balance = balance;
            this.rope = rope;
        }

        public float FocusY => CoopCameraMath.FocusY(Y(0), Y(1));

        /// <summary>Cỡ ortho mục tiêu (chưa làm mượt) – cho test/HUD debug.</summary>
        public float TargetSize(float aspect)
        {
            var effectiveRope = rope != null ? rope.MaxLength : balance.coopRopeMaxLength;
            return CoopCameraMath.OrthoSize(FocusY, Y(0), Y(1), balance.coopZoomPadding, balance.coopZoomMin, balance.coopZoomMax,
                effectiveRope, balance.levelWidth, balance.cameraWidthMargin, aspect);
        }

        public float OrthoSize(float aspect)
        {
            var target = TargetSize(aspect);
            // Phóng to (target nhỏ hơn) chậm, thu nhỏ (target lớn) ngay để không bao giờ mất người khỏi khung.
            smoothedSize = smoothedSize <= 0f || target > smoothedSize
                ? target
                : Mathf.Lerp(smoothedSize, target, 1f - Mathf.Exp(-ZoomSmoothing * Time.unscaledDeltaTime));
            return smoothedSize;
        }

        private float Y(int index) => roster.Players[Mathf.Min(index, roster.Count - 1)].Transform.position.y;
    }
}
