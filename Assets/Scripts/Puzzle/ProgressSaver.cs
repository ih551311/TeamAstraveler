using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using GameFramework.Core;
using GameFramework.Gameplay;
using GameFramework.Services;

/// <summary>
/// 진행 저장. 기존 저장 틀(SaveManager)에 '얻은 글자 조각'과 '시작 재료를 줬는지'를 붙이고,
/// 인벤토리(재료)는 InventoryManager가 이미 같은 파일에 저장한다.
/// - 게임을 켜면 저장 파일이 있을 때 자동으로 불러온다.
/// - 재료를 줍거나 문을 열 때(2초 모아서), 씬을 옮길 때, 게임을 끌 때 자동으로 저장한다.
/// - 새로 시작하려면 ProgressSaver.NewGame()을 부른다(저장 파일을 지우고 처음 상태로).
/// </summary>
public class ProgressSaver : MonoSingleton<ProgressSaver>, ISavable
{
    private const float SaveDelay = 2f;

    [Serializable]
    private class State
    {
        public int version = 1;
        public List<string> fragments = new List<string>();
        public string fog;   // 지도에서 가 본 곳 (MapFog)
        public List<SupplyCrate.Save> crates = new List<SupplyCrate.Save>();   // 보급 상자에 남은 아이템
    }

    public string SaveKey => "progress";

    private bool dirty;
    private float dirtyTime;
    private bool loaded;

    // 첫 씬이 만들어진 직후, 각 오브젝트의 Start가 돌기 전에 불러온다
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        Instance.LoadOnce();
    }

    protected override void OnInitialize()
    {
        _ = InventoryManager.Instance;                 // 인벤토리가 먼저 저장 틀에 등록되게 한다
        SaveManager.Instance.Register(this);

        FragmentCollection.OnChanged += MarkDirty;
        MapFog.Changed += MarkDirty;
        SupplyCrate.Changed += MarkDirty;
        EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    protected override void OnDestroy()
    {
        FragmentCollection.OnChanged -= MarkDirty;
        MapFog.Changed -= MarkDirty;
        SupplyCrate.Changed -= MarkDirty;
        EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        base.OnDestroy();
    }

    private void LoadOnce()
    {
        if (loaded) return;
        loaded = true;

        if (SaveManager.Instance.HasSave()) SaveManager.Instance.LoadGame();
        dirty = false;
    }

    private void Update()
    {
        if (dirty && Time.unscaledTime - dirtyTime >= SaveDelay) SaveNow();
    }

    private void OnInventoryChanged(InventoryChangedEvent evt) { MarkDirty(); }
    private void OnSceneUnloaded(Scene scene) { if (dirty) SaveNow(); }

    private void OnApplicationPause(bool paused) { if (paused && dirty) SaveNow(); }

    protected override void OnApplicationQuit()
    {
        if (dirty) SaveNow();
        base.OnApplicationQuit();
    }

    private void MarkDirty()
    {
        if (!loaded) return;
        if (!dirty) dirtyTime = Time.unscaledTime;
        dirty = true;
    }

    public void SaveNow()
    {
        dirty = false;
        SaveManager.Instance.SaveGame();
    }

    /// <summary>저장 파일을 지우고 처음 상태로 돌린다(새로 시작).</summary>
    public static void NewGame()
    {
        SaveManager.Instance.DeleteSave();
        FragmentCollection.Clear();
        MapFog.Clear();
        SupplyCrate.ClearSaved();    // 상자도 처음 내용물로 다시 찬다
        if (InventoryManager.Instance != null) InventoryManager.Instance.Clear();
        TutorialGuide.ResetDone();   // 새로 시작하면 안내창이 다시 뜬다
#if DEMO_BUILD
        DemoStart.GiveItems();       // 시연용 빌드: 새로 시작할 때마다 아이템을 10개씩 준다
#endif

        Instance.dirty = false;
    }

    // ===================== ISavable =====================

    public string CaptureState()
    {
        var state = new State();
        foreach (string id in FragmentCollection.Ids) state.fragments.Add(id);
        state.fog = MapFog.ExploredCount > 0 ? MapFog.Encode() : "";
        state.crates = SupplyCrate.Export();
        return JsonUtility.ToJson(state);
    }

    public void RestoreState(string json)
    {
        var state = JsonUtility.FromJson<State>(json);
        if (state == null) return;

        FragmentCollection.SetAll(state.fragments);
        MapFog.Decode(state.fog);
        SupplyCrate.Import(state.crates);
    }
}
