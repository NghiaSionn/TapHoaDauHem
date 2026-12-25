using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Reads the clay models that Blender wrote (Assets/TapHoa/Art/Source~/models.py) into mesh assets. A mesh that is
    /// already there keeps its file and its links, only its shape changes, so the scene follows by itself. A picture
    /// paint_x.png belongs to one model only and gets a material of its own, paint_x.mat.
    /// </summary>
    /// <example><code>ClayImporter.Import("C:/temp/clay");</code></example>
    public static class ClayImporter
    {
        /// <summary>The meshes and textures go here.</summary>
        public const string Folder = "Assets/TapHoa/Art/Clay";

        /// <summary>Asks for the folder with the files of Blender and reads them.</summary>
        [MenuItem("TapHoa/Nhập model đất sét")]
        public static void ImportFromMenu()
        {
            string source = EditorUtility.OpenFolderPanel("Thư mục Blender đã ghi", "", "");
            if (source.Length > 0) Debug.Log("Đã nhập " + Import(source) + " model.");
        }

        /// <summary>Reads clay_models.json and the textures from this folder. Returns the number of meshes.</summary>
        /// <example><code>int count = ClayImporter.Import(folder);</code></example>
        public static int Import(string source)
        {
            Directory.CreateDirectory(Folder);
            string[] pictures = Array.ConvertAll(Directory.GetFiles(source, "clay_*.png"), Path.GetFileName);
            string[] paints = Array.ConvertAll(Directory.GetFiles(source, "paint_*.png"), Path.GetFileName);
            foreach (string picture in pictures.Concat(paints))
            {
                File.Copy(Path.Combine(source, picture), Path.Combine(Folder, picture), true);
            }

            AssetDatabase.Refresh();
            foreach (string picture in pictures) SetTexture(picture);
            foreach (string paint in paints) SetPaint(paint);

            var file = JsonUtility.FromJson<ModelFile>(File.ReadAllText(Path.Combine(source, "clay_models.json")));
            foreach (ModelData data in file.meshes) Save(data);
            AssetDatabase.SaveAssets();
            return file.meshes.Length;
        }

        private static void Save(ModelData data)
        {
            string path = Folder + "/" + data.name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();

            mesh.Clear();
            mesh.name = data.name;
            mesh.indexFormat = IndexFormat.UInt16;
            mesh.vertices = ToVectors(data.v);
            mesh.normals = ToVectors(data.n);
            var places = new Vector2[data.uv.Length / 2];
            for (int i = 0; i < places.Length; i++) places[i] = new Vector2(data.uv[2 * i], data.uv[2 * i + 1]);
            mesh.uv = places;
            AddPaint(mesh, data);
            mesh.triangles = data.t;
            mesh.RecalculateBounds();
            mesh.Optimize();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
        }

        // Where the paint lies and how much of each kind, and the shade in corners: see ClayPaint.hlsl. A model with a
        // picture of its own has none of it.
        private static void AddPaint(Mesh mesh, ModelData data)
        {
            if (data.p.Length == 0) return;
            mesh.SetUVs(1, ToVectors(data.p));
            var kinds = new Color32[data.c.Length / 4];
            for (int i = 0; i < kinds.Length; i++)
            {
                kinds[i] = new Color(data.c[4 * i], data.c[4 * i + 1], data.c[4 * i + 2], data.c[4 * i + 3]);
            }

            mesh.colors32 = kinds;
        }

        private static Vector3[] ToVectors(float[] numbers)
        {
            var vectors = new Vector3[numbers.Length / 3];
            for (int i = 0; i < vectors.Length; i++)
            {
                vectors[i] = new Vector3(numbers[3 * i], numbers[3 * i + 1], numbers[3 * i + 2]);
            }

            return vectors;
        }

        private static void SetPaint(string name)
        {
            string path = Folder + "/" + name;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();

            string materialPath = Path.ChangeExtension(path, ".mat");
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("TapHoa/Clay")) { enableInstancing = true };
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            EditorUtility.SetDirty(material);
        }

        private static void SetTexture(string name)
        {
            // The floor and the paint repeat. The picture of the world holds small pictures next to its colours.
            bool isPaint = name == "clay_detail.png";
            bool repeats = isPaint || name == "clay_floor.png";
            bool isWorld = name == "clay_palette.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + "/" + name);
            importer.wrapMode = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.mipmapEnabled = repeats || isWorld;
            importer.sRGBTexture = !isPaint;
            importer.anisoLevel = repeats ? 4 : 1;

            // The palettes of the shirts have squares of 16 pixels, and compression would mix the colours of neighbours.
            // Those of the world are 32 pixels wide and lie on the blocks of the compression.
            importer.textureCompression = repeats || isWorld
                ? TextureImporterCompression.CompressedHQ
                : TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // The names are those in the file.
        [Serializable]
        private sealed class ModelFile
        {
            public ModelData[] meshes = Array.Empty<ModelData>();
        }

        [Serializable]
        private sealed class ModelData
        {
            public string name = "";
            public float[] v = Array.Empty<float>();
            public float[] n = Array.Empty<float>();
            public float[] uv = Array.Empty<float>();
            public float[] p = Array.Empty<float>();
            public float[] c = Array.Empty<float>();
            public int[] t = Array.Empty<int>();
        }
    }
}
