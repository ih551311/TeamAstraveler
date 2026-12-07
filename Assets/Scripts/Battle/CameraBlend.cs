using UnityEngine;

/// <summary>
/// 시점이 바뀔 때(1인칭 ↔ 3인칭) 카메라가 뚝 끊겨 넘어가지 않고 잠깐 동안 부드럽게 옮겨 가게 한다.
/// 카메라를 움직이는 스크립트들이 다 끝난 뒤에, 바뀌기 전 자리에서 새 자리로 섞어 준다.
/// FirstPersonView가 카메라에 저절로 붙이므로 씬에 따로 놓을 필요가 없다.
/// </summary>
[DefaultExecutionOrder(200)]   // ThirdPersonCamera, ShoulderCameraOffset(100)보다 뒤
public class CameraBlend : MonoBehaviour
{
    private Camera cam;
    private ThirdPersonCamera orbit;
    private Vector3 fromPosition;
    private Quaternion fromRotation;
    private float fromFov, toFov;
    private float duration;
    private float t = 1f;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        orbit = GetComponent<ThirdPersonCamera>();
    }

    /// <summary>지금 카메라 자리에서 시작해 seconds초 동안 새 자리(시야각 targetFov)로 옮겨 간다</summary>
    public void Begin(float seconds, float targetFov)
    {
        fromPosition = transform.position;
        fromRotation = transform.rotation;
        fromFov = cam.fieldOfView;
        toFov = targetFov;
        duration = seconds;
        t = seconds > 0f ? 0f : 1f;
    }

    private void LateUpdate()
    {
        if (t >= 1f) return;

        // 카메라 스크립트가 꺼져 있으면(인벤토리 등) 새 자리가 계산되지 않으므로 바로 끝낸다
        t = orbit != null && !orbit.enabled ? 1f : t + Time.deltaTime / duration;
        if (t >= 1f) { cam.fieldOfView = toFov; return; }

        float k = Mathf.SmoothStep(0f, 1f, t);
        transform.SetPositionAndRotation(
            Vector3.Lerp(fromPosition, transform.position, k),
            Quaternion.Slerp(fromRotation, transform.rotation, k));
        cam.fieldOfView = Mathf.Lerp(fromFov, toFov, k);
    }
}
