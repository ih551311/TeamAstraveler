using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 기지의 제작대. 가까이 가서 F를 누르면 제작 화면이 열린다.
/// </summary>
public class CraftingBench : MonoBehaviour
{
    [Tooltip("제작대에서 이 거리 안이면 F로 열 수 있다")]
    [SerializeField] private float interactiveDistance = 11f;
    [SerializeField] private Key interactKey = Key.F;
    [SerializeField] private string prompt = "F  제작대 사용";

    private Transform player;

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
        bool near = diff.magnitude <= interactiveDistance && !CraftingScreen.IsOpen;

        BattleManager.SetPrompt(this, near ? prompt : null);

        Keyboard keyboard = Keyboard.current;
        if (!near || keyboard == null || !keyboard[interactKey].wasPressedThisFrame) return;
        if (CraftingScreen.LastCloseFrame == Time.frameCount) return;
        if (MonitorMenu.IsOpen || InventoryScreen.IsOpen || CrateScreen.IsOpen || PauseMenu.IsPaused || TutorialGuide.IsOpen || LoadingScreen.IsLoading) return;
        if (BattlePlayer.Instance != null && BattlePlayer.Instance.IsDead) return;

        if (CraftingScreen.Instance != null) CraftingScreen.Instance.Open();
    }

    private void OnDisable()
    {
        BattleManager.SetPrompt(this, null);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, interactiveDistance);
    }
}
