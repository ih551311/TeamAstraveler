using System;
using UnityEngine;

/// <summary>
/// 방 하나의 정보. 방마다 에셋을 하나씩 만들고 Door에 연결한다.
/// 만들기: Project 창 우클릭 > Create > Puzzle > Room Data
/// 글자 조각(fragment)과 문을 여는 데 필요한 재료는 여기서만 바꾸면 된다.
/// </summary>
[CreateAssetMenu(menuName = "Puzzle/Room Data", fileName = "Room_")]
public class RoomData : ScriptableObject
{
    [Serializable]
    public class Requirement
    {
        [Tooltip("ItemData의 id (예: MAT_001). ItemDatabase에 등록된 아이템이어야 한다.")]
        public string itemId;
        [Min(1)] public int count = 1;
    }

    [Header("방 정보")]
    [Tooltip("방을 구분하는 고유 이름 (예: Room1). 겹치면 안 된다.")]
    public string roomId;
    public string displayName;

    [Header("글자 조각")]
    [Tooltip("이 방 안에 있는 단어나 문장의 일부")]
    public string fragment;
    [Tooltip("모니터에서 맞춰야 하는 순서 (0부터)")]
    public int order;

    [Header("문 열쇠")]
    [Tooltip("이 방 문을 여는 열쇠 아이템의 id (예: KEY_1). 제작대에서 만든 열쇠를 쓰면 문이 열리고 열쇠는 사라진다. 비워 두면 아래 재료를 바로 쓴다")]
    public string keyItemId;

    [Header("열쇠를 만드는 재료 (제작대 레시피의 바탕)")]
    [Tooltip("열쇠 레시피에 이 재료가 들어간다. 열쇠가 없는 방이면 이 재료를 모두 갖췄을 때 문이 바로 열린다")]
    public Requirement[] requirements;
}
