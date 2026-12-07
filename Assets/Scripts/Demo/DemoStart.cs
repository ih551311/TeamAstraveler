#if DEMO_BUILD
using UnityEngine;

/// <summary>
/// 시연용 빌드(DEMO_BUILD)에서만 들어가는 코드. 에디터와 보통 빌드에는 없다.
/// 게임을 켤 때마다 처음부터 시작한다. 아이템은 정문 밖 보급 상자에서 꺼낸다.
/// 저장 파일도 따로 쓴다(SaveManager의 demo_save_0.dat). 그래서 원래 저장은 건드리지 않는다.
/// </summary>
public static class DemoStart
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        ProgressSaver.NewGame();   // 저장을 지우고 처음 상태로 만든다
    }
}
#endif
