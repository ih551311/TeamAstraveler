using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// 기지 밖(전투장)에서 쓰는 1인칭 시점. V 키로 1인칭과 3인칭을 바꾼다. 기지 안에서는 자동으로 3인칭이 된다.
/// 1인칭에서는 내 몸을 숨기고(그림자만 남김) 카메라를 머리 위치에 두며, 몸이 카메라가 보는 쪽을 향한다.
/// 무기(WeaponMount)는 그대로 보여서 손에 든 칼과 총이 화면 앞쪽에 보인다.
/// 플레이어 오브젝트에 붙여서 쓴다. 숫자는 Inspector에서 바꾼다.
/// </summary>
[DefaultExecutionOrder(-10)]   // 카메라(ThirdPersonCamera)가 위치를 정하기 전에 눈 위치를 먼저 갱신한다
public class FirstPersonView : MonoBehaviour
{
    [SerializeField] private bool startInFirstPerson = true;
    [SerializeField] private Key toggleKey = Key.V;

    [Header("눈 위치 (머리 뼈 기준)")]
    [SerializeField] private float eyeUp = 0.1f;
    [SerializeField] private float eyeForward = 0.6f;

    [Header("1인칭일 때 카메라")]
    [SerializeField] private float nearClip = 0.05f;
    [SerializeField] private float fieldOfView = 60f;
    [Tooltip("1인칭에서 손에 든 무기를 이 비율로 줄여서 화면을 덜 가리게 한다 (1이면 그대로)")]
    [SerializeField] private float weaponScale = 0.6f;
    [Tooltip("시점이 바뀔 때 카메라가 옮겨 가는 시간(초). 0이면 바로 바뀐다")]
    [SerializeField] private float switchTime = 0.4f;

    /// <summary>지금 1인칭인가</summary>
    public static bool IsFirstPerson { get; private set; }

    private ThirdPersonCamera orbit;
    private Camera cam;
    private CameraBlend blend;
    private ShoulderCameraOffset shoulder;
    private GravityPlayerController controller;
    private Transform head;
    private Transform eyeAnchor;
    private Renderer[] bodyRenderers;

    private Transform weaponMount;
    private Vector3 thirdWeaponScale = Vector3.one;
    private float thirdNear, thirdFov, thirdPitch;
    private bool applied;

    // 기지 안에서는 늘 3인칭, 기지 밖에서는 V로 고른 시점(처음은 1인칭)
    private OxygenSystem oxygen;
    private bool preferFirstPerson;
    private bool insideApplied;

    private bool Inside => oxygen != null && oxygen.IsInCompound;

    private void Awake()
    {
        controller = GetComponent<GravityPlayerController>();
        orbit = FindAnyObjectByType<ThirdPersonCamera>();

        if (orbit != null)
        {
            cam = orbit.GetComponent<Camera>();
            shoulder = orbit.GetComponent<ShoulderCameraOffset>();
            if (cam != null) blend = orbit.gameObject.AddComponent<CameraBlend>();
        }

        // 머리 뼈와 몸 전체(무기는 빼고)
        Animator animator = GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            bodyRenderers = animator.GetComponentsInChildren<Renderer>(true);
            foreach (Transform t in animator.GetComponentsInChildren<Transform>(true))
                if (t.name == "Head-Global") { head = t; break; }
        }

