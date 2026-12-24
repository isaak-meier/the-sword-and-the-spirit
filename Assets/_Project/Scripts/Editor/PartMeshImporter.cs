using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace SwordAndSpirit.Editor
{
    /// <summary>Imports .partmesh files from Tools/ModelGenerator: a mesh with a sunlit and a shaded colour per vertex.</summary>
    [ScriptedImporter(1, "partmesh")]
    public class PartMeshImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            using var file = new BinaryReader(File.OpenRead(context.assetPath));
            if (file.ReadUInt32() != 0x314D5450) { context.LogImportError("Not a part mesh file"); return; } // "PTM1"
            int count = file.ReadInt32(), corners = file.ReadInt32();
            var positions = new Vector3[count]; var normals = new Vector3[count]; var lit = new Color32[count];
            var uv = new Vector2[count]; var shadeRG = new Vector2[count]; var shadeB = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
                normals[i] = new Vector3(file.ReadInt16(), file.ReadInt16(), file.ReadInt16()) / 32767f;
                lit[i] = new Color32(file.ReadByte(), file.ReadByte(), file.ReadByte(), 255);
                shadeRG[i] = new Vector2(file.ReadByte(), file.ReadByte()) / 255f;
                float blue = file.ReadByte() / 255f;
                uv[i] = new Vector2(file.ReadUInt16(), file.ReadUInt16()) / 65535f;
                shadeB[i] = new Vector2(blue, file.ReadByte() / 255f); // y = 1 where the painted face goes
            }
            var triangles = new int[corners];
            for (int i = 0; i < corners; i++) { triangles[i] = file.ReadInt32(); }

            var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(context.assetPath), indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = positions; mesh.normals = normals; mesh.colors32 = lit;
            mesh.SetUVs(0, uv); mesh.SetUVs(1, shadeRG); mesh.SetUVs(2, shadeB);
            mesh.triangles = triangles;
            mesh.RecalculateBounds(); mesh.Optimize();
            context.AddObjectToAsset("mesh", mesh);
            context.SetMainObject(mesh);
        }
    }
}
