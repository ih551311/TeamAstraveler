using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 중앙 모니터. 가까이 가서 F를 누르면 메뉴가 열린다: "전투하기", "암호 풀기".
/// 메뉴 화면은 Canvas에 만들어 둔 오브젝트를 연결해서 쓰고, 버튼은 OnClick에서 아래 함수를 부른다.
/// </summary>
public class MonitorMenu : MonoBehaviour
{
    [Header("설정")]
    [SerializeField] private string battleSceneName = "LunarBattleScene";
    [SerializeField] private float interactiveDistance = 12f;
    [SerializeField] private Key interactKey = Key.F;

    [Header("화면 (Canvas에 만들어 둔 것)")]
    [SerializeField] private GameObject promptObject;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject cipherPanel;
    [SerializeField] private TextMeshProUGUI cipherText;

    private Transform player;
    private ThirdPersonCamera orbitCamera;
    private GravityPlayerController playerController;
    private bool isOpen;

    private void Start()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        if (promptObject != null) promptObject.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
        if (cipherPanel != null) cipherPanel.SetActive(false);
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                player = p.transform;
                playerController = p.GetComponent<GravityPlayerController>();
            }
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (isOpen)
        {
            if (keyboard[Key.Escape].wasPressedThisFrame || keyboard[interactKey].wasPressedThisFrame) Close();
            return;
        }

        Vector3 diff = player.position - transform.position;
        diff.y = 0f;
        bool near = diff.magnitude <= interactiveDistance;

        if (promptObject != null && promptObject.activeSelf != near) promptObject.SetActive(near);

        if (near && keyboard[interactKey].wasPressedThisFrame) Open();
    }

    // ===================== 열기와 닫기 =====================

    private void Open()
    {
        isOpen = true;
        if (promptObject != null) promptObject.SetActive(false);
        if (cipherPanel != null) cipherPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);

        // 메뉴를 누르는 동안 카메라가 돌고 캐릭터가 걷지 않게 멈춘다
        if (orbitCamera == null) orbitCamera = FindAnyObjectByType<ThirdPersonCamera>();
        if (orbitCamera != null) orbitCamera.enabled = false;
        if (playerController != null) playerController.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Close()
    {
        isOpen = false;
        if (menuPanel != null) menuPanel.SetActive(false);
        if (cipherPanel != null) cipherPanel.SetActive(false);

        if (orbitCamera != null) orbitCamera.enabled = true;
        if (playerController != null) playerController.enabled = true;
    }

    private void OnDisable()
    {
        // 메뉴가 열린 채로 씬이 바뀌어도 멈춘 채로 남지 않게 되돌린다
        if (isOpen) Close();
    }

    // ===================== 버튼에서 부르는 함수 =====================

    public void OnClickBattle()
    {
        SceneManager.LoadScene(battleSceneName);
    }

    public void OnClickCipher()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (cipherPanel != null) cipherPanel.SetActive(true);
        RefreshCipher();
    }

    public void OnClickBack()
    {
        if (cipherPanel != null) cipherPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    public void OnClickClose()
    {
        Close();
    }

    // ===================== 암호 풀기 (모은 조각 보기) =====================

    private void RefreshCipher()
    {
        if (cipherText == null) return;

        List<RoomData> rooms = new List<RoomData>();
        foreach (Door door in FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (door.Room != null && !rooms.Contains(door.Room)) rooms.Add(door.Room);
        }
        rooms.Sort((a, b) => a.order.CompareTo(b.order));

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("모은 글자 조각 " + FragmentCollection.Count + " / " + rooms.Count);
        sb.AppendLine();

        foreach (RoomData room in rooms)
        {
            string fragment = FragmentCollection.Has(room) ? room.fragment : "? ? ?";
            sb.AppendLine((room.order + 1) + ".  " + room.displayName + "   " + fragment);
        }

        sb.AppendLine();
        sb.Append("조각을 맞추는 화면은 곧 열립니다.");
        cipherText.text = sb.ToString();
    }
}
