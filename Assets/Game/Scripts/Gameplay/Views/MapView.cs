using System.Collections.Generic;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Static terrain: checkerboard ground merged into one mesh per shade, plus rocks, spawn pads and the base.</summary>
    public sealed class MapView : MonoBehaviour
    {
        public void Build(GridMap map, GridSpace space, PlaceholderArt art)
        {
            var light = new List<CombineInstance>();
            var dark = new List<CombineInstance>();
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new GridCoord(x, y);
                    var center = space.ToWorld(cell);
                    var instance = new CombineInstance
                    {
                        mesh = MeshLibrary.Cube,
                        transform = Matrix4x4.TRS(center + new Vector3(0f, -0.05f, 0f), Quaternion.identity, new Vector3(0.98f, 0.1f, 0.98f)),
                    };
                    ((x + y) % 2 == 0 ? light : dark).Add(instance);

                    switch (map.Get(cell))
                    {
                        case CellType.Rock:
                            art.BuildRock(transform, cell, center);
                            break;
                    }
                }
            }

            foreach (var spawn in map.Spawns)
            {
                art.BuildSpawn(transform, space.ToWorld(spawn));
            }

            if (map.HasBase)
            {
                art.BuildBase(transform, space.ToWorld(map.Base));
            }

            AddGround("Ground A", light, art.Materials.Lit(new Color(0.36f, 0.43f, 0.27f)));
            AddGround("Ground B", dark, art.Materials.Lit(new Color(0.32f, 0.39f, 0.24f)));

            var frame = art.Materials.Lit(new Color(0.18f, 0.2f, 0.16f));
            var w = map.Width + 0.6f;
            var h = map.Height + 0.6f;
            art.Part(transform, MeshLibrary.Cube, frame, new Vector3(0f, -0.08f, 0f), new Vector3(w + 0.4f, 0.06f, h + 0.4f), Vector3.zero);
        }

        private void AddGround(string objectName, List<CombineInstance> parts, Material material)
        {
            var mesh = new Mesh { name = objectName };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
