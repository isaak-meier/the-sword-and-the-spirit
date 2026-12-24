using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    public static class Points { public static Vector3 ToWorld(this V v) => new Vector3(v.x, v.y, v.z); }

    static class Convert
    {
        public static Vector3 ToUnity(this V v) => new Vector3(v.x, v.y, v.z);

        public static Transform Piece(string name, Mesh mesh, Material material, Transform parent)
        {
            var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(parent, false);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            return piece.transform;
        }
    }
}
