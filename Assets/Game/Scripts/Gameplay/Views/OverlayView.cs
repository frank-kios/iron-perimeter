using System.Collections.Generic;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Transient placement aids: build ghost with validity marker, range rings and the enemy route line.</summary>
    public sealed class OverlayView : MonoBehaviour
    {
        private const int RingSegments = 48;

        private GridSpace _space;
        private PlaceholderArt _art;
        private GameCatalog _catalog;
        private readonly GameObject[] _ghosts = new GameObject[4];
        private Transform _marker;
        private Material _validMat;
        private Material _invalidMat;
        private MeshRenderer _markerRenderer;
        private LineRenderer _route;
        private LineRenderer _outerRing;
        private LineRenderer _innerRing;
        private GameObject _activeGhost;

        public void Build(GridSpace space, PlaceholderArt art, GameCatalog catalog)
        {
            _space = space;
            _art = art;
            _catalog = catalog;
            _validMat = art.Materials.Unlit(new Color(0.2f, 0.9f, 0.35f));
            _invalidMat = art.Materials.Unlit(new Color(0.95f, 0.2f, 0.2f));
            _marker = art.Part(transform, MeshLibrary.Cube, _validMat, Vector3.zero, new Vector3(0.92f, 0.04f, 0.92f), Vector3.zero);
            _markerRenderer = _marker.GetComponent<MeshRenderer>();
            _marker.gameObject.SetActive(false);

            _route = CreateLine("Route", art.Materials.Unlit(new Color(1f, 0.85f, 0.2f)), 0.1f, false);
            _outerRing = CreateLine("Range", art.Materials.Unlit(new Color(0.9f, 0.95f, 1f)), 0.05f, true);
            _innerRing = CreateLine("Min Range", art.Materials.Unlit(new Color(1f, 0.45f, 0.35f)), 0.05f, true);
        }

        public void ShowGhost(TowerKind kind, GridCoord cell, bool valid)
        {
            var ghost = _ghosts[(int)kind];
            if (ghost == null)
            {
                var data = _catalog.Tower(kind);
                ghost = _art.CreateTower(kind, data != null ? data.color : Color.gray, out _);
                ghost.transform.SetParent(transform, false);
                _ghosts[(int)kind] = ghost;
            }

            if (_activeGhost != null && _activeGhost != ghost)
            {
                _activeGhost.SetActive(false);
            }

            _activeGhost = ghost;
            ghost.transform.position = _space.ToWorld(cell);
            ghost.SetActive(true);
            _marker.position = _space.ToWorld(cell, 0.03f);
            _markerRenderer.sharedMaterial = valid ? _validMat : _invalidMat;
            _marker.gameObject.SetActive(true);
        }

        public void HideGhost()
        {
            if (_activeGhost != null)
            {
                _activeGhost.SetActive(false);
                _activeGhost = null;
            }

            _marker.gameObject.SetActive(false);
        }

        public void ShowRange(GridCoord cell, float range, float minRange)
        {
            var center = _space.ToWorld(cell, 0.06f);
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

        public void ShowRoute(List<GridCoord> cells)
        {
            if (cells == null || cells.Count < 2)
            {
                _route.enabled = false;
                return;
            }

            _route.positionCount = cells.Count;
            for (var i = 0; i < cells.Count; i++)
            {
                _route.SetPosition(i, _space.ToWorld(cells[i], 0.07f));
            }

            _route.enabled = true;
        }

        public void HideRoute() => _route.enabled = false;

        private LineRenderer CreateLine(string lineName, Material material, float width, bool loop)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.loop = loop;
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
