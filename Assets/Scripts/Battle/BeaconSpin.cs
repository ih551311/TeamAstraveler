using UnityEngine;

/// <summary>귀환 장치 위의 수정이 천천히 돌면서 위아래로 둥둥 뜬다.</summary>
public class BeaconSpin : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 40f;
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 1.6f;

    private Vector3 basePos;

    private void Awake()
    {
        basePos = transform.localPosition;
    }

    private void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
        transform.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }
}
