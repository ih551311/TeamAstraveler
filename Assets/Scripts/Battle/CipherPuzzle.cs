using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 암호 풀기. 모은 글자(방 7개에 한 글자씩)를 7칸에 순서대로 채워 제출하면 단어가 완성된다.
/// 화면은 Canvas에 만들어 둔 버튼과 글자를 연결해서 쓴다.
/// 조각 글자와 순서는 RoomData 에셋(order, fragment)에서 바꾼다.
/// </summary>
public class CipherPuzzle : MonoBehaviour
{
    [Header("칸과 조각 버튼 (위에서부터 7개씩)")]
    [SerializeField] private Button[] slotButtons;
    [SerializeField] private Button[] poolButtons;

    [Header("글자와 화면")]
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private GameObject successPanel;
    [SerializeField] private TextMeshProUGUI successText;

    [Header("문제 안내 (정답을 어떻게 찾는지 알려 주는 글)")]
    [SerializeField] private string hintMessage = "방에서 모은 글자 7개로 영어 단어를 만드세요 (뜻: 올바른)";
    [SerializeField] private string successNote = "단어를 완성했어요";

    [Header("끝나면 돌아갈 씬")]
    [SerializeField] private string titleSceneName = "Main";

    // 조각 버튼에 놓이는 순서(정답 순서가 그대로 보이지 않게 섞어 둔다)
    private static readonly int[] PoolOrder = { 3, 6, 1, 4, 0, 5, 2 };

    private readonly List<RoomData> rooms = new List<RoomData>();   // order 순서
    private int[] slotRoom;                                          // 칸마다 놓인 방 번호(없으면 -1)

    private void Awake()
    {
        for (int i = 0; i < slotButtons.Length; i++)
        {
            int index = i;
            slotButtons[i].onClick.AddListener(() => OnSlotClicked(index));
        }

        for (int i = 0; i < poolButtons.Length; i++)
        {
            int index = i;
            poolButtons[i].onClick.AddListener(() => OnPoolClicked(index));
        }
    }

    // 암호 풀기 화면을 열 때 부른다
    public void Open()
    {
        rooms.Clear();
        foreach (Door door in FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (door.Room != null && !rooms.Contains(door.Room)) rooms.Add(door.Room);
        }
        rooms.Sort((a, b) => a.order.CompareTo(b.order));

        slotRoom = new int[slotButtons.Length];
        ClearSlots();

        if (successPanel != null) successPanel.SetActive(false);
        SetMessage(hintMessage);
        Refresh();
    }

    // ===================== 버튼에서 부르는 함수 =====================

    public void OnClickClear()
    {
        ClearSlots();
        SetMessage("칸을 비웠어요");
        Refresh();
    }

    public void OnClickSubmit()
    {
        int count = Mathf.Min(slotButtons.Length, rooms.Count);

        for (int i = 0; i < count; i++)
        {
            if (slotRoom[i] < 0)
            {
                SetMessage("칸을 모두 채워 주세요");
                return;
            }
        }

        // 칸마다 놓은 글자가 정답(order 순서) 글자와 같으면 정답. 같은 글자(R, C)끼리는 자리가 바뀌어도 된다.
        for (int i = 0; i < count; i++)
        {
            if (rooms[slotRoom[i]].fragment != rooms[i].fragment)
            {
                Sfx.Play("fail");
                SetMessage("틀렸어요. 다시 맞춰 보세요");
                ClearSlots();
                Refresh();
                return;
            }
        }

        Succeed();
    }

    // 암호를 풀어 게임을 끝냈으니 저장을 지우고(처음부터 다시 할 수 있게) 타이틀로 돌아간다
    public void OnClickTitle()
    {
        ProgressSaver.NewGame();
        SceneManager.LoadScene(titleSceneName);
    }

    // ===================== 내부 =====================

    private void OnPoolClicked(int poolIndex)
    {
        int room = RoomOfPool(poolIndex);
        if (room < 0 || room >= rooms.Count) return;
        if (!FragmentCollection.Has(rooms[room]) || IsPlaced(room)) return;

        for (int i = 0; i < slotRoom.Length; i++)
        {
            if (slotRoom[i] < 0)
            {
                slotRoom[i] = room;
                SetMessage("");
                Refresh();
                return;
            }
        }

        SetMessage("칸이 모두 찼어요. 칸을 눌러 빼거나 제출하세요");
    }

    private void OnSlotClicked(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slotRoom.Length) return;
        if (slotRoom[slotIndex] < 0) return;

        slotRoom[slotIndex] = -1;
        SetMessage("");
        Refresh();
    }

    private int RoomOfPool(int poolIndex)
    {
        return poolIndex >= 0 && poolIndex < PoolOrder.Length ? PoolOrder[poolIndex] : -1;
    }

    private bool IsPlaced(int room)
    {
        foreach (int r in slotRoom) if (r == room) return true;
        return false;
    }

    private void ClearSlots()
    {
        for (int i = 0; i < slotRoom.Length; i++) slotRoom[i] = -1;
    }

    private void Refresh()
    {
        for (int i = 0; i < slotButtons.Length; i++)
        {
            string label = slotRoom[i] >= 0 && slotRoom[i] < rooms.Count ? rooms[slotRoom[i]].fragment : "";
            SetLabel(slotButtons[i], label);
        }

        for (int i = 0; i < poolButtons.Length; i++)
        {
            int room = RoomOfPool(i);
            bool exists = room >= 0 && room < rooms.Count;

            if (!exists)
            {
                poolButtons[i].gameObject.SetActive(false);
                continue;
            }

            bool placed = IsPlaced(room);
            bool collected = FragmentCollection.Has(rooms[room]);

            poolButtons[i].gameObject.SetActive(!placed);
            poolButtons[i].interactable = collected;
            SetLabel(poolButtons[i], collected ? rooms[room].fragment : "? ? ?");
        }
    }

    private void Succeed()
    {
        Sfx.Play("success");
        var words = new List<string>();
        foreach (RoomData room in rooms) words.Add(room.fragment);

        if (successText != null) successText.text = "암호 해독 성공!\n\n" + string.Join(" ", words) + "\n\n" + successNote;
        if (successPanel != null) successPanel.SetActive(true);
    }

    private void SetMessage(string text)
    {
        if (messageText != null) messageText.text = text;
    }

    private static void SetLabel(Button button, string text)
    {
        TextMeshProUGUI tmp = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) tmp.text = text;
    }
}
