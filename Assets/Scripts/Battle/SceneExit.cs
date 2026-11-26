using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 가까이 가서 F를 누르면 다른 씬으로 이동하는 출구. 전투장에서 모니터 방으로 돌아갈 때 쓴다.
/// </summary>
public class SceneExit : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "TestScene";
    [SerializeField] private float interactiveDistance = 10f;
    [SerializeField] private string prompt = "F  모니터 방으로 돌아가기";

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
        bool near = diff.magnitude <= interactiveDistance;

        BattleManager.SetPrompt(this, near ? prompt : null);

        if (near && Keyboard.current != null && Keyboard.current[Key.F].wasPressedThisFrame)
            SceneManager.LoadScene(targetSceneName);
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
}
