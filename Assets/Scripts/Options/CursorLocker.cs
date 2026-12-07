using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 마우스 커서 관리. 기지와 전투 씬에서는 커서를 숨기고 화면 안에 가둬서(잠금) 카메라를 돌릴 때 커서가 보이거나 창 밖으로 나가지 않게 한다.
/// 메뉴(모니터, 안내창, 일시정지), 로딩 화면, 핫바 드래그(Alt) 중에는 커서를 풀어 준다. 타이틀 같은 다른 씬에서는 항상 풀려 있다.
/// 게임을 켜면 저절로 만들어지니 씬에 따로 놓을 필요가 없다. 잠글 씬은 아래 표에서 바꾼다.
/// </summary>
public class CursorLocker : MonoBehaviour
{
    private static readonly string[] LockScenes = { "MoonBaseScene" };

    /// <summary>커서 상태가 마지막으로 바뀐 프레임 (카메라가 이때의 마우스 튐을 무시하는 데 쓴다)</summary>
    public static int LastChangeFrame { get; private set; } = -100;

    /// <summary>커서가 방금 잠기거나 풀렸는가. 이때는 마우스 움직임이 튈 수 있다.</summary>
    public static bool JustChanged => Time.frameCount - LastChangeFrame < 3;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var go = new GameObject("CursorLocker");
        DontDestroyOnLoad(go);
        go.AddComponent<CursorLocker>();
    }

    private void Update()
    {
        bool wantLock = WantLock();
        CursorLockMode mode = wantLock ? CursorLockMode.Locked : CursorLockMode.None;

        if (Cursor.lockState != mode)
        {
            Cursor.lockState = mode;
            LastChangeFrame = Time.frameCount;
        }

        if (Cursor.visible == wantLock) Cursor.visible = !wantLock;
    }

    private static bool WantLock()
    {
        if (Array.IndexOf(LockScenes, SceneManager.GetActiveScene().name) < 0) return false;
        if (!Application.isFocused) return false;                 // 다른 창을 보고 있으면 풀어 둔다
        return !IsUiBlocking;
    }

    /// <summary>메뉴, 안내창, 일시정지, 로딩 화면, 핫바 드래그처럼 커서가 필요한 상황인가</summary>
    public static bool IsUiBlocking =>
        LoadingScreen.IsLoading
        || MonitorMenu.IsOpen
        || InventoryScreen.IsOpen
        || CraftingScreen.IsOpen
        || CrateScreen.IsOpen
        || TutorialGuide.IsOpen
        || PauseMenu.IsPaused
        || HotbarUI.IsCursorFree;

    private void OnApplicationFocus(bool hasFocus)
    {
        // 창으로 돌아온 직후의 마우스 튐도 무시하게 한다
        if (hasFocus) LastChangeFrame = Time.frameCount;
    }
}
