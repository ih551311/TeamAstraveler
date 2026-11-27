using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using GameFramework.Services;

/// <summary>
/// 옵션 창. 배경음, 효과음, 마우스 감도, 전체 화면을 바꾼다.
/// 화면(슬라이더, 글자, 버튼)은 Canvas에 만들어 둔 것을 연결해서 쓴다. (프리팹 OptionsPanel)
/// 타이틀 화면과 일시정지 메뉴가 같은 창을 쓴다.
/// </summary>
public class OptionsMenu : MonoBehaviour
{
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider mouseSlider;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Button closeButton;

    [SerializeField] private TextMeshProUGUI bgmValue;
    [SerializeField] private TextMeshProUGUI sfxValue;
    [SerializeField] private TextMeshProUGUI mouseValue;

    [Tooltip("ESC 키로 닫을지. 일시정지 메뉴 안에서는 메뉴가 직접 닫는다")]
    public bool closeOnEscape = true;

    private float lastTestSoundTime = -1f;

    private void Awake()
    {
        mouseSlider.minValue = GameSettings.MouseMin;
        mouseSlider.maxValue = GameSettings.MouseMax;

        bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        mouseSlider.onValueChanged.AddListener(OnMouseChanged);
        fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
        closeButton.onClick.AddListener(Close);
    }

    // 열릴 때마다 지금 값으로 맞춘다
    private void OnEnable()
    {
        SoundManager sound = SoundManager.Instance;
        bgmSlider.SetValueWithoutNotify(sound.BgmVolume);
        sfxSlider.SetValueWithoutNotify(sound.SfxVolume);
        mouseSlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
        fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        RefreshLabels();
    }

    private void Update()
    {
        if (!closeOnEscape) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[Key.Escape].wasPressedThisFrame) Close();
    }

    public void Close()
    {
        PlayerPrefs.Save();
        gameObject.SetActive(false);
    }

    private void OnBgmChanged(float value)
    {
        SoundManager.Instance.SetBgmVolume(value);
        RefreshLabels();
    }

    private void OnSfxChanged(float value)
    {
        SoundManager.Instance.SetSfxVolume(value);
        RefreshLabels();

        // 크기를 들어 볼 수 있게 짧은 소리를 낸다(너무 자주 울리지 않게 간격을 둔다)
        if (Time.unscaledTime - lastTestSoundTime > 0.15f)
        {
            lastTestSoundTime = Time.unscaledTime;
            Sfx.Play("pickup");
        }
    }

    private void OnMouseChanged(float value)
    {
        GameSettings.MouseSensitivity = value;
        RefreshLabels();
    }

    private void OnFullscreenChanged(bool on)
    {
        GameSettings.Fullscreen = on;
    }

    private void RefreshLabels()
    {
        bgmValue.text = Mathf.RoundToInt(bgmSlider.value * 100f) + "%";
        sfxValue.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
        mouseValue.text = mouseSlider.value.ToString("0.0") + "x";
    }
}
