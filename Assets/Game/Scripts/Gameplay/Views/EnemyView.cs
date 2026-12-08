using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Pooled visual for one enemy. State is pushed by <see cref="BattleView"/>; no Update() here.</summary>
    public sealed class EnemyView : MonoBehaviour
    {
        private static readonly Vector3 HpBarOffset = new Vector3(0f, 0.6f, 0.55f);

        private Transform _hpFill;
        private float _fillWidth;

        public int EnemyId { get; set; }

        public IronPerimeter.Core.EnemyKind Kind { get; set; }

        /// <summary>Keeps the health bar flat to the camera and just above the enemy on screen, whatever the enemy's heading.</summary>
        public void UpdateHpBar(Quaternion cameraFacing)
        {
            if (_hpFill != null)
            {
                var holder = _hpFill.parent;
                holder.rotation = cameraFacing;
                holder.position = transform.position + HpBarOffset;
            }
        }

        public void Bind(Transform hpFill)
        {
            _hpFill = hpFill;
            _fillWidth = hpFill.localScale.x;
        }

        public void ResetState()
        {
            SetHp(1f);
        }

        public void SetHp(float ratio)
        {
            if (_hpFill == null)
            {
                return;
            }

            ratio = Mathf.Clamp01(ratio);
            var holder = _hpFill.parent.gameObject;
            holder.SetActive(ratio < 0.999f);
            var scale = _hpFill.localScale;
            scale.x = Mathf.Max(0.001f, _fillWidth * ratio);
            _hpFill.localScale = scale;
            var pos = _hpFill.localPosition;
            pos.x = -(_fillWidth - scale.x) * 0.5f;
            _hpFill.localPosition = pos;
        }
    }
}
