using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 산소 충전 지점. 기지 정문 밖 가까운 곳에 청록색 복셀 기둥 두 개가 서 있고,
/// 가까이 가면 산소가 찬다. 기지 근처에서만 채울 수 있어서, 멀리 갈수록 돌아올 때를 계산해야 한다.
/// 씬에 따로 놓을 필요 없이 정문(BaseGate)이 있는 씬에서 저절로 만들어진다. 숫자는 아래 상수에서 바꾼다.
/// </summary>
public class OxygenStation : MonoBehaviour
{
    private const float Radius = 11f;            // 이 거리 안에 들어오면 충전
    private const float RefillPerSecond = 8f;    // 1초에 차는 양 (총량 90이면 약 11초)
    private const float Cell = 1.8f;             // 복셀 한 칸 크기 (캐릭터가 커서 크게)
    private static readonly Color StationColor = new Color(0.25f, 0.9f, 1f);

    // 정문 기준 위치: 문 밖(+z) 앞쪽 좌우. 문에서 너무 멀지 않게
    private static readonly Vector2[] Offsets = { new Vector2(-24f, 26f), new Vector2(24f, 26f) };

    private Light glow;
    private Transform player;
    private bool charging;
    private float nextSound;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SpawnAll();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { SpawnAll(); }

    private static void SpawnAll()
    {
        BaseGate gate = FindAnyObjectByType<BaseGate>();
        if (gate == null || FindAnyObjectByType<OxygenStation>() != null) return;

        foreach (Vector2 o in Offsets)
        {
            Vector3 p = gate.transform.position + gate.transform.right * o.x + gate.transform.forward * o.y;
            if (Physics.Raycast(new Vector3(p.x, p.y + 60f, p.z), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
                p.y = hit.point.y;
            Build(p);
        }
    }

    private static void Build(Vector3 ground)
    {
        GameObject root = new GameObject("OxygenStation");
        root.transform.position = ground;
        OxygenStation station = root.AddComponent<OxygenStation>();

        Material mat = Resources.Load<Material>("Battle/Spark");
        Color dim = StationColor * 0.7f;

        // 바닥판 3x3, 기둥 5칸, 위쪽 밝은 머리 (복셀처럼 반듯한 네모 블록만 쓴다)
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                Block(root.transform, new Vector3(x, 0.5f, z), 1f, dim, mat);
        for (int y = 1; y <= 5; y++)
            Block(root.transform, new Vector3(0f, y + 0.5f, 0f), 1f, y == 5 ? StationColor : dim, mat);
        Block(root.transform, new Vector3(0f, 6.5f, 0f), 1.4f, Color.Lerp(StationColor, Color.white, 0.4f), mat);

        GameObject lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 8f * Cell, 0f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = StationColor;
        l.range = 30f;
        l.intensity = 40f;
        l.shadows = LightShadows.None;
        station.glow = l;
    }

    private static void Block(Transform parent, Vector3 cells, float size, Color color, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Block";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = cells * Cell;
        go.transform.localScale = Vector3.one * Cell * size;

        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (mat != null)
        {
            r.sharedMaterial = mat;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * 3.5f);
            r.SetPropertyBlock(block);
        }
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        PlayerStatus status = PlayerStatus.Instance;
        if (status == null) return;

        Vector3 d = player.position - transform.position;
        d.y = 0f;
        bool near = d.magnitude <= Radius;
        bool needs = status.CurrentOxygen < status.MaxOxygen - 0.01f;

        bool nowCharging = near && needs && !(BattlePlayer.Instance != null && BattlePlayer.Instance.IsDead);
        if (nowCharging)
        {
            status.ModifyOxygen(RefillPerSecond * Time.deltaTime);
            if (Time.time >= nextSound) { nextSound = Time.time + 0.7f; Sfx.Play("ui_click"); }
        }
        if (nowCharging && !charging) Sfx.Play("use_item");
        charging = nowCharging;

        // 채우는 동안 불빛이 숨 쉬듯 밝아진다
        if (glow != null)
            glow.intensity = charging ? 70f + Mathf.Sin(Time.time * 8f) * 25f : 40f;
    }
}
