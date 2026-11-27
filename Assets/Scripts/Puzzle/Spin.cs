using UnityEngine;

/// <summary>
/// 방 안의 행성 모형 같은 장식을 천천히 돌린다.
/// </summary>
public class Spin : MonoBehaviour
{
    [SerializeField] private Vector3 degreesPerSecond = new Vector3(0f, 15f, 0f);
    [SerializeField] private bool bob;
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 1.2f;

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.localPosition;
    }

    private void Update()
    {
        transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);

        if (bob)
        {
            Vector3 p = startPosition;
            p.y += Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.localPosition = p;
        }
    }
}
