using UnityEngine;

/// <summary>
/// 3인칭 카메라를 옆으로 조금 옮긴다(어깨 너머 시점). 카메라를 움직이는 ThirdPersonCamera가 끝난 뒤에 적용된다.
/// 양수면 오른쪽, 음수면 왼쪽으로 간다. 바라보는 방향은 그대로라서 화면 가운데 조준점은 변하지 않는다.
/// </summary>
[DefaultExecutionOrder(100)]
public class ShoulderCameraOffset : MonoBehaviour
{
    [SerializeField] private float sideOffset = -2.2f;

    private void LateUpdate()
    {
        transform.position += transform.right * sideOffset;
    }
}
