using UnityEngine;

/// <summary>
/// 기지 정문. 플레이어가 가까이 가면 두 짝이 옆으로 열리고, 멀어지면 닫힌다.
/// 닫혀 있으면 밖과 안이 완전히 막힌다(거미도 못 들어온다). 문 위의 등은 닫힘 빨강, 열림 초록.
/// 숫자는 Inspector에서 바꾼다.
/// </summary>
public class BaseGate : MonoBehaviour
{
    [Header("문짝 (닫혔을 때 위치에서 좌우로 밀려 열린다)")]
    [SerializeField] private Transform leftLeaf;
    [SerializeField] private Transform rightLeaf;
    [Tooltip("문짝이 닫힌 자리에서 옆으로 움직이는 거리")]
    [SerializeField] private float openOffset = 9.2f;
    [Tooltip("열리고 닫히는 속도(1초에 움직이는 거리)")]
    [SerializeField] private float speed = 16f;

    [Header("열리고 닫히는 거리 (문 가운데에서)")]
    [SerializeField] private float openDistance = 17f;
    [Tooltip("열린 문은 이 거리보다 멀어져야 닫힌다 (문 앞에서 깜빡이지 않게 열릴 때보다 크게)")]
    [SerializeField] private float closeDistance = 22f;

    [Header("상태등")]
    [SerializeField] private Renderer statusLight;
    [SerializeField] private Color closedColor = new Color(1f, 0.2f, 0.15f);
    [SerializeField] private Color openColor = new Color(0.25f, 1f, 0.4f);

    private Transform player;
    private Vector3 leftClosedPos, rightClosedPos;
    private bool wantOpen;
    private float progress;            // 0 닫힘 ~ 1 열림
    private MaterialPropertyBlock block;
    private bool lastWasOpenColor = true;

    private void Awake()
    {
        if (leftLeaf != null) leftClosedPos = leftLeaf.localPosition;
        if (rightLeaf != null) rightClosedPos = rightLeaf.localPosition;
        block = new MaterialPropertyBlock();
        ApplyLeaves();
        ApplyLight();
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player != null)
        {
            Vector3 diff = player.position - transform.position;
            diff.y = 0f;
            float d = diff.magnitude;

            if (!wantOpen && d <= openDistance) { wantOpen = true; Sfx.Play3D("gate_move", transform.position, 90f); }
            else if (wantOpen && d >= closeDistance) { wantOpen = false; Sfx.Play3D("gate_move", transform.position, 90f); }
        }

        float target = wantOpen ? 1f : 0f;
        if (!Mathf.Approximately(progress, target))
        {
            progress = Mathf.MoveTowards(progress, target, speed / Mathf.Max(0.1f, openOffset) * Time.deltaTime);
            ApplyLeaves();
        }

        ApplyLight();
    }

    private void ApplyLeaves()
    {
        float s = Mathf.SmoothStep(0f, 1f, progress) * openOffset;
        if (leftLeaf != null) leftLeaf.localPosition = leftClosedPos + Vector3.left * s;
        if (rightLeaf != null) rightLeaf.localPosition = rightClosedPos + Vector3.right * s;
    }

    private void ApplyLight()
    {
        if (statusLight == null) return;
        bool openColorNow = progress > 0.05f;
        if (openColorNow == lastWasOpenColor && block != null && Time.frameCount > 2) return;
        lastWasOpenColor = openColorNow;

        Color c = openColorNow ? openColor : closedColor;
        statusLight.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        block.SetColor("_EmissionColor", c * 3f);
        statusLight.SetPropertyBlock(block);
    }
}
