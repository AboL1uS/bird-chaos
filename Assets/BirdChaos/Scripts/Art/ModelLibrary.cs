using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>Готовая модель из Blender: вершины, цвета, материалы и привязка к костям.</summary>
    public class ModelSource { public Vector3[] v, n; public Color32[] c; public Vector4[] d; public byte[] tint; public BoneWeight[] w; public int[] t; }

    /// <summary>Читает модели, которые выгружают скрипты ArtSource/*.py (файлы Resources/Models/*.bytes).</summary>
    public static class ModelLibrary
    {
        static readonly Dictionary<string, Dictionary<string, ModelSource>> Files = new Dictionary<string, Dictionary<string, ModelSource>>();

        public static Dictionary<string, ModelSource> Load(string path)
        {
            if (Files.TryGetValue(path, out var lib)) return lib;
            lib = Files[path] = new Dictionary<string, ModelSource>();
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) { Debug.LogError("[BirdChaos] Не найдена модель Resources/" + path + ".bytes"); return lib; }
            using (var r = new BinaryReader(new MemoryStream(asset.bytes)))
            {
                int count = r.ReadInt32();
                for (int m = 0; m < count; m++)
                {
                    string name = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
                    int nv = r.ReadInt32(), nt = r.ReadInt32();
                    var s = new ModelSource { v = new Vector3[nv], n = new Vector3[nv], c = new Color32[nv], d = new Vector4[nv], tint = new byte[nv], w = new BoneWeight[nv], t = new int[nt] };
                    for (int i = 0; i < nv; i++) s.v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int i = 0; i < nv; i++) s.n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int i = 0; i < nv; i++) s.c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                    for (int i = 0; i < nv; i++) { int mat = r.ReadByte(); float sm = r.ReadByte() / 255f; s.tint[i] = r.ReadByte(); s.d[i] = new Vector4(mat, sm, r.ReadByte() / 100f, 0); }
                    for (int i = 0; i < nv; i++) { s.w[i].boneIndex0 = r.ReadByte(); s.w[i].boneIndex1 = r.ReadByte(); }
                    for (int i = 0; i < nv; i++) { float w1 = r.ReadSingle(); s.w[i].weight0 = 1f - w1; s.w[i].weight1 = w1; }
                    for (int i = 0; i < nt; i++) s.t[i] = r.ReadInt32();
                    lib[name] = s;
                }
            }
            return lib;
        }
    }
}
