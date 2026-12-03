using System.Collections.Generic;
using System.IO;
using NavalCommand.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace NavalCommand.View
{
    /// <summary>Подложка: суша (Natural Earth 1:50M, заранее триангулирована), береговая линия, сетка координат.</summary>
    public sealed class MapRenderer : MonoBehaviour
    {
        public static readonly Color Sea = new(0.03f, 0.065f, 0.105f);
        static readonly Color LandColor = new(0.1f, 0.13f, 0.15f);
        static readonly Color CoastColor = new(0.3f, 0.42f, 0.5f);
        static readonly Color BorderColor = new(0.36f, 0.33f, 0.26f, 0.8f);
        static readonly Color GridMinor = new(0.07f, 0.14f, 0.21f);
        static readonly Color GridMajor = new(0.11f, 0.22f, 0.31f);

        Camera cam;
        GameObject minorGrid;

        public void Init(Camera camera)
        {
            cam = camera;
            BuildLand();
            BuildBorders();
            BuildGrid(1f, GridMinor, 1, out minorGrid);
            BuildGrid(10f, GridMajor, 1, out _);
        }

        void LateUpdate()
        {
            if (minorGrid) minorGrid.SetActive(cam.orthographicSize < 7f);
        }

        void BuildLand()
        {
            var asset = Resources.Load<TextAsset>("Geo/land50");
            if (!asset) { Debug.LogWarning("Нет Resources/Geo/land50.bytes — карта без суши."); return; }

            using var br = new BinaryReader(new MemoryStream(asset.bytes));
            int nv = br.ReadInt32();
            var verts = new Vector3[nv];
            for (int i = 0; i < nv; i++) verts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), 0f);
            int ni = br.ReadInt32();
            var tris = new int[ni];
            for (int i = 0; i < ni; i++) tris[i] = br.ReadInt32();
            int nr = br.ReadInt32();
            var coast = new List<int>(nv * 2);
            for (int r = 0; r < nr; r++)
            {
                int start = br.ReadInt32(), count = br.ReadInt32();
                for (int k = 0; k < count; k++) { coast.Add(start + k); coast.Add(start + (k + 1) % count); }
            }

            var fill = new Mesh { name = "Land", indexFormat = IndexFormat.UInt32 };
            fill.vertices = verts;
            fill.triangles = tris;
            MeshObject("Land", fill, LandColor, 0);

            var lines = new Mesh { name = "Coast", indexFormat = IndexFormat.UInt32 };
            lines.vertices = verts;
            lines.SetIndices(coast, MeshTopology.Lines, 0);
            MeshObject("Coast", lines, CoastColor, 2);
        }

        void BuildBorders()
        {
            var asset = Resources.Load<TextAsset>("Geo/borders50");
            if (!asset) return;
            using var br = new BinaryReader(new MemoryStream(asset.bytes));
            int nv = br.ReadInt32();
            var verts = new Vector3[nv];
            for (int i = 0; i < nv; i++) verts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), 0f);
            int ni = br.ReadInt32();
            var idx = new int[ni];
            for (int i = 0; i < ni; i++) idx[i] = br.ReadInt32();
            var mesh = new Mesh { name = "Borders", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = verts;
            mesh.SetIndices(idx, MeshTopology.Lines, 0);
            MeshObject("Borders", mesh, BorderColor, 3);
        }

        void BuildGrid(float step, Color color, int order, out GameObject go)
        {
            var verts = new List<Vector3>();
            float top = (float)MapProjection.MercY(MapProjection.MaxLat);
            for (float lon = -180f; lon <= 180f; lon += step)
            {
                verts.Add(new Vector3(lon, -top));
                verts.Add(new Vector3(lon, top));
            }
            for (float lat = -80f; lat <= 80f; lat += step)
            {
                float y = (float)MapProjection.MercY(lat);
                verts.Add(new Vector3(-180f, y));
                verts.Add(new Vector3(180f, y));
            }
            var idx = new int[verts.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            var mesh = new Mesh { name = "Grid" + step };
            mesh.SetVertices(verts);
            mesh.SetIndices(idx, MeshTopology.Lines, 0);
            go = MeshObject("Grid" + step, mesh, color, order);
        }

        GameObject MeshObject(string name, Mesh mesh, Color color, int order)
        {
            var white = new Color32[mesh.vertexCount];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = white; // шейдер умножает на цвет вершин
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.Get(color);
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }
    }
}
