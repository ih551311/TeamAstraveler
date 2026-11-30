using System;
using System.Collections.Generic;
using System.IO;
using GameFramework.Data;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 효과음과 배경음을 코드로 합성해서 WAV 파일로 굽고, Resources/SoundLibrary 에 등록한다.
/// 메뉴: Tools > 소리 굽기. 직접 만든 소리라서 저작권 걱정이 없다.
/// </summary>
public static class SoundBaker
{
    private const int Rate = 22050;
    private const string Folder = "Assets/Audio/Generated";
    private static readonly System.Random Rng = new System.Random(7);

    [MenuItem("Tools/소리 굽기")]
    public static void Bake()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory("Assets/Resources");

        var clips = new List<(string id, float[] data, float volume, bool randomPitch)>
        {
            // 효과음은 에셋 두 가지를 다듬어서(앞뒤 무음 자르기, 길이 줄이기, 크기 맞추기) 쓴다.
            //  - RPG Essentials Sound Effects - FREE! (Leohpaz) : 전투, 움직임, 화면 소리
            //  - Door, Cabinet and Locker Sound Pack (Free) (Syntoca) : 문 소리
            // 배경음과 산소 경고음만 직접 합성한 소리다.
            ("slash", FromPack("22_Slash_04", 0.45f, 0.9f, 0.12f), 0.6f, true),
            ("shoot", FromPack("18_Thunder_02", 0.4f, 0.9f, 0.15f), 0.5f, true),
            ("hit", FromPack("15_Impact_flesh_02", 0.4f, 0.9f, 0.1f), 0.75f, true),
            ("enemy_die", FromPack("69_Enemy_death_01", 1.2f, 0.9f, 0.4f), 0.7f, false),
            ("player_hurt", FromPack("61_Hit_03", 0.5f, 0.9f, 0.1f), 0.75f, false),
            ("pickup", FromPack("079_Buy_sell_01", 0.6f, 0.9f, 0.2f), 0.55f, false),
            ("door_open", FromPack("Window Sliding Open Furniture Moving 3", 1.4f, 0.9f, 0.3f), 0.9f, false),  // 방 문이 옆으로 열림
            ("door_deny", FromPack("Locked Door 2", 1.1f, 0.9f, 0.25f), 0.8f, false),                          // 잠겨서 덜컹
            ("unlock", FromPack("Unlock 3", 0.9f, 0.9f, 0.15f), 0.85f, false),                                  // 열쇠로 잠금이 풀림
            ("ui_deny", FromPack("033_Denied_03", 0.45f, 0.9f, 0.1f), 0.55f, false),
            ("ui_click", FromPack("001_Hover_01", 0.2f, 0.9f, 0.06f), 0.45f, false),
            ("success", FromPack("30_Revive_03", 2.6f, 0.9f, 0.8f), 0.7f, false),
            ("fail", FromPack("029_Decline_09", 0.6f, 0.9f, 0.2f), 0.6f, false),
            ("weapon_switch", FromPack("070_Equip_10", 0.35f, 0.9f, 0.1f), 0.5f, false),
            ("bgm_title", Music(0), 0.5f, false),
            ("bgm_hub", Music(1), 0.45f, false),
            ("bgm_battle", Music(2), 0.45f, false),
            ("spit", FromPack("46_Poison_01", 0.7f, 0.9f, 0.25f), 0.6f, true),          // 거미가 침을 뱉는 소리
            ("use_item", FromPack("051_use_item_01", 0.8f, 0.9f, 0.2f), 0.6f, false),   // 산소통/회복 키트를 쓰는 소리
            ("craft_done", FromPack("16_Atk_buff_04", 1.2f, 0.9f, 0.5f), 0.55f, false), // 제작이 끝나는 소리
            ("step_metal", FromPack("12_Step_wood_03", 0.3f, 0.9f, 0.08f), 0.3f, true), // 기지 안 발소리
            ("step_dust", FromPack("08_Step_rock_02", 0.3f, 0.9f, 0.08f), 0.3f, true),  // 달 표면 발소리
            ("jump", FromPack("30_Jump_03", 0.5f, 0.9f, 0.15f), 0.4f, true),
            ("land", FromPack("45_Landing_01", 0.4f, 0.9f, 0.1f), 0.45f, true),
            ("spider_bite", FromPack("08_Bite_04", 0.45f, 0.9f, 0.1f), 0.7f, true),     // 거미가 깨무는 소리
            ("spider_alert", FromPack("55_Encounter_02", 0.9f, 0.9f, 0.4f), 0.5f, true),// 거미가 나를 알아챘을 때
            ("ui_open", FromPack("092_Pause_04", 0.3f, 0.9f, 0.1f), 0.5f, false),       // 화면(인벤토리, 제작대, 모니터)을 열 때
            ("ui_close", FromPack("098_Unpause_04", 0.3f, 0.9f, 0.1f), 0.45f, false),
            ("o2_alarm", O2Alarm(), 0.45f, false),                                      // 산소 부족 경고음(합성)
            ("player_die", FromPack("21_Debuff_01", 1.4f, 0.9f, 0.6f), 0.8f, false),
        };

