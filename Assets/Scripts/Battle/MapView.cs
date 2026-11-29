using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 중앙 모니터의 지도 화면. 위에서 찍어 둔 달 지도 위에 내 위치(화살표), 기지, 적이 나오는 곳(빨간 점)을 보여 준다.
/// 지도는 위쪽이 북쪽(+z)이고, 화살표는 카메라가 보는 방향을 가리킨다.
/// 화면(그림, 표시)은 MapSetup 도구가 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// </summary>
public class MapView : MonoBehaviour
{
    [Header("연결 (Canvas에 만들어 둔 것)")]
    [SerializeField] private RectTransform mapRect;
    [SerializeField] private RectTransform playerMarker;
    [SerializeField] private RectTransform baseMarker;
    [SerializeField] private RectTransform dotTemplate;
    [SerializeField] private TextMeshProUGUI infoText;

    [Header("지도가 덮는 범위 (가운데에서 한쪽으로 몇 칸인지)")]
    [SerializeField] private float worldHalfSize = 900f;
    [Tooltip("기지 표시의 실제 크기(칸)")]
    [SerializeField] private float baseWorldSize = 206f;

    private readonly List<RectTransform> dots = new List<RectTransform>();
    private Transform player;
    private Camera cam;

    private void OnEnable()
    {
        BuildDots();
        PlaceBase();
    }

    private Vector2 ToMap(Vector3 world)
    {
        float s = mapRect.rect.width / (worldHalfSize * 2f);
        return new Vector2(world.x * s, world.z * s);
    }

    private void PlaceBase()
    {
        if (baseMarker == null) return;
        float s = mapRect.rect.width / (worldHalfSize * 2f);
        baseMarker.anchoredPosition = Vector2.zero;
        float size = Mathf.Max(14f, baseWorldSize * s);
        baseMarker.sizeDelta = new Vector2(size, size);
    }

    // 적 스포너 자리마다 빨간 점을 놓는다 (스포너가 바뀌었을 수 있어서 열 때마다 다시 만든다)
    private void BuildDots()
    {
        BattleSpawner[] spawners = FindObjectsByType<BattleSpawner>(FindObjectsSortMode.None);
        while (dots.Count < spawners.Length)
        {
            RectTransform d = Instantiate(dotTemplate, dotTemplate.parent);
            d.gameObject.SetActive(true);
            dots.Add(d);
        }
        for (int i = 0; i < dots.Count; i++)
        {
            bool has = i < spawners.Length;
            dots[i].gameObject.SetActive(has);
            if (has) dots[i].anchoredPosition = ToMap(spawners[i].transform.position);
        }
        if (dotTemplate != null) dotTemplate.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            return;
        }
        if (cam == null) cam = Camera.main;

        Vector3 pos = player.position;
        playerMarker.anchoredPosition = ToMap(pos);

        // 카메라가 보는 쪽(없으면 몸이 보는 쪽)을 가리킨다. 위쪽이 북쪽(+z)이라 각도는 시계 방향이 양수.
        Vector3 look = cam != null ? cam.transform.forward : player.forward;
        look.y = 0f;
        float yaw = look.sqrMagnitude > 0.0001f ? Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg : 0f;
        playerMarker.localRotation = Quaternion.Euler(0f, 0f, -yaw);

        if (infoText != null)
        {
            Vector3 flat = new Vector3(pos.x, 0f, pos.z);
            infoText.text = "내 위치  " + Mathf.RoundToInt(pos.x) + ", " + Mathf.RoundToInt(pos.z)
                + "\n기지까지  " + Mathf.RoundToInt(flat.magnitude) + " m";
        }
    }
}
