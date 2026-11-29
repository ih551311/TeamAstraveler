using System;
using UnityEngine;

/// <summary>
/// 지도의 "가 본 곳" 기록. 지도를 256 x 256 칸으로 나누고, 플레이어가 지나간 칸을 밝혀 둔다.
/// 저장 파일에 들어가서(ProgressSaver) 다시 켜도 남는다. 새로 시작하면 지워진다.
/// </summary>
public static class MapFog
{
    public const int Size = 256;
    public const float HalfSize = 900f;                       // 지도가 덮는 범위(가운데에서 한쪽으로)
    private const float CellSize = HalfSize * 2f / Size;      // 한 칸의 실제 크기(약 7칸)

    private static readonly byte[] cells = new byte[Size * Size];
    private static int pending;

    /// <summary>가 본 칸이 어느 정도 늘었을 때 불린다(자동 저장 표시용)</summary>
    public static event Action Changed;

    public static int ExploredCount { get; private set; }
    public static byte[] Cells => cells;

    private static bool ToCell(Vector3 world, out int cx, out int cz)
    {
        cx = Mathf.FloorToInt((world.x + HalfSize) / CellSize);
        cz = Mathf.FloorToInt((world.z + HalfSize) / CellSize);
        return cx >= 0 && cz >= 0 && cx < Size && cz < Size;
    }

    public static bool IsExplored(Vector3 world)
    {
        return ToCell(world, out int cx, out int cz) && cells[cz * Size + cx] != 0;
    }

    /// <summary>world 위치 둘레 radius 안의 칸을 밝힌다. 새로 밝힌 칸 수를 돌려준다.</summary>
    public static int Reveal(Vector3 world, float radius)
    {
        if (!ToCell(world, out int pcx, out int pcz)) return 0;

        int r = Mathf.CeilToInt(radius / CellSize);
        int added = 0;
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                int cx = pcx + dx, cz = pcz + dz;
                if (cx < 0 || cz < 0 || cx >= Size || cz >= Size) continue;
                if (dx * dx + dz * dz > r * r) continue;
                int i = cz * Size + cx;
                if (cells[i] != 0) continue;
                cells[i] = 1;
                added++;
            }

        if (added > 0)
        {
            ExploredCount += added;
            pending += added;
            if (pending >= 8) { pending = 0; Changed?.Invoke(); }
        }
        return added;
    }

    public static void Clear()
    {
        Array.Clear(cells, 0, cells.Length);
        ExploredCount = 0;
        pending = 0;
    }

    // ---------- 저장 ----------

    /// <summary>칸마다 1비트로 묶어 글자로 만든다(약 11KB)</summary>
    public static string Encode()
    {
        byte[] packed = new byte[cells.Length / 8];
        for (int i = 0; i < cells.Length; i++)
            if (cells[i] != 0) packed[i >> 3] |= (byte)(1 << (i & 7));
        return Convert.ToBase64String(packed);
    }

    public static void Decode(string text)
    {
        Clear();
        if (string.IsNullOrEmpty(text)) return;

        try
        {
            byte[] packed = Convert.FromBase64String(text);
            int count = 0;
            for (int i = 0; i < cells.Length && (i >> 3) < packed.Length; i++)
                if ((packed[i >> 3] & (1 << (i & 7))) != 0) { cells[i] = 1; count++; }
            ExploredCount = count;
        }
        catch (FormatException)
        {
            Clear();   // 깨진 기록은 버린다
        }
    }
}
