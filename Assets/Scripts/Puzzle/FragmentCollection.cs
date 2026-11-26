using System;
using System.Collections.Generic;

/// <summary>
/// 지금까지 모은 글자 조각. 씬이 바뀌어도 유지된다(게임을 끄면 사라짐, 저장은 나중에).
/// Door가 조각을 넣고, 모니터 퍼즐이 읽는다.
/// </summary>
public static class FragmentCollection
{
    private static readonly Dictionary<string, RoomData> collected = new();

    public static event Action OnChanged;

    public static IEnumerable<RoomData> All => collected.Values;
    public static int Count => collected.Count;

    public static bool Has(RoomData room) => room != null && collected.ContainsKey(room.roomId);

    public static bool Add(RoomData room)
    {
        if (room == null || string.IsNullOrEmpty(room.roomId)) return false;
        if (collected.ContainsKey(room.roomId)) return false;

        collected[room.roomId] = room;
        OnChanged?.Invoke();
        return true;
    }

    public static void Clear()
    {
        collected.Clear();
        OnChanged?.Invoke();
    }
}
