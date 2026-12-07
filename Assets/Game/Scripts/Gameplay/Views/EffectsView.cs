using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Allocation-free, pre-pooled combat effects: tracers, mortar shells and impact bursts.</summary>
    public sealed class EffectsView : MonoBehaviour
    {
        private struct Tracer
        {
            public LineRenderer Line;
            public float Remaining;
        }

        private struct Shell
        {
            public Transform Body;
            public Vector3 From;
            public Vector3 To;
            public float Duration;
            public float Elapsed;
            public bool Active;
        }

        private struct Burst
        {
            public Transform Body;
            public float Remaining;
            public float Duration;
            public float Radius;
        }

        private Tracer[] _tracers;
        private Shell[] _shells;
        private Burst[] _bursts;
        private int _nextTracer;
        private int _nextShell;
        private int _nextBurst;

        public void Build(PlaceholderArt art)
        {
            var tracerMat = art.Materials.Unlit(new Color(1f, 0.9f, 0.45f));
            _tracers = new Tracer[24];
            for (var i = 0; i < _tracers.Length; i++)
            {
                var go = new GameObject("Tracer");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.sharedMaterial = tracerMat;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;
                _tracers[i].Line = line;
            }

            var shellMat = art.Materials.Lit(new Color(0.15f, 0.15f, 0.15f));
            _shells = new Shell[8];
            for (var i = 0; i < _shells.Length; i++)
            {
                _shells[i].Body = art.Part(transform, MeshLibrary.Sphere, shellMat, Vector3.zero, Vector3.one * 0.16f, Vector3.zero);
                _shells[i].Body.gameObject.SetActive(false);
            }

            var burstMat = art.Materials.Unlit(new Color(1f, 0.55f, 0.15f));
            _bursts = new Burst[16];
            for (var i = 0; i < _bursts.Length; i++)
            {
                _bursts[i].Body = art.Part(transform, MeshLibrary.Sphere, burstMat, Vector3.zero, Vector3.one, Vector3.zero);
                _bursts[i].Body.gameObject.SetActive(false);
            }
        }

        public void SpawnTracer(Vector3 from, Vector3 to, float width, float lifetime)
        {
            ref var t = ref _tracers[_nextTracer];
            _nextTracer = (_nextTracer + 1) % _tracers.Length;
            t.Line.startWidth = width;
            t.Line.endWidth = width * 0.4f;
            t.Line.SetPosition(0, from);
            t.Line.SetPosition(1, to);
            t.Line.enabled = true;
            t.Remaining = lifetime;
        }

        public void SpawnShell(Vector3 from, Vector3 to, float duration)
        {
            ref var s = ref _shells[_nextShell];
            _nextShell = (_nextShell + 1) % _shells.Length;
            s.From = from;
            s.To = to;
            s.Duration = Mathf.Max(0.05f, duration);
            s.Elapsed = 0f;
            s.Active = true;
            s.Body.position = from;
            s.Body.gameObject.SetActive(true);
        }

        public void SpawnBurst(Vector3 position, float radius, float duration)
        {
            ref var b = ref _bursts[_nextBurst];
            _nextBurst = (_nextBurst + 1) % _bursts.Length;
            b.Body.position = position;
            b.Radius = radius;
            b.Duration = duration;
            b.Remaining = duration;
            b.Body.localScale = Vector3.one * 0.1f;
            b.Body.gameObject.SetActive(true);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            for (var i = 0; i < _tracers.Length; i++)
            {
                if (_tracers[i].Remaining <= 0f)
                {
                    continue;
                }

                _tracers[i].Remaining -= dt;
                if (_tracers[i].Remaining <= 0f)
                {
                    _tracers[i].Line.enabled = false;
                }
            }

            for (var i = 0; i < _shells.Length; i++)
            {
                if (!_shells[i].Active)
                {
                    continue;
                }

                _shells[i].Elapsed += dt;
                var t = Mathf.Clamp01(_shells[i].Elapsed / _shells[i].Duration);
                var pos = Vector3.Lerp(_shells[i].From, _shells[i].To, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * 2.2f;
                _shells[i].Body.position = pos;
                if (t >= 1f)
                {
                    _shells[i].Active = false;
                    _shells[i].Body.gameObject.SetActive(false);
                }
            }

            for (var i = 0; i < _bursts.Length; i++)
            {
                if (_bursts[i].Remaining <= 0f)
                {
                    continue;
                }

                _bursts[i].Remaining -= dt;
                if (_bursts[i].Remaining <= 0f)
                {
                    _bursts[i].Body.gameObject.SetActive(false);
                    continue;
                }

                var k = 1f - _bursts[i].Remaining / _bursts[i].Duration;
                _bursts[i].Body.localScale = Vector3.one * (_bursts[i].Radius * 2f * Mathf.Sqrt(k));
            }
        }
    }
}