        var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>("Assets/Resources/SoundLibrary.asset");
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<SoundLibrary>();
            AssetDatabase.CreateAsset(library, "Assets/Resources/SoundLibrary.asset");
        }
        library.sounds.Clear();

        foreach (var c in clips)
        {
            string path = Folder + "/" + c.id + ".wav";
            WriteWav(path, c.data);
            AssetDatabase.ImportAsset(path);

            if (c.id.StartsWith("bgm_"))
            {
                // 배경음은 용량을 줄이려고 스트리밍으로
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var s = importer.defaultSampleSettings;
                s.loadType = AudioClipLoadType.Streaming;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
            }

            library.sounds.Add(new SoundEntry
            {
                id = c.id,
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path),
                volume = c.volume,
                pitch = 1f,
                randomPitch = c.randomPitch,
            });
        }

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Debug.Log("[소리 굽기] " + clips.Count + "개 완료");
    }

    // ===================== 합성 도구 =====================

    private static float[] Buf(float seconds) { return new float[(int)(seconds * Rate)]; }
    private static float Noise() { return (float)(Rng.NextDouble() * 2.0 - 1.0); }
    private static float Env(float t, float len, float attack, float power)
    {
        float a = attack <= 0f ? 1f : Mathf.Clamp01(t / attack);
        return a * Mathf.Pow(Mathf.Clamp01(1f - t / len), power);
    }

    // 주파수가 f0 → f1 으로 변하는 소리를 buf 에 더한다
    private static void Sweep(float[] buf, float start, float len, float f0, float f1, float amp, int wave, float power = 2f)
    {
        int s = (int)(start * Rate), n = (int)(len * Rate);
        double phase = 0;
        for (int i = 0; i < n && s + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(f0, f1, i / (float)n);
            phase += f / Rate;
            float ph = (float)(phase - Math.Floor(phase));
            float v = wave == 0 ? Mathf.Sin(ph * Mathf.PI * 2f)
                    : wave == 1 ? (ph < 0.5f ? 1f : -1f)
                    : wave == 2 ? ph * 2f - 1f
                    : Mathf.Abs(ph * 4f - 2f) - 1f;
            buf[s + i] += v * amp * Env(t, len, 0.004f, power);
        }
    }

    // 잡음을 낮은 소리만 통과시키는 필터(cut 0~1)를 지나게 해서 더한다
    private static void NoiseBurst(float[] buf, float start, float len, float cut0, float cut1, float amp, float power = 2f)
    {
        int s = (int)(start * Rate), n = (int)(len * Rate);
        float lp = 0f;
        for (int i = 0; i < n && s + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float cut = Mathf.Lerp(cut0, cut1, i / (float)n);
            lp += (Noise() - lp) * cut;
            buf[s + i] += lp * amp * Env(t, len, 0.003f, power);
        }
    }

    private static void Tone(float[] buf, float start, float len, float f, float amp)
    {
        Sweep(buf, start, len, f, f, amp, 0, 2.5f);
        Sweep(buf, start, len, f * 2f, f * 2f, amp * 0.25f, 0, 3f);
    }

    private static float Hz(int semitonesFromA4) { return 440f * Mathf.Pow(2f, semitonesFromA4 / 12f); }

    // ===================== 효과음 =====================

    private static float[] Slash()
    {
        var b = Buf(0.28f);
        NoiseBurst(b, 0f, 0.28f, 0.08f, 0.6f, 1.6f, 1.6f);
        Sweep(b, 0f, 0.2f, 700f, 200f, 0.12f, 2);
        return b;
    }

    private static float[] Shoot()
    {
        var b = Buf(0.25f);
        Sweep(b, 0f, 0.2f, 1100f, 140f, 0.45f, 1, 2.5f);
        Sweep(b, 0f, 0.12f, 500f, 90f, 0.4f, 0, 2f);
        NoiseBurst(b, 0f, 0.05f, 0.9f, 0.4f, 0.5f);
        return b;
    }

    private static float[] Hit()
    {
        var b = Buf(0.2f);
        NoiseBurst(b, 0f, 0.12f, 0.7f, 0.2f, 0.9f, 3f);
        Sweep(b, 0f, 0.18f, 180f, 60f, 0.7f, 0, 2.5f);
        return b;
    }

    private static float[] EnemyDie()
    {
        var b = Buf(0.55f);
        Sweep(b, 0f, 0.5f, 380f, 50f, 0.4f, 2, 1.5f);
        Sweep(b, 0f, 0.5f, 190f, 40f, 0.4f, 0, 1.5f);
        NoiseBurst(b, 0f, 0.4f, 0.5f, 0.05f, 0.5f, 2f);
        return b;
    }

    private static float[] Hurt()
    {
        var b = Buf(0.3f);
        Sweep(b, 0f, 0.28f, 420f, 90f, 0.4f, 1, 2f);
        NoiseBurst(b, 0f, 0.15f, 0.5f, 0.1f, 0.4f);
        return b;
    }

    private static float[] Pickup()
    {
        var b = Buf(0.35f);
        Tone(b, 0f, 0.12f, Hz(3), 0.4f);
        Tone(b, 0.07f, 0.25f, Hz(10), 0.45f);
        return b;
    }

    // 쉬익 하고 올라가는 소리 + 맑은 끝소리
    private static float[] UseItem()
    {
        float[] b = Buf(0.4f);
        Sweep(b, 0f, 0.22f, 380f, 900f, 0.35f, 0, 1.5f);
        Sweep(b, 0f, 0.22f, 760f, 1800f, 0.12f, 3, 1.5f);
        Tone(b, 0.18f, 0.2f, Hz(12), 0.3f);
        return b;
    }

    // 철컥 + 딩
    private static float[] CraftDone()
    {
        float[] b = Buf(0.7f);
        Sweep(b, 0f, 0.06f, 220f, 90f, 0.5f, 1, 2f);
        Tone(b, 0.09f, 0.5f, Hz(7), 0.3f);
        Tone(b, 0.2f, 0.45f, Hz(14), 0.28f);
        return b;
    }

    // 금속 바닥: 짧은 딱 + 살짝 울리는 쇳소리
    private static float[] StepMetal()
    {
        float[] b = Buf(0.18f);
        NoiseBurst(b, 0f, 0.05f, 0.6f, 0.3f, 0.9f, 3f);
        Sweep(b, 0f, 0.16f, 520f, 480f, 0.08f, 3, 3f);
        Sweep(b, 0f, 0.08f, 140f, 90f, 0.35f, 0, 3f);
        return b;
    }

    // 먼지 바닥: 낮고 부드러운 사각 소리
    private static float[] StepDust()
    {
        float[] b = Buf(0.16f);
        NoiseBurst(b, 0f, 0.13f, 0.18f, 0.05f, 1.4f, 2.5f);
        Sweep(b, 0f, 0.07f, 110f, 70f, 0.3f, 0, 3f);
        return b;
    }

    private static float[] Jump()
    {
        float[] b = Buf(0.22f);
        NoiseBurst(b, 0f, 0.2f, 0.1f, 0.35f, 0.8f, 1.5f);
        Sweep(b, 0f, 0.12f, 160f, 260f, 0.15f, 0, 2f);
        return b;
    }

    private static float[] Land()
    {
        float[] b = Buf(0.25f);
        NoiseBurst(b, 0f, 0.18f, 0.3f, 0.04f, 1.3f, 2.5f);
        Sweep(b, 0f, 0.15f, 120f, 55f, 0.55f, 0, 2.5f);
        return b;
    }

    // 딱딱딱 하는 이빨 소리 + 쉭
    private static float[] SpiderBite()
    {
        float[] b = Buf(0.32f);
        for (int i = 0; i < 3; i++) NoiseBurst(b, i * 0.045f, 0.03f, 0.95f, 0.7f, 0.9f, 3f);
        NoiseBurst(b, 0.12f, 0.18f, 0.8f, 0.4f, 0.55f, 2f);
        Sweep(b, 0.12f, 0.15f, 240f, 120f, 0.3f, 1, 2f);
        return b;
    }

    // 쉬이익 올라가는 위협 소리
    private static float[] SpiderAlert()
    {
        float[] b = Buf(0.55f);
        NoiseBurst(b, 0f, 0.5f, 0.55f, 0.95f, 0.7f, 1.2f);
        Sweep(b, 0f, 0.45f, 200f, 320f, 0.12f, 2, 1.5f);
        for (int i = 0; i < 5; i++) NoiseBurst(b, 0.05f + i * 0.08f, 0.02f, 0.95f, 0.8f, 0.5f, 3f);
        return b;
    }

    private static float[] UiOpen()
    {
        float[] b = Buf(0.18f);
        Tone(b, 0f, 0.08f, Hz(7), 0.3f);
        Tone(b, 0.06f, 0.11f, Hz(14), 0.28f);
        return b;
    }

    private static float[] UiClose()
    {
        float[] b = Buf(0.16f);
        Tone(b, 0f, 0.07f, Hz(14), 0.26f);
        Tone(b, 0.05f, 0.1f, Hz(7), 0.26f);
        return b;
    }

    // 삐-삐
    private static float[] O2Alarm()
    {
        float[] b = Buf(0.5f);
        Sweep(b, 0f, 0.14f, 880f, 880f, 0.3f, 3, 0.6f);
        Sweep(b, 0.22f, 0.14f, 880f, 880f, 0.3f, 3, 0.6f);
        return b;
    }

    private static float[] PlayerDie()
    {
        float[] b = Buf(1.4f);
        Tone(b, 0f, 0.4f, Hz(-2), 0.35f);
        Tone(b, 0.3f, 0.45f, Hz(-7), 0.35f);
        Tone(b, 0.6f, 0.75f, Hz(-14), 0.38f);
        NoiseBurst(b, 0f, 0.5f, 0.3f, 0.05f, 0.5f, 2f);
        return b;
    }

    private static float[] DoorOpen()
    {
        var b = Buf(1.1f);
        NoiseBurst(b, 0f, 1.0f, 0.04f, 0.12f, 1.4f, 0.7f);
        Sweep(b, 0f, 0.9f, 70f, 150f, 0.35f, 2, 0.8f);
        Tone(b, 0.0f, 0.15f, Hz(-9), 0.3f);
        Tone(b, 0.15f, 0.4f, Hz(-2), 0.3f);
        return b;
    }

    private static float[] DoorDeny()
    {
        var b = Buf(0.35f);
        Sweep(b, 0f, 0.12f, 150f, 140f, 0.35f, 1, 1.2f);
        Sweep(b, 0.15f, 0.15f, 130f, 120f, 0.35f, 1, 1.2f);
        return b;
    }

    private static float[] Spit()
    {
        var b = Buf(0.32f);
        NoiseBurst(b, 0f, 0.14f, 0.7f, 0.15f, 0.9f, 2f);          // 퓻 하는 숨소리
        Sweep(b, 0f, 0.26f, 720f, 150f, 0.28f, 3, 2f);             // 내려가는 소리
        Sweep(b, 0.02f, 0.14f, 260f, 90f, 0.3f, 0, 2f);            // 낮은 꿀렁 소리
        return b;
    }

    private static float[] Click()
    {
        var b = Buf(0.07f);
        Sweep(b, 0f, 0.05f, 1500f, 900f, 0.45f, 0, 2f);
        return b;
    }

    private static float[] Switch()
    {
        var b = Buf(0.15f);
        NoiseBurst(b, 0f, 0.05f, 0.9f, 0.5f, 0.5f);
        Sweep(b, 0.04f, 0.1f, 500f, 900f, 0.25f, 3, 2f);
        return b;
    }

    private static float[] Success()
    {
        var b = Buf(1.6f);
        int[] notes = { -9, -5, -2, 3, 7 };   // C E G C' E'
        for (int i = 0; i < notes.Length; i++) Tone(b, i * 0.14f, 0.9f, Hz(notes[i]), 0.35f);
        return b;
    }

    private static float[] Fail()
    {
        var b = Buf(0.6f);
        Tone(b, 0f, 0.3f, Hz(-5), 0.4f);
        Tone(b, 0.2f, 0.4f, Hz(-10), 0.4f);
        return b;
    }

    // ===================== 배경음 =====================
    // kind 0 = 타이틀(느리고 맑음), 1 = 기지(조용한 우주), 2 = 전투(빠른 맥박)
    // 4코드 x 4초 = 16초, 처음과 끝이 이어져서 끊김 없이 반복된다.

    private static float[] Music(int kind)
    {
        float chordLen = kind == 2 ? 3.2f : 4f;
        var b = Buf(chordLen * 4f);

        // Am - F - C - G (A 단조), 반음 수는 A4 기준
        int[][] chords =
        {
            new[] { -12, -9, -5 },   // A  C  E
            new[] { -16, -12, -9 },  // F  A  C
            new[] { -21, -17, -14 }, // C  E  G  (낮은 옥타브 느낌)
            new[] { -19, -15, -12 }, // G  B  D
        };
        if (kind == 2) chords = new[] { new[] { -24, -21, -17 }, new[] { -28, -24, -21 }, new[] { -33, -29, -26 }, new[] { -31, -27, -24 } };

        for (int c = 0; c < 4; c++)
        {
            float start = c * chordLen;
            foreach (int semi in chords[c])
            {
                float f = Hz(semi);
                PadNote(b, start, chordLen, f, kind == 2 ? 0.07f : 0.09f);
                PadNote(b, start, chordLen, f * 1.004f, kind == 2 ? 0.05f : 0.06f);
            }

            if (kind == 0)
            {
                // 맑은 방울 소리 멜로디
                int[] mel = { 12, 15, 19, 15, 17, 14, 12, 9 };
                for (int i = 0; i < 4; i++) Bell(b, start + i * 1f, Hz(mel[(c * 2 + i) % mel.Length]), 0.16f);
            }
            else if (kind == 1)
            {
                // 아주 가끔 울리는 먼 방울 소리
                Bell(b, start + 1.2f, Hz(chords[c][2] + 24), 0.1f);
                Bell(b, start + 2.8f, Hz(chords[c][1] + 24), 0.08f);
            }
            else
            {
                // 전투: 낮은 맥박과 빠른 아르페지오
                int steps = (int)(chordLen / 0.2f);
                for (int i = 0; i < steps; i++)
                {
                    float t = start + i * 0.2f;
                    if (i % 2 == 0) Sweep(b, t, 0.16f, 110f, 55f, 0.38f, 0, 3f);
                    int note = chords[c][i % 3] + 24;
                    Tone(b, t, 0.18f, Hz(note), 0.07f);
                    if (i % 4 == 2) NoiseBurst(b, t, 0.08f, 0.9f, 0.6f, 0.1f);
                }
            }
        }

        // 크기를 맞춘다
        float max = 0.001f;
        for (int i = 0; i < b.Length; i++) max = Mathf.Max(max, Mathf.Abs(b[i]));
        float g = 0.8f / max;
        for (int i = 0; i < b.Length; i++) b[i] *= g;
        return b;
    }

    // 코드 하나를 부드럽게 깔아 주는 소리. 시작과 끝이 0 이라 코드끼리 이어도 딸깍 소리가 안 난다.
    private static void PadNote(float[] buf, float start, float len, float f, float amp)
    {
        int s = (int)(start * Rate), n = (int)(len * Rate);
        for (int i = 0; i < n && s + i < buf.Length; i++)
        {
            float k = i / (float)n;
            float env = Mathf.Sin(k * Mathf.PI);
            env *= env;
            float t = i / (float)Rate;
            float v = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t);
            buf[s + i] += v * amp * env;
        }
    }

    private static void Bell(float[] buf, float start, float f, float amp)
    {
        Sweep(buf, start, 1.2f, f, f, amp, 0, 3f);
        Sweep(buf, start, 0.6f, f * 2.76f, f * 2.76f, amp * 0.3f, 0, 3f);
    }

    // ===================== WAV 쓰기 =====================

    // 에셋 소리를 불러와서 한 소리(mono, 22050Hz)로 만든다: 앞뒤의 조용한 부분을 자르고, 최대 길이로 줄이고,
    // 가장 큰 곳이 peak가 되게 키우고, 끝은 fadeOut초 동안 서서히 줄인다.
    private static float[] FromPack(string name, float maxSeconds, float peak, float fadeOut)
    {
        string[] guids = AssetDatabase.FindAssets(name + " t:AudioClip", new[] { "Assets/Door, Cabinet and Locker Sound Pack (Free)", "Assets/Leohpaz" });
        AudioClip clip = null;
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == name) { clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p); break; }
        }
        if (clip == null) { Debug.LogError("[소리 굽기] 에셋 소리를 못 찾음: " + name); return new float[Rate / 10]; }

        float[] raw = new float[clip.samples * clip.channels];
        clip.GetData(raw, 0);
        int ch = clip.channels;
        int frames = clip.samples;

        // mono로 섞기
        float[] mono = new float[frames];
        for (int i = 0; i < frames; i++)
        {
            float s = 0f;
            for (int c = 0; c < ch; c++) s += raw[i * ch + c];
            mono[i] = s / ch;
        }

        float max = 0f;
        foreach (float v in mono) max = Mathf.Max(max, Mathf.Abs(v));
        float gate = max * 0.04f;

        int start = 0, end = frames - 1;
        while (start < frames && Mathf.Abs(mono[start]) < gate) start++;
        while (end > start && Mathf.Abs(mono[end]) < gate) end--;
        start = Mathf.Max(0, start - (int)(clip.frequency * 0.01f));
        end = Mathf.Min(frames - 1, end + (int)(clip.frequency * 0.12f));

        int srcLen = Mathf.Min(end - start + 1, (int)(maxSeconds * clip.frequency));
        int outLen = Mathf.Max(1, (int)(srcLen * (double)Rate / clip.frequency));
        float[] outBuf = new float[outLen];
        float outPeak = 0f;
        for (int i = 0; i < outLen; i++)
        {
            double pos = start + i * (double)clip.frequency / Rate;
            int i0 = (int)pos; int i1 = Mathf.Min(frames - 1, i0 + 1);
            float f = (float)(pos - i0);
            float v = mono[Mathf.Min(frames - 1, i0)] * (1f - f) + mono[i1] * f;
            outBuf[i] = v;
            outPeak = Mathf.Max(outPeak, Mathf.Abs(v));
        }
        float gain = outPeak > 0.0001f ? peak / outPeak : 1f;
        int fade = Mathf.Min(outLen, (int)(fadeOut * Rate));
        for (int i = 0; i < outLen; i++)
        {
            float v = outBuf[i] * gain;
            int fromEnd = outLen - 1 - i;
            if (fromEnd < fade) v *= fromEnd / (float)fade;
            outBuf[i] = v;
        }
        return outBuf;
    }

    private static void WriteWav(string path, float[] data)
    {
        using (var fs = new FileStream(path, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            int bytes = data.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + bytes);
            w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(bytes);
            foreach (float f in data) w.Write((short)(Mathf.Clamp(f, -1f, 1f) * 32000f));
        }
    }
}
