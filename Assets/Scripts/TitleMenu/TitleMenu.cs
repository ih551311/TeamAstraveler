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

    private void Start()
    {
        // 처음에는 옵션 창을 숨깁니다.
        CloseOptions();
        RefreshSaveInfo();
    }

    // 게임 씬 이름. 기지와 전투장이 한 씬(달 지형 위의 기지)으로 합쳐졌다.
    private const string GameScene = "MoonBaseScene";

    // 시작 버튼: 저장된 게임이 있으면 이어서, 없으면 처음부터 게임 씬으로 이동 (저장은 게임을 켤 때 자동으로 불러온다)
    public void StartGame()
    {
        LoadingScreen.Load(GameScene);
    }

    // 새로 시작 버튼: 누르면 바로 저장을 지우고 처음부터 시작한다
    public void OnClickNewGame()
    {
        ProgressSaver.NewGame();
        LoadingScreen.Load(GameScene);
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