        var anchor = new GameObject("EyeAnchor");
        eyeAnchor = anchor.transform;
        eyeAnchor.SetParent(transform, false);
    }

    private void Start()
    {
        if (orbit == null || cam == null || head == null)
        {
            Debug.LogWarning("[FirstPersonView] 카메라나 머리 뼈를 찾지 못해 1인칭을 쓰지 않는다.");
            enabled = false;
            return;
        }

        thirdNear = cam.nearClipPlane;
        thirdFov = cam.fieldOfView;
        thirdPitch = orbit.Pitch;

        BattlePlayer battle = GetComponent<BattlePlayer>();
        if (battle != null && battle.WeaponMount != null)
        {
            weaponMount = battle.WeaponMount;
            thirdWeaponScale = weaponMount.localScale;
        }

        oxygen = GetComponent<OxygenSystem>();
        preferFirstPerson = startInFirstPerson;
        Apply(preferFirstPerson && !Inside);
    }

    private void Update()
    {
        bool inside = Inside;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame
            && Time.timeScale > 0f && !CursorLocker.IsUiBlocking   // 메뉴가 열려 있을 땐 바꾸지 않는다
            && !inside)                                             // 기지 안에서는 3인칭 고정
            preferFirstPerson = !preferFirstPerson;

    }

    private void LateUpdate()
    {
        // 시점은 여기서 바꾼다 (정문 BaseGate가 Update에서 어두워지는 연출을 먼저 시작하도록)
        // 정문을 지나 화면이 어두워지는 중이면, 다 까매질 때까지 기다렸다가 바꾼다
        bool inside = Inside;
        bool want = preferFirstPerson && !inside;
        bool zoneChanged = inside != insideApplied;
        if ((want != IsFirstPerson || zoneChanged) && !(zoneChanged && GateFade.Darkening)) Apply(want);

        if (!IsFirstPerson || head == null) return;

        // 눈 위치: 머리 뼈에서 조금 위, 카메라가 보는 쪽으로 조금 앞 (머리 속이 보이지 않게)
        Quaternion yaw = Quaternion.Euler(0f, orbit.Yaw, 0f);
        eyeAnchor.position = head.position + Vector3.up * eyeUp + yaw * Vector3.forward * eyeForward;
    }

    private void Apply(bool firstPerson)
    {
        // 처음 한 번은 그대로 두고, 그 뒤로 바뀔 때는 카메라가 부드럽게 옮겨 간다
        if (applied && blend != null) blend.Begin(switchTime, firstPerson ? fieldOfView : thirdFov);

        IsFirstPerson = firstPerson;
        insideApplied = Inside;
        applied = true;

        orbit.firstPerson = firstPerson;
        orbit.eyeAnchor = firstPerson ? eyeAnchor : null;
        orbit.Pitch = firstPerson ? 0f : thirdPitch;

        if (shoulder != null) shoulder.enabled = !firstPerson && !insideApplied;   // 기지 안에서는 어깨 너머 시점 없이 평범한 3인칭
        if (controller != null) controller.FaceCameraYaw = firstPerson;

        cam.nearClipPlane = firstPerson ? nearClip : thirdNear;
        cam.fieldOfView = firstPerson ? fieldOfView : thirdFov;

        // 손에 든 무기 크기
        if (weaponMount != null) weaponMount.localScale = firstPerson ? thirdWeaponScale * weaponScale : thirdWeaponScale;

        // 1인칭에서는 손에 든 무기의 그림자도 없앤다 (3인칭에서는 다시 켠다)
        if (weaponMount != null)
            foreach (Renderer r in weaponMount.GetComponentsInChildren<Renderer>(true))
                if (!(r is TrailRenderer)) r.shadowCastingMode = firstPerson ? ShadowCastingMode.Off : ShadowCastingMode.On;

        // 몸은 숨기고 그림자도 없앤다 (1인칭에서 벽에 네모난 몸 그림자가 어색하게 비치지 않게)
        ShadowCastingMode mode = firstPerson ? ShadowCastingMode.Off : ShadowCastingMode.On;
        if (bodyRenderers != null)
            foreach (Renderer r in bodyRenderers) if (r != null) r.shadowCastingMode = mode;
        if (bodyRenderers != null)
            foreach (Renderer r in bodyRenderers) if (r != null) r.forceRenderingOff = firstPerson;
    }

    private void OnDisable()
    {
        // 씬이 끝날 때 원래 상태로 돌려 놓는다
        if (!applied) return;
        IsFirstPerson = false;
        if (orbit != null) { orbit.firstPerson = false; orbit.eyeAnchor = null; }
        if (shoulder != null) shoulder.enabled = true;
        if (controller != null) controller.FaceCameraYaw = false;
        if (cam != null) { cam.nearClipPlane = thirdNear; cam.fieldOfView = thirdFov; }
        if (weaponMount != null)
        {
            weaponMount.localScale = thirdWeaponScale;
            foreach (Renderer r in weaponMount.GetComponentsInChildren<Renderer>(true))
                if (!(r is TrailRenderer)) r.shadowCastingMode = ShadowCastingMode.On;
        }
        if (bodyRenderers != null)
            foreach (Renderer r in bodyRenderers) if (r != null) { r.forceRenderingOff = false; r.shadowCastingMode = ShadowCastingMode.On; }
    }
}
