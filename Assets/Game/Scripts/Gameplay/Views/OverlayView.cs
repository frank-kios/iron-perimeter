using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Transient selection aids: highlight ring around the selected slot and the range rings of a tower.</summary>
    public sealed class OverlayView : MonoBehaviour
    {
        private const int RingSegments = 48;

        private GridSpace _space;
        private LineRenderer _selection;
        private LineRenderer _outerRing;
        private LineRenderer _innerRing;

        public void Build(GridSpace space, PlaceholderArt art)
        {
            _space = space;
            _selection = CreateLine("Selection", art.Materials.Unlit(new Color(1f, 0.9f, 0.3f)), 0.08f);
            _outerRing = CreateLine("Range", art.Materials.Unlit(new Color(0.9f, 0.95f, 1f)), 0.05f);
            _innerRing = CreateLine("Min Range", art.Materials.Unlit(new Color(1f, 0.45f, 0.35f)), 0.05f);
        }

        public void ShowSelection(float x, float y)
        {
            DrawRing(_selection, _space.ToWorld(x, y, 0.09f), 0.58f);
        }

        public void HideSelection() => _selection.enabled = false;

        public void ShowRange(float x, float y, float range, float minRange)
        {
            var center = _space.ToWorld(x, y, 0.06f);
            DrawRing(_outerRing, center, range);
            if (minRange > 0f)
            {
                DrawRing(_innerRing, center, minRange);
            }
            else
            {
                _innerRing.enabled = false;
            }
        }

        public void HideRange()
        {
            _outerRing.enabled = false;
            _innerRing.enabled = false;
        }

        private LineRenderer CreateLine(string lineName, Material material, float width)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.loop = true;
            line.startWidth = width;
            line.endWidth = width;
            line.numCornerVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.View;
            line.enabled = false;
            return line;
        }

        private static void DrawRing(LineRenderer ring, Vector3 center, float radius)
        {
            ring.positionCount = RingSegments;
            for (var i = 0; i < RingSegments; i++)
            {
                var a = i / (float)RingSegments * Mathf.PI * 2f;
                ring.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }

            ring.enabled = true;
        }
    }
}
