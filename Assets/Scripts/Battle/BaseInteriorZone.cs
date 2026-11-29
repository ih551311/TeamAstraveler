using UnityEngine;

/// <summary>
/// 기지 안쪽 구역. 가운데 원형 홀, 홀에서 뻗은 복도, 복도 끝의 방(7개)이 '안'이고, 나머지는 기지 밖이다.
/// 방은 홀 가운데에서 45도 간격으로 놓여 있다(문 RoomDoor_1~7과 같은 방향).
/// 위치와 크기는 씬 화면에서 노란 선(Gizmos)으로 보면서 맞춘다.
/// </summary>
public class BaseInteriorZone : MonoBehaviour
{
    [Header("가운데 홀")]
    [SerializeField] private Vector3 center = new Vector3(0.5f, 0f, 113.3f);
    [SerializeField] private float hubRadius = 40f;

    [Header("복도와 방")]
    [Tooltip("복도가 시작하는 거리(가운데에서)")]
    [SerializeField] private float corridorStart = 36f;
    [SerializeField] private float corridorHalfWidth = 6f;
    [Tooltip("방이 시작하는 거리와 끝나는 거리")]
    [SerializeField] private float roomStart = 46f;
    [SerializeField] private float roomEnd = 88f;
    [SerializeField] private float roomHalfWidth = 10f;
    [Tooltip("첫 방의 방향(도)과 방 사이 간격")]
    [SerializeField] private float firstBearing = 45f;
    [SerializeField] private float bearingStep = 45f;
    [SerializeField] private int roomCount = 7;

    [Header("기지 전체 (담장 안쪽, 앞마당 포함)")]
    [Tooltip("담장 안쪽 가운데(x, z)와 반 크기. 이 안에서는 3인칭, 무기 없음, 기지 음악이다. 산소는 위의 '가운데 홀과 방'에서만 찬다")]
    [SerializeField] private Vector2 compoundCenter = new Vector2(0f, 113.3f);
    [SerializeField] private Vector2 compoundHalfSize = new Vector2(100f, 100f);

    /// <summary>담장 안쪽(앞마당 포함)에 있는가</summary>
    public bool ContainsCompound(Vector3 position)
    {
        return Mathf.Abs(position.x - compoundCenter.x) <= compoundHalfSize.x
            && Mathf.Abs(position.z - compoundCenter.y) <= compoundHalfSize.y;
    }

    public bool Contains(Vector3 position)
    {
        Vector3 flat = position - center;
        flat.y = 0f;

        if (flat.magnitude <= hubRadius) return true;

        for (int i = 0; i < roomCount; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, firstBearing + bearingStep * i, 0f) * Vector3.forward;
            float along = Vector3.Dot(flat, dir);
            float lateral = Mathf.Abs(flat.x * dir.z - flat.z * dir.x);

            if (along >= corridorStart && along < roomStart && lateral <= corridorHalfWidth) return true;
            if (along >= roomStart && along <= roomEnd && lateral <= roomHalfWidth) return true;
        }

        return false;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector3(compoundCenter.x, center.y, compoundCenter.y), new Vector3(compoundHalfSize.x * 2f, 2f, compoundHalfSize.y * 2f));

        Gizmos.color = Color.yellow;
        float y = center.y;

        // 홀 둘레
        Vector3 prev = center + new Vector3(hubRadius, 0f, 0f);
        for (int i = 1; i <= 48; i++)
        {
            float a = i / 48f * Mathf.PI * 2f;
            Vector3 next = center + new Vector3(Mathf.Cos(a) * hubRadius, 0f, Mathf.Sin(a) * hubRadius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }

        // 복도와 방
        for (int i = 0; i < roomCount; i++)
        {
            Quaternion rot = Quaternion.Euler(0f, firstBearing + bearingStep * i, 0f);
            Vector3 dir = rot * Vector3.forward;

            Matrix4x4 old = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(center + dir * ((corridorStart + roomStart) * 0.5f), rot, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(corridorHalfWidth * 2f, 4f, roomStart - corridorStart));

            Gizmos.matrix = Matrix4x4.TRS(center + dir * ((roomStart + roomEnd) * 0.5f), rot, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(roomHalfWidth * 2f, 4f, roomEnd - roomStart));
            Gizmos.matrix = old;
        }
    }
}
