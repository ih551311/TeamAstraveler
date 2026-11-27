using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameFramework.Gameplay;

/// <summary>
/// 재료를 주웠을 때 화면 오른쪽에 "무엇을 얼마나 얻었다"를 띄운다(아이콘, 이름, 개수).
/// 칸 여러 개를 Canvas에 만들어 두고 돌려 쓴다. 칸마다 일정 시간 뒤 서서히 사라진다.
/// </summary>
public class PickupToast : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public CanvasGroup group;
        public Image icon;
        public TextMeshProUGUI label;
        [HideInInspector] public float timer;
        [HideInInspector] public int serial;
    }

    [SerializeField] private Entry[] entries;
    [SerializeField] private float showSeconds = 2.6f;
    [SerializeField] private float fadeSeconds = 0.5f;

    private int counter;

    private void OnEnable()
    {
        ResourceDrop.Collected += OnCollected;
    }

    private void OnDisable()
    {
        ResourceDrop.Collected -= OnCollected;
    }

    private void Start()
    {
        foreach (Entry e in entries) if (e.group != null) e.group.alpha = 0f;
    }

    private void Update()
    {
        foreach (Entry e in entries)
        {
            if (e.timer <= 0f) continue;

            e.timer -= Time.deltaTime;
            if (e.timer <= 0f)
            {
                e.group.alpha = 0f;
                e.group.gameObject.SetActive(false);
            }
            else if (e.timer < fadeSeconds)
            {
                e.group.alpha = e.timer / fadeSeconds;
            }
        }
    }

    private void OnCollected(string itemId, int amount)
    {
        Entry entry = PickEntry();
        if (entry == null) return;

        var data = InventoryManager.Instance != null && InventoryManager.Instance.Database != null
            ? InventoryManager.Instance.Database.Get(itemId) : null;

        string name = data != null && !string.IsNullOrEmpty(data.displayName) ? data.displayName : itemId;
        if (entry.label != null) entry.label.text = name + "  +" + amount;

        if (entry.icon != null)
        {
            entry.icon.sprite = data != null ? data.icon : null;
            entry.icon.enabled = entry.icon.sprite != null;
        }

        entry.group.gameObject.SetActive(true);
        entry.group.alpha = 1f;
        entry.timer = showSeconds;
        entry.serial = ++counter;
        entry.group.transform.SetAsLastSibling();
    }

    // 빈 칸을 쓰고, 없으면 가장 오래된 칸을 다시 쓴다
    private Entry PickEntry()
    {
        Entry oldest = null;
        foreach (Entry e in entries)
        {
            if (e.group == null) continue;
            if (e.timer <= 0f) return e;
            if (oldest == null || e.serial < oldest.serial) oldest = e;
        }
        return oldest;
    }
}
