using System;
using System.Collections.Generic;

/// <summary>
/// 지금까지 모은 글자 조각(방 아이디로 기억한다). 씬이 바뀌어도 유지되고, ProgressSaver가 저장한다.
/// Door가 조각을 넣고, 암호 풀기가 읽는다.
/// </summary>
public static class FragmentCollection
{
    private static readonly HashSet<string> collected = new HashSet<string>();

    public static event Action OnChanged;

    public static int Count => collected.Count;
    public static IEnumerable<string> Ids => collected;

    public static bool Has(RoomData room) => room != null && collected.Contains(room.roomId);

    public static bool Add(RoomData room)
    {
        if (room == null || string.IsNullOrEmpty(room.roomId)) return false;
        if (!collected.Add(room.roomId)) return false;

        OnChanged?.Invoke();
        return true;
    }

    public static void Clear()
    {
        collected.Clear();
        OnChanged?.Invoke();
    }

    // 저장 파일에서 불러올 때 쓴다
    public static void SetAll(IEnumerable<string> ids)
    {
        collected.Clear();
        if (ids != null) foreach (string id in ids) if (!string.IsNullOrEmpty(id)) collected.Add(id);
        OnChanged?.Invoke();
    }
}
