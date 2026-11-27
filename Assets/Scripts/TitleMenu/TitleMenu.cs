using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using GameFramework.Services;

public class TitleMenu : MonoBehaviour
{
    [Header("옵션 창 연결")]
    public GameObject optionsPanel;

    [Header("저장 (Canvas에 만들어 둔 것)")]
    [Tooltip("저장된 게임이 있는지 알려 주는 글자")]
    [SerializeField] private TextMeshProUGUI saveInfoText;
    [Tooltip("새로 시작 버튼 안의 글자. 한 번 더 눌러야 저장이 지워진다")]
    [SerializeField] private TextMeshProUGUI newGameLabel;

    private const string NewGameText = "새로 시작";
    private const string ConfirmText = "저장이 지워져요! 한 번 더";

    private bool confirmNew;
    private float confirmTimer;

    private void Start()
    {
        // 처음에는 옵션 창을 숨깁니다.
        CloseOptions();
        ResetNewGameLabel();
        RefreshSaveInfo();
    }

    private void Update()
    {
        if (!confirmNew) return;

        confirmTimer -= Time.unscaledDeltaTime;
        if (confirmTimer <= 0f) ResetNewGameLabel();
    }

    // 시작 버튼: 저장된 게임이 있으면 이어서, 없으면 처음부터 TestScene으로 이동 (저장은 게임을 켤 때 자동으로 불러온다)
    public void StartGame()
    {
        SceneManager.LoadScene("TestScene");
    }

    // 새로 시작 버튼: 두 번 눌러야 저장을 지우고 처음부터 시작한다
    public void OnClickNewGame()
    {
        if (!confirmNew)
        {
            confirmNew = true;
            confirmTimer = 3f;
            if (newGameLabel != null) newGameLabel.text = ConfirmText;
            return;
        }

        ProgressSaver.NewGame();
        SceneManager.LoadScene("TestScene");
    }

    private void ResetNewGameLabel()
    {
        confirmNew = false;
        if (newGameLabel != null) newGameLabel.text = NewGameText;
    }

    private void RefreshSaveInfo()
    {
        if (saveInfoText == null) return;

        bool hasSave = SaveManager.Instance.HasSave();
        saveInfoText.text = hasSave
            ? "이어하기 가능  ·  글자 조각 " + FragmentCollection.Count + " / 7"
            : "저장된 게임이 없어요";
    }

    // 옵션 버튼: 옵션 창 열기
    public void OpenOptions()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(true);
        }
    }

    // 옵션 창의 닫기 버튼
    public void CloseOptions()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
    }

    // 나가기 버튼
    public void QuitGame()
    {
#if UNITY_EDITOR
        // 유니티에서 테스트할 때는 실행을 멈춥니다.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // 완성된 게임에서는 프로그램을 종료합니다.
        Application.Quit();
#endif
    }
}
