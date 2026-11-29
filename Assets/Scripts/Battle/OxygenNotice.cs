using TMPro;
using UnityEngine;

/// <summary>
/// 기지 주변에서 산소 경고를 화면 글자로 보여 준다. 글자는 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// </summary>
public class OxygenNotice : MonoBehaviour
{
    [SerializeField] private OxygenSystem oxygen;
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private float showSeconds = 4f;

    private float timer;

    private void Start()
    {
        if (text != null) text.gameObject.SetActive(false);
        if (oxygen == null) return;

        oxygen.Low += () => Show("산소가 부족해요! 산소통을 쓰거나(오른쪽 버튼) 기지로 돌아가세요");
        oxygen.Empty += () => Show("산소가 바닥났어요! 산소통을 쓰지 않으면 체력이 닳아요");
        oxygen.Died += () => Show("쓰러졌어요. 기지에서 다시 시작합니다");
    }

    private void Update()
    {
        if (timer <= 0f) return;
        timer -= Time.deltaTime;
        if (timer <= 0f && text != null) text.gameObject.SetActive(false);
    }

    private void Show(string message)
    {
        if (text == null) return;
        text.text = message;
        text.gameObject.SetActive(true);
        timer = showSeconds;
    }
}
