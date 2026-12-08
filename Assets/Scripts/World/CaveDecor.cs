using System.Collections.Generic;
using UnityEngine;

// Сталактиты, сталагмиты, светящиеся грибы и кристаллы по краям пещеры.
public static class CaveDecor
{
    // clear: места, которые нельзя загораживать (постер, вывеска): рядом с ними пол и стены остаются пустыми
    public static void Build(Transform parent, MapGrid map, int seed, bool warm, Vector3[] clear = null, float clearR = 3.5f)
    {
        Random.InitState(seed);
        Material stone = Mats.Make(warm ? new Color(0.34f, 0.24f, 0.22f) : new Color(0.3f, 0.27f, 0.27f), 0.05f);
        List<Vector3> cells = new List<Vector3>();
        List<Vector3> edgeCells = new List<Vector3>();
        List<Vector3> edgeDirs = new List<Vector3>();
        int[] dx = { 1, -1, 0, 0 };
        int[] dz = { 0, 0, 1, -1 };
        for (int z = 0; z < map.H; z++)
            for (int x = 0; x < map.W; x++)
            {
                if (!map.IsFloor(x, z)) continue;
                cells.Add(map.Center(x, z));
                for (int k = 0; k < 4; k++)
                    if (!map.IsFloor(x + dx[k], z + dz[k]))
                    {
                        edgeCells.Add(map.Center(x, z));
                        edgeDirs.Add(new Vector3(dx[k], 0f, dz[k]));
                        break;
                    }
            }

        for (int i = 0; i < 80 && cells.Count > 0; i++)
        {
            Vector3 c = cells[Random.Range(0, cells.Count)];
            Vector3 p = c + new Vector3(Random.Range(-1.3f, 1.3f), 0f, Random.Range(-1.3f, 1.3f));
            p.y = map.WallH;
            Props.Stalagmite(parent, p, Random.Range(0.8f, 2.4f), true, stone);
        }
        for (int i = 0; i < edgeCells.Count; i++)
        {
            float r = Random.value;
            Vector3 p = edgeCells[i] + edgeDirs[i] * 1.15f;
            if (IsClear(p, clear, clearR)) continue;
            if (r < 0.14f) Props.Stalagmite(parent, p, Random.Range(0.9f, 2.0f), false, stone);
            else if (r < 0.28f)
            {
                Color c = warm ? ((i % 2 == 0) ? new Color(1f, 0.55f, 0.3f) : new Color(1f, 0.35f, 0.5f))
                               : ((i % 2 == 0) ? new Color(0.35f, 0.9f, 1f) : new Color(0.8f, 0.45f, 1f));
                Props.GlowMushroom(parent, p, c, Random.Range(0.8f, 1.4f), false);
            }
        }
        for (int i = 0; i < 8 && edgeCells.Count > 0; i++)
        {
            int k = Random.Range(0, edgeCells.Count);
            Color c = (i % 3 == 0) ? new Color(0.4f, 0.8f, 1f) : (i % 3 == 1 ? new Color(0.9f, 0.4f, 1f) : new Color(0.4f, 1f, 0.7f));
            if (warm) c = (i % 2 == 0) ? new Color(1f, 0.5f, 0.3f) : new Color(1f, 0.8f, 0.3f);
            if (IsClear(edgeCells[k], clear, clearR)) continue;
            Props.Crystal(parent, edgeCells[k] + edgeDirs[k] * 1.05f, c, Random.Range(0.9f, 1.6f));
        }
    }

    static bool IsClear(Vector3 p, Vector3[] clear, float r)
    {
        if (clear == null) return false;
        for (int i = 0; i < clear.Length; i++)
            if (Util.FlatDist(p, clear[i]) < r) return true;
        return false;
    }
}
