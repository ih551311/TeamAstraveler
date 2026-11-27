using UnityEngine;

/// <summary>
/// 옵션 값 저장소. 마우스 감도와 전체 화면을 PlayerPrefs에 저장한다.
/// (배경음/효과음 크기는 SoundManager가 같은 방식으로 직접 저장한다.)
/// </summary>
public static class GameSettings
{
    private const string KeyMouse = "opt_mouse_sensitivity";
    private const string KeyFullscreen = "opt_fullscreen";

    public const float MouseMin = 0.3f;
    public const float MouseMax = 2f;

    /// <summary>마우스 감도 배율. 1 이 기본이다.</summary>
    public static float MouseSensitivity
    {
        get { return Mathf.Clamp(PlayerPrefs.GetFloat(KeyMouse, 1f), MouseMin, MouseMax); }
        set { PlayerPrefs.SetFloat(KeyMouse, Mathf.Clamp(value, MouseMin, MouseMax)); }
    }

    public static bool Fullscreen
    {
        get { return Screen.fullScreen; }
        set
        {
            Screen.fullScreen = value;
            PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0);
        }
    }

    // 게임을 켤 때 저장해 둔 전체 화면 설정을 적용한다(저장한 적이 없으면 건드리지 않는다)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
#if !UNITY_EDITOR
        if (PlayerPrefs.HasKey(KeyFullscreen)) Screen.fullScreen = PlayerPrefs.GetInt(KeyFullscreen) == 1;
#endif
    }
}
