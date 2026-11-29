using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 처음 기지에 들어왔을 때 한 번 보여 주는 간단한 안내창(목표, 글자 얻는 법, 조작법).
/// 다음(Enter / Space)으로 넘기고, 건너뛰기(ESC)로 닫는다. 본 뒤에는 다시 뜨지 않는다.
/// "새로 시작"을 하면 ProgressSaver.NewGame()이 ResetDone()을 불러서 다시 뜬다.
/// 안내 글은 프리팹(TutorialGuide)의 Titles / Bodies에서 고친다. 화면은 Canvas로 만들어 둔 프리팹이다.
/// 열려 있는 동안 시간이 멈추고 이동과 카메라도 멈춘다.
/// </summary>
public class TutorialGuide : MonoBehaviour
{
    private const string DoneKey = "tutorial_done_v2";   // 안내 내용을 새로 만들 때마다 번호를 올리면 모두에게 다시 한 번 뜬다

    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI bodyText;
    [SerializeField] private TextMeshProUGUI pageText;
    [SerializeField] private Button nextButton;
    [SerializeField] private TextMeshProUGUI nextLabel;
    [SerializeField] private Button skipButton;

    [SerializeField] private string[] titles;
    [TextArea(3, 10)]
    [SerializeField] private string[] bodies;

    /// <summary>안내창이 열려 있는가 (일시정지 메뉴가 ESC를 가로채지 않게 알려 준다)</summary>
    public static bool IsOpen { get; private set; }
    public static int LastCloseFrame { get; private set; } = -1;

    private int page;
    private ThirdPersonCamera orbitCamera;
    private GravityPlayerController playerController;
    private bool cameraWasOn, controllerWasOn;

    /// <summary>다음에 기지에 들어오면 안내창이 다시 뜨게 한다 (새로 시작할 때 부른다)</summary>
    public static void ResetDone()
    {
        PlayerPrefs.DeleteKey(DoneKey);
    }

    private void Awake()
    {
        nextButton.onClick.AddListener(Next);
        skipButton.onClick.AddListener(Finish);
    }

    private void Start()
    {
        panel.SetActive(false);
        if (PlayerPrefs.GetInt(DoneKey, 0) == 0) Open();
    }

    private void Update()
    {
        if (!IsOpen) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard[Key.Escape].wasPressedThisFrame) Finish();
        else if (keyboard[Key.Enter].wasPressedThisFrame || keyboard[Key.NumpadEnter].wasPressedThisFrame || keyboard[Key.Space].wasPressedThisFrame) Next();
    }

    public void Open()
    {
        if (titles == null || titles.Length == 0) return;

        page = 0;
        IsOpen = true;
        panel.SetActive(true);

        orbitCamera = FindAnyObjectByType<ThirdPersonCamera>();
        playerController = FindAnyObjectByType<GravityPlayerController>();
        cameraWasOn = orbitCamera != null && orbitCamera.enabled;
        controllerWasOn = playerController != null && playerController.enabled;
        if (orbitCamera != null) orbitCamera.enabled = false;
        if (playerController != null) playerController.enabled = false;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ShowPage();
    }

    private void Next()
    {
        page++;
        if (page >= titles.Length) Finish();
        else ShowPage();
    }

    private void ShowPage()
    {
        titleText.text = titles[page];
        bodyText.text = page < bodies.Length ? bodies[page] : "";
        pageText.text = (page + 1) + " / " + titles.Length;
        nextLabel.text = page == titles.Length - 1 ? "시작하기" : "다음  (Enter)";
        skipButton.gameObject.SetActive(page < titles.Length - 1);
    }

    private void Finish()
    {
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();
        Close();
    }

    private void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        LastCloseFrame = Time.frameCount;
        panel.SetActive(false);
        Time.timeScale = 1f;

        if (orbitCamera != null && cameraWasOn) orbitCamera.enabled = true;
        if (playerController != null && controllerWasOn) playerController.enabled = true;
    }

    private void OnDisable()
    {
        // 열린 채로 씬이 바뀌어도 멈춘 채로 남지 않게 되돌린다
        if (IsOpen) Close();
    }
}
