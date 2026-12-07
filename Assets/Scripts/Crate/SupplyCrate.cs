using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using GameFramework.Gameplay;

/// <summary>
/// 맵에 놓인 보급 상자. 가까이 가서 F를 누르면 상자 화면(CrateScreen)이 열리고, 안의 아이템을 가방으로 꺼낸다.
/// 내용물은 인스펙터의 Start Items에서 고친다. Full Supply를 켠 상자에는 열쇠와 무기를 뺀 모든 아이템이 10개씩 들어 있다.
/// 꺼낸 뒤 남은 내용물은 ProgressSaver가 저장하고, 새로 시작하면 다시 찬다.
/// </summary>
public class SupplyCrate : MonoBehaviour
{
    private const int FullSupplyAmount = 10;

    [Serializable]
    public class Save
    {
        public string id;
        public List<ItemStack> items = new List<ItemStack>();
    }

    [Tooltip("저장할 때 상자를 구분하는 이름. 상자마다 달라야 한다")]
    [SerializeField] private string crateId = "";
    [Tooltip("켜면 열쇠와 무기를 뺀 모든 아이템이 10개씩 들어 있다 (기지에서 가장 가까운 상자에 켠다)")]
    [SerializeField] private bool fullSupply;
    [Tooltip("처음에 들어 있는 아이템 (Full Supply가 꺼져 있을 때)")]
    [SerializeField] private List<ItemStack> startItems = new List<ItemStack>();
    [Tooltip("상자에서 이 거리 안이면 F로 열 수 있다")]
    [SerializeField] private float interactiveDistance = 10f;
    [SerializeField] private Key interactKey = Key.F;
    [SerializeField] private string prompt = "F  보급 상자 열기";
    [Tooltip("내용물이 남아 있을 때만 켜지는 표시등 (다 꺼내면 꺼진다)")]
    [SerializeField] private GameObject beacon;

    // 한 번이라도 내용물을 읽은 상자의 남은 아이템 (상자 id별). 씬이 바뀌어도 유지되고 ProgressSaver가 저장한다
    private static readonly Dictionary<string, List<ItemStack>> saved = new Dictionary<string, List<ItemStack>>();

    public static event Action Changed;

    private Transform player;

    /// <summary>지금 상자에 남아 있는 아이템</summary>
    public IReadOnlyList<ItemStack> Items => Contents();

    private List<ItemStack> Contents()
    {
        if (saved.TryGetValue(crateId, out List<ItemStack> list)) return list;

        list = new List<ItemStack>();
        InventoryManager inventory = InventoryManager.Instance;
        if (fullSupply && inventory != null && inventory.Database != null)
        {
            foreach (var item in inventory.Database.items)
            {
                if (item == null || string.IsNullOrEmpty(item.id)) continue;
                if (item.id.StartsWith("KEY_") || Hotbar.IsWeaponId(item.id)) continue;   // 열쇠는 직접 만들고, 무기는 핫바에 늘 있다
                list.Add(new ItemStack { itemId = item.id, count = FullSupplyAmount });
            }
        }
        else if (!fullSupply)
        {
            foreach (ItemStack s in startItems)
                if (s != null && !string.IsNullOrEmpty(s.itemId) && s.count > 0)
                    list.Add(new ItemStack { itemId = s.itemId, count = s.count });
        }

        saved[crateId] = list;
        return list;
    }

    /// <summary>한 칸(묶음)을 통째로 가방에 넣는다. 넣었으면 true</summary>
    public bool Take(int index)
    {
        List<ItemStack> list = Contents();
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || index < 0 || index >= list.Count) return false;
        if (!inventory.AddItem(list[index].itemId, list[index].count)) return false;   // 가방에 못 넣었으면 상자에 그대로 둔다

        list.RemoveAt(index);
        AfterTake();
        return true;
    }

    /// <summary>남은 것을 전부 가방에 넣는다. 하나라도 넣었으면 true</summary>
    public bool TakeAll()
    {
        List<ItemStack> list = Contents();
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || list.Count == 0) return false;

        int removed = list.RemoveAll(s => inventory.AddItem(s.itemId, s.count));
        if (removed > 0) AfterTake();
        return removed > 0;
    }

    private void AfterTake()
    {
        RefreshBeacon();
        Changed?.Invoke();
    }

    private void RefreshBeacon()
    {
        if (beacon != null) beacon.SetActive(Contents().Count > 0);
    }

    private void Start()
    {
        RefreshBeacon();
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            return;
        }

        Vector3 diff = player.position - transform.position;
        diff.y = 0f;
        bool near = diff.magnitude <= interactiveDistance && !CrateScreen.IsOpen;

        BattleManager.SetPrompt(this, near ? prompt : null);

        Keyboard keyboard = Keyboard.current;
        if (!near || keyboard == null || !keyboard[interactKey].wasPressedThisFrame) return;
        if (CrateScreen.LastCloseFrame == Time.frameCount) return;   // 닫을 때 누른 F로 바로 다시 열리지 않게
        if (MonitorMenu.IsOpen || InventoryScreen.IsOpen || CraftingScreen.IsOpen || PauseMenu.IsPaused || TutorialGuide.IsOpen || LoadingScreen.IsLoading) return;
        if (BattlePlayer.Instance != null && BattlePlayer.Instance.IsDead) return;

        if (CrateScreen.Instance != null) CrateScreen.Instance.Open(this);
    }

    private void OnDisable()
    {
        BattleManager.SetPrompt(this, null);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactiveDistance);
    }

    // ===================== 저장 (ProgressSaver가 쓴다) =====================

    public static List<Save> Export()
    {
        var list = new List<Save>();
        foreach (KeyValuePair<string, List<ItemStack>> pair in saved)
            list.Add(new Save { id = pair.Key, items = new List<ItemStack>(pair.Value) });
        return list;
    }

    public static void Import(List<Save> list)
    {
        saved.Clear();
        if (list == null) return;   // 상자가 없던 때의 저장 파일
        foreach (Save s in list)
            if (s != null && !string.IsNullOrEmpty(s.id)) saved[s.id] = s.items ?? new List<ItemStack>();
    }

    /// <summary>모든 상자를 처음 내용물로 되돌린다 (새로 시작)</summary>
    public static void ClearSaved()
    {
        saved.Clear();
        Changed?.Invoke();
    }
}
