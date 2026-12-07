using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Built-in primitive meshes, fetched once. Colliders are never created for visuals.</summary>
    public static class MeshLibrary
    {
        private static Mesh _cube;
        private static Mesh _cylinder;
        private static Mesh _sphere;
        private static Mesh _capsule;

        public static Mesh Cube => _cube != null ? _cube : _cube = Fetch(PrimitiveType.Cube);

        public static Mesh Cylinder => _cylinder != null ? _cylinder : _cylinder = Fetch(PrimitiveType.Cylinder);

        public static Mesh Sphere => _sphere != null ? _sphere : _sphere = Fetch(PrimitiveType.Sphere);

        public static Mesh Capsule => _capsule != null ? _capsule : _capsule = Fetch(PrimitiveType.Capsule);

        private static Mesh Fetch(PrimitiveType type)
        {
            var temp = GameObject.CreatePrimitive(type);
            var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying)
            {
                Object.Destroy(temp);
            }
            else
            {
                Object.DestroyImmediate(temp);
            }

            return mesh;
        }
    }
}
