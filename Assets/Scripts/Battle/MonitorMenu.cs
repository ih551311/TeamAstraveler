using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 중앙 모니터. 가까이 가서 F를 누르면 메뉴가 열린다: "암호 풀기". (전투장은 기지 밖에 이어져 있어서 "전투하기"는 없다)
/// 메뉴 화면은 Canvas에 만들어 둔 오브젝트를 연결해서 쓰고, 버튼은 OnClick에서 아래 함수를 부른다.
/// </summary>
public class MonitorMenu : MonoBehaviour
{
    [Header("설정")]
    [Tooltip("모니터에서 이 거리 안이면 안내가 뜨고 F로 열 수 있다")]
    [SerializeField] private float interactiveDistance = 18f;
    [SerializeField] private Key interactKey = Key.F;

    [Header("화면 (Canvas에 만들어 둔 것)")]
    [SerializeField] private GameObject promptObject;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject cipherPanel;
    [Tooltip("지도 화면")]
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private CipherPuzzle cipherPuzzle;

    private Transform player;
    private ThirdPersonCamera orbitCamera;
    private GravityPlayerController playerController;
    private bool isOpen;

    /// <summary>모니터 메뉴가 열려 있는가(일시정지 메뉴가 ESC를 가로채지 않게 알려 준다)</summary>
    public static bool IsOpen { get; private set; }
    public static int LastCloseFrame { get; private set; } = -1;

    private void Start()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        if (promptObject != null) promptObject.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
        if (cipherPanel != null) cipherPanel.SetActive(false);
        if (mapPanel != null) mapPanel.SetActive(false);
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                player = p.transform;
                playerController = p.GetComponent<GravityPlayerController>();
            }
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (isOpen)
        {
            if (keyboard[Key.Escape].wasPressedThisFrame || keyboard[interactKey].wasPressedThisFrame) Close();
            return;
        }

        Vector3 diff = player.position - transform.position;
        diff.y = 0f;
        bool near = diff.magnitude <= interactiveDistance;

        if (promptObject != null && promptObject.activeSelf != near) promptObject.SetActive(near);

        if (near && keyboard[interactKey].wasPressedThisFrame) Open();
    }

    // ===================== 열기와 닫기 =====================

    private void Open()
    {
        isOpen = true;
        IsOpen = true;
        Sfx.Play("ui_open");
        if (promptObject != null) promptObject.SetActive(false);
        if (cipherPanel != null) cipherPanel.SetActive(false);
        if (mapPanel != null) mapPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);

        // 메뉴를 누르는 동안 카메라가 돌고 캐릭터가 걷지 않게 멈춘다.
        // 이동 스크립트를 꺼 버리면 걷던 속도가 그대로 남아 캐릭터가 미끄러져 나가므로, "상호작용 중" 상태로 바꿔서 멈춘다.
        if (orbitCamera == null) orbitCamera = FindAnyObjectByType<ThirdPersonCamera>();
        if (orbitCamera != null) orbitCamera.enabled = false;
        if (playerController != null) playerController.ChangeState(PlayerState.Interact);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Close()
    {
        isOpen = false;
        IsOpen = false;
        Sfx.Play("ui_close");
        LastCloseFrame = Time.frameCount;
        if (menuPanel != null) menuPanel.SetActive(false);
        if (cipherPanel != null) cipherPanel.SetActive(false);
        if (mapPanel != null) mapPanel.SetActive(false);

        if (orbitCamera != null) orbitCamera.enabled = true;
        if (playerController != null) playerController.ChangeState(PlayerState.Normal);
    }

    private void OnDisable()
    {
        // 메뉴가 열린 채로 씬이 바뀌어도 멈춘 채로 남지 않게 되돌린다
        if (isOpen) Close();
    }

    // ===================== 버튼에서 부르는 함수 =====================

    public void OnClickCipher()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (cipherPanel != null) cipherPanel.SetActive(true);
        if (cipherPuzzle != null) cipherPuzzle.Open();
    }

    public void OnClickMap()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (mapPanel != null) mapPanel.SetActive(true);
    }

    public void OnClickBack()
    {
        if (cipherPanel != null) cipherPanel.SetActive(false);
        if (mapPanel != null) mapPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    public void OnClickClose()
    {
        Close();
    }
}
