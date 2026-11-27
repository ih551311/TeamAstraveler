using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using GameFramework.Services;

/// <summary>
/// 씬이 바뀔 때 그 씬에 맞는 배경음을 틀고, 버튼을 누르면 클릭 소리를 낸다.
/// 게임을 켜면 저절로 만들어지니 씬에 따로 놓을 필요가 없다.
/// 씬 이름과 배경음 이름은 아래 표에서 바꾼다.
/// </summary>
public class SceneMusic : MonoBehaviour
{
    private static string BgmFor(string sceneName)
    {
        switch (sceneName)
        {
            case "Main": return "bgm_title";
            case "TestScene": return "bgm_hub";
            case "LunarBattleScene": return "bgm_battle";
            default: return null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var go = new GameObject("SceneMusic");
        DontDestroyOnLoad(go);
        go.AddComponent<SceneMusic>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayFor(SceneManager.GetActiveScene().name);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayFor(scene.name);
    }

    private static void PlayFor(string sceneName)
    {
        string bgm = BgmFor(sceneName);
        if (bgm == null) return;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayBGM(bgm);
    }

    // 버튼을 눌렀다 떼면 클릭 소리
    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasReleasedThisFrame) return;

        EventSystem es = EventSystem.current;
        if (es == null) return;

        GameObject selected = es.currentSelectedGameObject;
        if (selected != null && selected.GetComponent<Button>() != null) Sfx.Play("ui_click");
    }
}
