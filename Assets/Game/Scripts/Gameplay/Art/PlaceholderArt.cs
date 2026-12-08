using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Procedural low-poly placeholder models composed from primitive meshes with shared flat-colour materials.
    /// Models face local +Z. All numbers are in grid cells. No third-party assets.
    /// </summary>
    public sealed class PlaceholderArt
    {
        public const float TowerTopHeight = 1.0f;

        private readonly MaterialLibrary _materials;
        private readonly Color _dark = new Color(0.12f, 0.12f, 0.12f);
        private readonly Color _concrete = new Color(0.55f, 0.55f, 0.5f);

        public PlaceholderArt(MaterialLibrary materials)
        {
            _materials = materials;
        }

        public MaterialLibrary Materials => _materials;

        public Transform Part(Transform parent, Mesh mesh, Material material, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        public GameObject CreateEnemy(EnemyKind kind, Color color, out Transform hpBar)
        {
            var root = new GameObject("Enemy " + kind);
            var body = _materials.Lit(color);
            var darkMat = _materials.Lit(_dark);
            switch (kind)
            {
                case EnemyKind.Infantry:
                    Part(root.transform, MeshLibrary.Capsule, body, new Vector3(0f, 0.3f, 0f), new Vector3(0.24f, 0.3f, 0.24f), Vector3.zero);
                    Part(root.transform, MeshLibrary.Sphere, _materials.Lit(new Color(0.85f, 0.7f, 0.55f)), new Vector3(0f, 0.68f, 0f), new Vector3(0.2f, 0.2f, 0.2f), Vector3.zero);
                    Part(root.transform, MeshLibrary.Cube, darkMat, new Vector3(0.1f, 0.35f, 0.14f), new Vector3(0.05f, 0.05f, 0.34f), Vector3.zero);
                    break;
                case EnemyKind.Jeep:
                    Part(root.transform, MeshLibrary.Cube, body, new Vector3(0f, 0.28f, 0f), new Vector3(0.5f, 0.2f, 0.85f), Vector3.zero);
                    Part(root.transform, MeshLibrary.Cube, _materials.Lit(color * 0.8f), new Vector3(0f, 0.46f, -0.12f), new Vector3(0.4f, 0.18f, 0.36f), Vector3.zero);
                    for (var i = 0; i < 4; i++)
                    {
                        var x = i % 2 == 0 ? -0.27f : 0.27f;
                        var z = i < 2 ? -0.28f : 0.28f;
                        Part(root.transform, MeshLibrary.Cylinder, darkMat, new Vector3(x, 0.14f, z), new Vector3(0.28f, 0.05f, 0.28f), new Vector3(0f, 0f, 90f));
                    }

                    break;
                default:
                    Part(root.transform, MeshLibrary.Cube, body, new Vector3(0f, 0.34f, 0f), new Vector3(0.6f, 0.3f, 1.0f), Vector3.zero);
                    Part(root.transform, MeshLibrary.Cube, darkMat, new Vector3(-0.36f, 0.2f, 0f), new Vector3(0.14f, 0.26f, 1.08f), Vector3.zero);
                    Part(root.transform, MeshLibrary.Cube, darkMat, new Vector3(0.36f, 0.2f, 0f), new Vector3(0.14f, 0.26f, 1.08f), Vector3.zero);
                    Part(root.transform, MeshLibrary.Cylinder, _materials.Lit(color * 0.85f), new Vector3(0f, 0.58f, -0.05f), new Vector3(0.38f, 0.07f, 0.38f), Vector3.zero);
                    Part(root.transform, MeshLibrary.Cube, darkMat, new Vector3(0f, 0.6f, 0.3f), new Vector3(0.07f, 0.07f, 0.45f), Vector3.zero);
                    break;
            }

            hpBar = CreateHpBar(root.transform, kind == EnemyKind.Apc ? 0.95f : 0.85f);
            root.AddComponent<EnemyView>().Bind(hpBar);
            return root;
        }

        private Transform CreateHpBar(Transform parent, float height)
        {
            var holder = new GameObject("HpBar").transform;
            holder.SetParent(parent, false);
            holder.localPosition = new Vector3(0f, height, 0f);
            Part(holder, MeshLibrary.Cube, _materials.Unlit(new Color(0.1f, 0.1f, 0.1f)), Vector3.zero, new Vector3(0.62f, 0.09f, 0.02f), Vector3.zero);
            var fill = Part(holder, MeshLibrary.Cube, _materials.Unlit(new Color(0.25f, 0.85f, 0.3f)), new Vector3(0f, 0f, -0.012f), new Vector3(0.58f, 0.06f, 0.02f), Vector3.zero);
            holder.gameObject.SetActive(false);
            return fill;
        }

        /// <summary>Tower model. <paramref name="turret"/> is the part that rotates towards targets.</summary>
        public GameObject CreateTower(TowerKind kind, Color color, out Transform turret)
        {
            var root = new GameObject("Tower " + kind);
            var body = _materials.Lit(color);
            var concrete = _materials.Lit(_concrete);
            var darkMat = _materials.Lit(_dark);
            turret = null;
            switch (kind)
            {
                case TowerKind.MachineGun:
                default:
                    Part(root.transform, MeshLibrary.Cylinder, concrete, new Vector3(0f, 0.1f, 0f), new Vector3(0.74f, 0.1f, 0.74f), Vector3.zero);
                    turret = Part(root.transform, MeshLibrary.Cube, body, new Vector3(0f, 0.38f, 0f), new Vector3(0.34f, 0.24f, 0.34f), Vector3.zero);
                    Part(turret, MeshLibrary.Cube, darkMat, new Vector3(0f, 0.1f, 1.1f), new Vector3(0.22f, 0.22f, 1.6f), Vector3.zero);
                    break;
                case TowerKind.Sniper:
                    Part(root.transform, MeshLibrary.Cylinder, concrete, new Vector3(0f, 0.1f, 0f), new Vector3(0.74f, 0.1f, 0.74f), Vector3.zero);
                    Part(root.transform, MeshLibrary.Cube, concrete, new Vector3(0f, 0.45f, 0f), new Vector3(0.26f, 0.5f, 0.26f), Vector3.zero);
                    turret = Part(root.transform, MeshLibrary.Cube, body, new Vector3(0f, 0.85f, 0f), new Vector3(0.24f, 0.18f, 0.34f), Vector3.zero);
                    Part(turret, MeshLibrary.Cube, darkMat, new Vector3(0f, 0f, 1.4f), new Vector3(0.14f, 0.14f, 2.2f), Vector3.zero);
                    break;
                case TowerKind.Mortar:
                    Part(root.transform, MeshLibrary.Cylinder, concrete, new Vector3(0f, 0.1f, 0f), new Vector3(0.84f, 0.1f, 0.84f), Vector3.zero);
                    turret = Part(root.transform, MeshLibrary.Cylinder, body, new Vector3(0f, 0.42f, 0f), new Vector3(0.34f, 0.28f, 0.34f), new Vector3(35f, 0f, 0f));
                    Part(root.transform, MeshLibrary.Cube, darkMat, new Vector3(0f, 0.26f, -0.18f), new Vector3(0.5f, 0.1f, 0.3f), Vector3.zero);
                    break;
            }

            return root;
        }

        /// <summary>Three small markers on the tower base; the first <c>level</c> of them are lit.</summary>
        public Transform[] AddLevelPips(Transform root)
        {
            var pips = new Transform[3];
            var gold = _materials.Unlit(new Color(1f, 0.8f, 0.2f));
            for (var i = 0; i < pips.Length; i++)
            {
                pips[i] = Part(root, MeshLibrary.Cube, gold, new Vector3((i - 1) * 0.2f, 0.26f, -0.42f), new Vector3(0.12f, 0.08f, 0.08f), Vector3.zero);
                pips[i].gameObject.SetActive(false);
            }

            return pips;
        }

        /// <summary>Concrete pad that marks a build slot.</summary>
        public Transform BuildSlotPad(Transform parent, Vector3 center)
        {
            var pad = new GameObject("Slot Pad").transform;
            pad.SetParent(parent, false);
            pad.position = center;
            Part(pad, MeshLibrary.Cylinder, _materials.Lit(new Color(0.46f, 0.47f, 0.43f)), new Vector3(0f, 0.025f, 0f), new Vector3(0.92f, 0.025f, 0.92f), Vector3.zero);
            Part(pad, MeshLibrary.Cylinder, _materials.Lit(new Color(0.3f, 0.32f, 0.3f)), new Vector3(0f, 0.055f, 0f), new Vector3(0.74f, 0.012f, 0.74f), Vector3.zero);
            Part(pad, MeshLibrary.Cube, _materials.Unlit(new Color(0.95f, 0.85f, 0.3f)), new Vector3(0f, 0.065f, 0f), new Vector3(0.36f, 0.01f, 0.07f), Vector3.zero);
            Part(pad, MeshLibrary.Cube, _materials.Unlit(new Color(0.95f, 0.85f, 0.3f)), new Vector3(0f, 0.065f, 0f), new Vector3(0.07f, 0.01f, 0.36f), Vector3.zero);
            return pad;
        }

        public void BuildRock(Transform parent, int seed, Vector3 center, float scale)
        {
            var yaw = (seed & 0xFF) / 255f * 90f;
            var rock = _materials.Lit(new Color(0.38f, 0.38f, 0.36f));
            Part(parent, MeshLibrary.Cube, rock, center + new Vector3(0f, 0.28f * scale, 0f), new Vector3(0.78f, 0.56f, 0.78f) * scale, new Vector3(0f, yaw, 0f));
            Part(parent, MeshLibrary.Sphere, _materials.Lit(new Color(0.46f, 0.46f, 0.43f)), center + new Vector3(0.1f, 0.5f, -0.05f) * scale, new Vector3(0.5f, 0.4f, 0.5f) * scale, Vector3.zero);
        }

        public void BuildSpawn(Transform parent, Vector3 center, float yaw)
        {
            var root = new GameObject("Spawn").transform;
            root.SetParent(parent, false);
            root.position = center;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            Part(root, MeshLibrary.Cylinder, _materials.Lit(new Color(0.75f, 0.2f, 0.18f)), new Vector3(0f, 0.04f, 0f), new Vector3(1.0f, 0.02f, 1.0f), Vector3.zero);
            Part(root, MeshLibrary.Cube, _materials.Lit(new Color(0.3f, 0.3f, 0.3f)), new Vector3(0f, 0.2f, -0.46f), new Vector3(1.0f, 0.34f, 0.12f), Vector3.zero);
        }

        public void BuildBase(Transform parent, Vector3 center, float yaw)
        {
            var root = new GameObject("Base").transform;
            root.SetParent(parent, false);
            root.position = center;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            Part(root, MeshLibrary.Cylinder, _materials.Lit(new Color(0.2f, 0.45f, 0.75f)), new Vector3(0f, 0.04f, 0f), new Vector3(1.05f, 0.02f, 1.05f), Vector3.zero);
            Part(root, MeshLibrary.Cube, _materials.Lit(new Color(0.35f, 0.4f, 0.35f)), new Vector3(0f, 0.27f, 0.2f), new Vector3(0.7f, 0.5f, 0.45f), Vector3.zero);
            Part(root, MeshLibrary.Cylinder, _materials.Lit(_concrete), new Vector3(0.38f, 0.52f, 0.35f), new Vector3(0.05f, 0.5f, 0.05f), Vector3.zero);
            Part(root, MeshLibrary.Cube, _materials.Lit(new Color(0.9f, 0.9f, 0.9f)), new Vector3(0.38f, 0.94f, 0.35f), new Vector3(0.02f, 0.18f, 0.3f), Vector3.zero);
        }
    }
}
