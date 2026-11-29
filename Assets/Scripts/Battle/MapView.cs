using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 중앙 모니터의 지도 화면. 위에서 찍어 둔 달 지도 위에 내 위치(화살표)와 기지를 보여 주고, 가 보지 않은 곳은 어둡게 가린다.
/// 지도는 위쪽이 북쪽(+z)이고, 화살표는 카메라가 보는 방향을 가리킨다.
/// 화면(그림, 표시)은 MapSetup 도구가 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// </summary>
public class MapView : MonoBehaviour
{
    [Header("연결 (Canvas에 만들어 둔 것)")]
    [SerializeField] private RectTransform mapRect;
    [SerializeField] private RectTransform playerMarker;
    [SerializeField] private RectTransform baseMarker;
    [SerializeField] private TextMeshProUGUI infoText;
    [Tooltip("가 보지 않은 곳을 어둡게 덮는 그림")]
    [SerializeField] private RawImage fogImage;

    [Header("지도가 덮는 범위 (가운데에서 한쪽으로 몇 칸인지)")]
    [SerializeField] private float worldHalfSize = 900f;
    [Tooltip("기지 표시의 실제 크기(칸)")]
    [SerializeField] private float baseWorldSize = 206f;

    private Transform player;
    private Camera cam;

    private Texture2D fogTexture;
    private Color32[] fogPixels;

    private void OnEnable()
    {
        RefreshFog();
        PlaceBase();
    }

    private void OnDestroy()
    {
        if (fogTexture != null) Destroy(fogTexture);
    }

    // 가 본 곳은 투명하게, 안 가 본 곳은 어둡게 덮는다 (256 x 256 그림을 부드럽게 늘려서 가장자리가 자연스럽다)
    private void RefreshFog()
    {
        if (fogImage == null) return;

        int n = MapFog.Size;
        if (fogTexture == null)
        {
            fogTexture = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            fogPixels = new Color32[n * n];
            fogImage.texture = fogTexture;
        }

        byte[] cells = MapFog.Cells;
        Color32 hidden = new Color32(4, 7, 11, 246);
        Color32 seen = new Color32(4, 7, 11, 0);
        for (int i = 0; i < fogPixels.Length; i++) fogPixels[i] = cells[i] != 0 ? seen : hidden;
        fogTexture.SetPixels32(fogPixels);
        fogTexture.Apply(false);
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
