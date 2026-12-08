using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Уровень из текстовой карты: стены, пол и потолок собираются в три меша.
public class MapGrid
{
    public const float Cell = 3f;
    public readonly int W, H;
    public float WallH = 6f;
    readonly char[,] g;

    MapGrid(int w, int h)
    {
        W = w;
        H = h;
        g = new char[w, h];
    }

    // rows[0] - самая северная строка
    public static MapGrid Parse(string[] rows)
    {
        int h = rows.Length;
        int w = 0;
        foreach (string r in rows) if (r.Length > w) w = r.Length;
        MapGrid m = new MapGrid(w, h);
        for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                string row = rows[h - 1 - z];
                m.g[x, z] = x < row.Length ? row[x] : ' ';
            }
        return m;
    }

    public char At(int x, int z)
    {
        if (x < 0 || z < 0 || x >= W || z >= H) return ' ';
        return g[x, z];
    }

    public bool IsFloor(int x, int z) { char c = At(x, z); return c != ' ' && c != '#'; }

    public Vector3 Center(int x, int z, float y = 0f) { return new Vector3((x + 0.5f) * Cell, y, (z + 0.5f) * Cell); }

    public List<Vector3> Find(char ch)
    {
        List<Vector3> res = new List<Vector3>();
        for (int z = 0; z < H; z++)
            for (int x = 0; x < W; x++)
                if (g[x, z] == ch) res.Add(Center(x, z));
        return res;
    }

    public Vector3 First(char ch)
    {
        List<Vector3> l = Find(ch);
        return l.Count > 0 ? l[0] : Vector3.zero;
    }

    // Строит геометрию уровня под parent.
    public void Build(Transform parent, bool ceiling, Material wallMat, Material floorMat, Material ceilMat)
    {
        MeshBuilder walls = new MeshBuilder();
        MeshBuilder floor = new MeshBuilder();
        MeshBuilder ceil = new MeshBuilder();

        for (int z = 0; z < H; z++)
            for (int x = 0; x < W; x++)
            {
                if (IsFloor(x, z))
                {
                    floor.Quad(Center(x, z), Vector3.up, Vector3.forward, Cell, Cell);
                    if (ceiling) ceil.Quad(Center(x, z, WallH), Vector3.down, Vector3.forward, Cell, Cell);
                }
                else if (g[x, z] == '#' && TouchesFloor(x, z))
                {
                    walls.Box(Center(x, z, WallH * 0.5f), new Vector3(Cell, WallH, Cell));
                }
            }

        GameObject w = new GameObject("Walls");
        w.transform.SetParent(parent, false);
        Mesh wm = walls.ToMesh("Walls");
        w.AddComponent<MeshFilter>().sharedMesh = wm;
        MeshRenderer wr = w.AddComponent<MeshRenderer>();
        wr.sharedMaterial = wallMat;
        wr.shadowCastingMode = ShadowCastingMode.Off;
        wr.receiveShadows = false;
        w.AddComponent<MeshCollider>().sharedMesh = wm;

        GameObject f = new GameObject("Floor");
        f.transform.SetParent(parent, false);
        f.AddComponent<MeshFilter>().sharedMesh = floor.ToMesh("Floor");
        MeshRenderer fr = f.AddComponent<MeshRenderer>();
        fr.sharedMaterial = floorMat;
        fr.shadowCastingMode = ShadowCastingMode.Off;
        fr.receiveShadows = false;
        BoxCollider fc = f.AddComponent<BoxCollider>();
        fc.center = new Vector3(W * Cell * 0.5f, -0.5f, H * Cell * 0.5f);
        fc.size = new Vector3(W * Cell, 1f, H * Cell);

        if (ceiling)
        {
            GameObject c = new GameObject("Ceiling");
            c.transform.SetParent(parent, false);
            c.AddComponent<MeshFilter>().sharedMesh = ceil.ToMesh("Ceiling");
            MeshRenderer cr = c.AddComponent<MeshRenderer>();
            cr.sharedMaterial = ceilMat;
            cr.shadowCastingMode = ShadowCastingMode.Off;
            cr.receiveShadows = false;
        }
    }

    bool TouchesFloor(int x, int z)
    {
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (IsFloor(x + dx, z + dz)) return true;
        return false;
    }
}
