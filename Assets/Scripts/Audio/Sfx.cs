using GameFramework.Services;
using UnityEngine;

/// <summary>
/// 효과음을 짧게 부르는 길잡이. Sfx.Play("slash") 처럼 쓴다.
/// 소리 이름과 파일은 Resources/SoundLibrary 에셋에 들어 있다(Assets/Editor/SoundBaker 가 만든다).
/// </summary>
public static class Sfx
{
    public static void Play(string id)
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlaySFX(id);
    }

    public static void Play3D(string id, Vector3 position, float maxDistance = 40f)
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlaySFX3D(id, position, maxDistance);
    }
}
