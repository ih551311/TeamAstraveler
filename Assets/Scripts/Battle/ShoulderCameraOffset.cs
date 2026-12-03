using UnityEngine;

/// <summary>
/// 3인칭 카메라를 옆으로 조금 옮긴다(어깨 너머 시점). 카메라를 움직이는 ThirdPersonCamera가 끝난 뒤에 적용된다.
/// 양수면 오른쪽, 음수면 왼쪽으로 간다. 바라보는 방향은 그대로라서 화면 가운데 조준점은 변하지 않는다.
/// </summary>
[DefaultExecutionOrder(100)]
public class ShoulderCameraOffset : MonoBehaviour
{
    [SerializeField] private float sideOffset = 2.2f;

    private ThirdPersonCamera orbit;

    private void LateUpdate()
    {
        // 카메라 스크립트가 꺼져 있으면(인벤토리, 제작대, 모니터가 열렸을 때) 위치가 저절로 돌아오지 않아서
        // 매 프레임 옆으로 계속 밀려나므로 더하지 않는다
        if (orbit == null) orbit = GetComponent<ThirdPersonCamera>();
        if (orbit != null && !orbit.enabled) return;

        transform.position += transform.right * sideOffset;
    }
}
