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
            case "MoonBaseScene": return "bgm_hub";   // 아래 Update에서 기지 안/밖에 따라 바꾼다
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

    private OxygenSystem oxygen;
    private float nextZoneCheck;
    private bool lastInside = true;
    private float zoneSince;

    // 게임 씬에서는 기지 안이면 기지 음악, 밖이면 전투 음악
    private void UpdateZoneMusic()
    {
        if (SceneManager.GetActiveScene().name != "MoonBaseScene" || SoundManager.Instance == null) return;
        if (Time.unscaledTime < nextZoneCheck) return;
        nextZoneCheck = Time.unscaledTime + 0.4f;

        if (oxygen == null) oxygen = FindFirstObjectByType<OxygenSystem>();
        if (oxygen == null) return;

        // 문 앞에서 왔다 갔다 할 때 음악이 계속 바뀌지 않게, 같은 곳에 1.2초 이상 있어야 바꾼다
        bool inside = oxygen.IsInCompound;
        if (inside != lastInside) { lastInside = inside; zoneSince = Time.unscaledTime; }
        if (Time.unscaledTime - zoneSince < 1.2f && SoundManager.Instance.CurrentBgmId != null) return;
        SoundManager.Instance.PlayBGM(inside ? "bgm_hub" : "bgm_battle");
    }

    // 버튼을 눌렀다 떼면 클릭 소리
    private void Update()
    {
        UpdateZoneMusic();

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasReleasedThisFrame) return;

        EventSystem es = EventSystem.current;
        if (es == null) return;

        GameObject selected = es.currentSelectedGameObject;
        if (selected != null && selected.GetComponent<Button>() != null) Sfx.Play("ui_click");
    }
}
