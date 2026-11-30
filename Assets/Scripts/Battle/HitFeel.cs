using System.Collections;
using UnityEngine;

/// <summary>
/// 적을 때렸을 때 타격감을 더하는 효과 모음: 맞는 순간 아주 잠깐 멈칫(히트스톱)하고 화면이 짧게 흔들린다.
/// 피 같은 표현은 쓰지 않는다. 게임을 켜면 저절로 만들어지고 BattleEnemy.TakeDamage가 불러 준다.
/// </summary>
[DefaultExecutionOrder(500)]   // 카메라 스크립트가 위치를 정한 뒤에 흔들어야 한다
public class HitFeel : MonoBehaviour
{
    private static HitFeel instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        GameObject go = new GameObject("HitFeel");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HitFeel>();
    }

    private const float StopScale = 0.05f;
    private bool stopping;

    // 카메라 흔들림 (ThirdPersonCamera가 위치를 정한 다음에 더해서 쓴다)
    private float shakeStrength;
    private float shakeTime;
    private Vector3 appliedPos;
    private Quaternion appliedRot = Quaternion.identity;
    private Camera shakeCam;
    private ThirdPersonCamera orbit;

    /// <param name="kill">쓰러뜨렸을 때는 더 세게</param>
    public static void Hit(bool kill)
    {
        if (instance == null) return;
        instance.DoHit(kill);
    }

    private void DoHit(bool kill)
    {
        // 메뉴가 열려 있거나 이미 멈춘 상태면 건드리지 않는다
        if (Time.timeScale <= 0f || PauseMenu.IsPaused) return;

        shakeStrength = Mathf.Max(shakeStrength, kill ? 1f : 0.55f);
        shakeTime = 0.16f;

        if (!stopping) StartCoroutine(HitStop(kill ? 0.075f : 0.04f));
    }

    private IEnumerator HitStop(float seconds)
    {
        stopping = true;
        float before = Time.timeScale;
        Time.timeScale = StopScale;
        yield return new WaitForSecondsRealtime(seconds);
        // 그 사이 일시정지 등으로 바뀌었다면 되돌리지 않는다
        if (Mathf.Approximately(Time.timeScale, StopScale)) Time.timeScale = before;
        stopping = false;
    }

    private void LateUpdate()
    {
        if (shakeCam == null)
        {
            shakeCam = Camera.main;
            orbit = shakeCam != null ? shakeCam.GetComponent<ThirdPersonCamera>() : null;
            appliedPos = Vector3.zero; appliedRot = Quaternion.identity;
        }
        if (shakeCam == null) return;

        // 카메라 스크립트가 꺼져 있으면(메뉴 등) 위치가 저절로 갱신되지 않으니 지난번에 더한 것을 먼저 뺀다
        if (orbit == null || !orbit.enabled)
        {
            shakeCam.transform.position -= appliedPos;
            shakeCam.transform.rotation = Quaternion.Inverse(appliedRot) * shakeCam.transform.rotation;
        }
        appliedPos = Vector3.zero; appliedRot = Quaternion.identity;

        if (shakeTime <= 0f || orbit == null || !orbit.enabled) return;

        shakeTime -= Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(shakeTime / 0.16f) * shakeStrength;
        Vector3 offset = Random.insideUnitSphere * 0.28f * k;
        Quaternion rot = Quaternion.Euler(Random.Range(-0.7f, 0.7f) * k, Random.Range(-0.7f, 0.7f) * k, Random.Range(-1.2f, 1.2f) * k);
        shakeCam.transform.position += offset;
        shakeCam.transform.rotation = shakeCam.transform.rotation * rot;
        appliedPos = offset; appliedRot = rot;
        if (shakeTime <= 0f) shakeStrength = 0f;
    }
}
