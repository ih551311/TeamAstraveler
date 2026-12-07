using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ESC로 여는 일시정지 메뉴. 계속하기 / 옵션 / 타이틀로.
/// 열려 있는 동안 시간이 멈추고 카메라와 캐릭터 조작도 멈춘다.
/// 화면은 Canvas에 만들어 둔 것을 연결해서 쓴다. (프리팹 PauseMenu)
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private OptionsMenu options;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button hubButton;
    [SerializeField] private Button titleButton;

    [Header("이동할 씬")]
    [SerializeField] private string hubSceneName = "MoonBaseScene";
    [SerializeField] private string titleSceneName = "Main";

    public static bool IsPaused { get; private set; }

    private ThirdPersonCamera orbitCamera;
    private GravityPlayerController playerController;
    private BattlePlayer battlePlayer;
    private bool cameraWasOn, controllerWasOn, battleWasOn;

    private void Awake()
    {
        options.closeOnEscape = false;
        resumeButton.onClick.AddListener(Resume);
        optionsButton.onClick.AddListener(OpenOptions);
        hubButton.onClick.AddListener(GoHub);
        titleButton.onClick.AddListener(GoTitle);
    }

    private void Start()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        panel.SetActive(false);
        options.gameObject.SetActive(false);
        // 기지와 전투장이 한 씬이 되어 "기지로 돌아가기"는 필요 없다
        hubButton.gameObject.SetActive(false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[Key.Escape].wasPressedThisFrame) return;

        if (!IsPaused)
        {
            // 모니터 메뉴가 열려 있거나 방금 ESC로 닫았으면 일시정지를 열지 않는다
            if (MonitorMenu.IsOpen || MonitorMenu.LastCloseFrame == Time.frameCount) return;
            if (InventoryScreen.IsOpen || InventoryScreen.LastCloseFrame == Time.frameCount) return;
            if (CraftingScreen.IsOpen || CraftingScreen.LastCloseFrame == Time.frameCount) return;
            if (CrateScreen.IsOpen || CrateScreen.LastCloseFrame == Time.frameCount) return;
            if (TutorialGuide.IsOpen || TutorialGuide.LastCloseFrame == Time.frameCount) return;
            Pause();
        }
        else if (options.gameObject.activeSelf) CloseOptions();
        else Resume();
    }

    private void Pause()
    {
        IsPaused = true;
        panel.SetActive(true);

        orbitCamera = FindAnyObjectByType<ThirdPersonCamera>();
        playerController = FindAnyObjectByType<GravityPlayerController>();
        battlePlayer = FindAnyObjectByType<BattlePlayer>();

        cameraWasOn = orbitCamera != null && orbitCamera.enabled;
        controllerWasOn = playerController != null && playerController.enabled;
        battleWasOn = battlePlayer != null && battlePlayer.enabled;

        if (orbitCamera != null) orbitCamera.enabled = false;
        if (playerController != null) playerController.enabled = false;
        if (battlePlayer != null) battlePlayer.enabled = false;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Resume()
    {
        options.gameObject.SetActive(false);
        panel.SetActive(false);
        Unpause();
    }

    // 시간과 조작을 되돌린다
    private void Unpause()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (orbitCamera != null && cameraWasOn) orbitCamera.enabled = true;
        if (playerController != null && controllerWasOn) playerController.enabled = true;
        if (battlePlayer != null && battleWasOn) battlePlayer.enabled = true;
    }

    private void OpenOptions()
    {
        panel.SetActive(false);
        options.gameObject.SetActive(true);
    }

    private void CloseOptions()
    {
        options.Close();
        panel.SetActive(true);
    }

    private void GoHub()
    {
        Unpause();
        LoadingScreen.Load(hubSceneName);
    }

    private void GoTitle()
    {
        Unpause();
        LoadingScreen.Load(titleSceneName);
    }

    private void OnDisable()
    {
        // 멈춘 채로 씬이 바뀌어도 시간이 멈춰 있지 않게 한다
        if (IsPaused) Unpause();
    }

    // 옵션 창의 닫기 버튼을 눌렀을 때도 일시정지 메뉴로 돌아오게 한다
    private void LateUpdate()
    {
        if (IsPaused && !panel.activeSelf && !options.gameObject.activeSelf) panel.SetActive(true);
    }
}
