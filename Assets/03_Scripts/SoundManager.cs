using System;
using System.Collections.Generic;
using UnityEngine;

public enum Sfx { Shoot, Boom, Zap, Freeze, EnemyDie, Draw, Merge, Sell, Drop, LifeLost, WaveStart, Win, Lose, Click, Upgrade, Jackpot }

// 효과음과 배경음. 소리 파일 없이 코드로 파형을 만들어 재생한다.
// 처음 쓰일 때 씬에 자동으로 생긴다. 켜기/끄기 설정은 저장된다.
public class SoundManager : MonoBehaviour
{
    const int Rate = 22050;   // 샘플레이트 (낮춰서 만드는 시간과 메모리 절약)
    const string SfxKey = "sound.sfxOn";
    const string MusicKey = "sound.musicOn";

    static SoundManager instance;
    static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    static AudioClip bgmClip;

    public static float SfxVolume = 0.5f;
    public static float MusicVolume = 0.25f;

    public static bool SfxOn
    {
        get => PlayerPrefs.GetInt(SfxKey, 1) == 1;
        set { PlayerPrefs.SetInt(SfxKey, value ? 1 : 0); }
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
            if (instance != null) instance.RefreshMusic();
        }
    }

    AudioSource sfxSource;
    AudioSource musicSource;
    readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();

    static SoundManager Instance
    {
        get
        {
            if (instance == null) instance = new GameObject("SoundManager").AddComponent<SoundManager>();
            return instance;
        }
    }

    void Awake()
    {
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // 배경음 시작 (GameHUD가 게임 시작 때 부른다)
    public static void StartMusic()
    {
        Instance.RefreshMusic();
    }

    void RefreshMusic()
    {
        if (!MusicOn) { musicSource.Stop(); return; }
        if (bgmClip == null) bgmClip = MakeBgm();
        musicSource.clip = bgmClip;
        musicSource.volume = MusicVolume;
        if (!musicSource.isPlaying) musicSource.Play();
    }

    public static void Play(Sfx sfx)
    {
        if (!SfxOn) return;
        Instance.PlayInternal(sfx);
    }

    void PlayInternal(Sfx sfx)
    {
        // 같은 소리가 한꺼번에 수십 번 겹치면 시끄러우니 짧은 간격을 둔다
        float gap = sfx == Sfx.Shoot ? 0.06f : sfx == Sfx.EnemyDie ? 0.04f : 0.02f;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(sfx, out float last) && now - last < gap) return;
        lastPlayed[sfx] = now;

        if (!clips.TryGetValue(sfx, out AudioClip clip))
        {
            clip = MakeSfx(sfx);
            clips[sfx] = clip;
        }
        float vol = sfx == Sfx.Shoot ? 0.35f : 1f;
        sfxSource.PlayOneShot(clip, vol * SfxVolume);
    }

    // ── 소리 만들기 ──

    enum Osc { Sine, Square, Triangle, Saw, Noise }

    // 음 하나: 시작 주파수 → 끝 주파수로 미끄러지며, 짧게 올라갔다 서서히 줄어드는 소리
    struct Note
    {
        public float start, duration, freqFrom, freqTo, volume;
        public Osc wave;
        public Note(float start, float duration, float freqFrom, float freqTo, Osc wave, float volume = 1f)
        {
            this.start = start; this.duration = duration; this.freqFrom = freqFrom; this.freqTo = freqTo;
            this.wave = wave; this.volume = volume;
        }
    }

    static AudioClip MakeSfx(Sfx sfx)
    {
        switch (sfx)
        {
            case Sfx.Shoot:     return Render("shoot", new Note(0, 0.06f, 900, 500, Osc.Square, 0.35f));
            case Sfx.Boom:      return Render("boom", new Note(0, 0.3f, 160, 40, Osc.Noise, 0.8f), new Note(0, 0.25f, 120, 50, Osc.Sine, 0.8f));
            case Sfx.Zap:       return Render("zap", new Note(0, 0.15f, 1400, 300, Osc.Saw, 0.4f), new Note(0, 0.12f, 3000, 2000, Osc.Noise, 0.25f));
            case Sfx.Freeze:    return Render("freeze", new Note(0, 0.18f, 2000, 2600, Osc.Triangle, 0.35f), new Note(0.05f, 0.15f, 2600, 3200, Osc.Triangle, 0.25f));
            case Sfx.EnemyDie:  return Render("die", new Note(0, 0.12f, 500, 120, Osc.Square, 0.4f), new Note(0, 0.1f, 800, 200, Osc.Noise, 0.25f));
            case Sfx.Draw:      return Render("draw", new Note(0, 0.08f, 660, 660, Osc.Square, 0.4f), new Note(0.07f, 0.12f, 990, 990, Osc.Square, 0.4f));
            case Sfx.Merge:     return Render("merge",
                                    new Note(0.00f, 0.1f, 523, 523, Osc.Triangle, 0.6f),
                                    new Note(0.08f, 0.1f, 659, 659, Osc.Triangle, 0.6f),
                                    new Note(0.16f, 0.1f, 784, 784, Osc.Triangle, 0.6f),
                                    new Note(0.24f, 0.3f, 1047, 1047, Osc.Triangle, 0.7f));
            case Sfx.Sell:      return Render("sell", new Note(0, 0.08f, 1200, 1200, Osc.Square, 0.35f), new Note(0.08f, 0.15f, 1600, 1600, Osc.Square, 0.35f));
            case Sfx.Drop:      return Render("drop", new Note(0, 0.07f, 300, 200, Osc.Triangle, 0.6f));
            case Sfx.LifeLost:  return Render("lifelost", new Note(0, 0.3f, 300, 80, Osc.Saw, 0.6f), new Note(0, 0.2f, 200, 60, Osc.Noise, 0.4f));
            case Sfx.WaveStart: return Render("wavestart", new Note(0, 0.15f, 392, 392, Osc.Square, 0.4f), new Note(0.15f, 0.25f, 523, 523, Osc.Square, 0.45f));
            case Sfx.Win:       return Render("win",
                                    new Note(0.0f, 0.15f, 523, 523, Osc.Square, 0.45f),
                                    new Note(0.15f, 0.15f, 659, 659, Osc.Square, 0.45f),
                                    new Note(0.3f, 0.15f, 784, 784, Osc.Square, 0.45f),
                                    new Note(0.45f, 0.5f, 1047, 1047, Osc.Square, 0.5f));
            case Sfx.Lose:      return Render("lose",
                                    new Note(0.0f, 0.3f, 392, 392, Osc.Triangle, 0.6f),
                                    new Note(0.3f, 0.3f, 330, 330, Osc.Triangle, 0.6f),
                                    new Note(0.6f, 0.7f, 262, 200, Osc.Triangle, 0.6f));
            case Sfx.Upgrade:   return Render("upgrade",
                                    new Note(0.00f, 0.12f, 440, 880, Osc.Square, 0.4f),
                                    new Note(0.10f, 0.20f, 880, 1320, Osc.Triangle, 0.5f));
            case Sfx.Jackpot:   return Render("jackpot",
                                    new Note(0.00f, 0.25f, 120, 60, Osc.Noise, 0.5f),          // 쾅
                                    new Note(0.00f, 0.30f, 130, 65, Osc.Sine, 0.8f),
                                    new Note(0.10f, 0.10f, 523, 523, Osc.Square, 0.4f),        // 도미솔도 미솔
                                    new Note(0.18f, 0.10f, 659, 659, Osc.Square, 0.4f),
                                    new Note(0.26f, 0.10f, 784, 784, Osc.Square, 0.4f),
                                    new Note(0.34f, 0.10f, 1047, 1047, Osc.Square, 0.45f),
                                    new Note(0.42f, 0.10f, 1319, 1319, Osc.Square, 0.45f),
                                    new Note(0.50f, 0.90f, 1568, 1568, Osc.Square, 0.5f),
                                    new Note(0.50f, 0.90f, 1047, 1047, Osc.Triangle, 0.5f),
                                    new Note(0.55f, 0.60f, 4000, 6000, Osc.Triangle, 0.15f),  // 반짝
                                    new Note(0.75f, 0.50f, 5000, 7000, Osc.Triangle, 0.12f));
            default:            return Render("click", new Note(0, 0.04f, 1000, 800, Osc.Square, 0.3f));
        }
    }

    static AudioClip Render(string name, params Note[] notes)
    {
        float length = 0f;
        foreach (Note n in notes) length = Mathf.Max(length, n.start + n.duration);
        float[] data = new float[Mathf.CeilToInt(length * Rate) + 1];
        foreach (Note n in notes) AddNote(data, n, 0.005f, 1f);
        Normalize(data, 0.9f);
        return ToClip(name, data);
    }

    static System.Random noise = new System.Random(1234);

    // attack: 소리가 커지는 시간, decayPower: 클수록 빨리 줄어듦
    static void AddNote(float[] data, Note n, float attack, float decayPower)
    {
        int from = (int)(n.start * Rate);
        int count = (int)(n.duration * Rate);
        double phase = 0;
        for (int i = 0; i < count && from + i < data.Length; i++)
        {
            float t = (float)i / count;   // 0 → 1
            float sec = (float)i / Rate;
            float freq = Mathf.Lerp(n.freqFrom, n.freqTo, t);
            phase += freq / Rate;
            float p = (float)(phase - Math.Floor(phase));

            float s;
            switch (n.wave)
            {
                case Osc.Sine: s = Mathf.Sin(p * Mathf.PI * 2f); break;
                case Osc.Square: s = p < 0.5f ? 0.6f : -0.6f; break;
                case Osc.Triangle: s = 1f - 4f * Mathf.Abs(p - 0.5f); break;
                case Osc.Saw: s = (2f * p - 1f) * 0.6f; break;
                default: s = (float)(noise.NextDouble() * 2.0 - 1.0) * 0.7f; break;
            }

            float env = sec < attack ? sec / attack : Mathf.Pow(1f - t, decayPower);
            data[from + i] += s * env * n.volume;
        }
    }

    static void Normalize(float[] data, float peak)
    {
        float max = 0f;
        foreach (float v in data) max = Mathf.Max(max, Mathf.Abs(v));
        if (max <= peak) return;
        float k = peak / max;
        for (int i = 0; i < data.Length; i++) data[i] *= k;
    }

    static AudioClip ToClip(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // 배경음: 4개 화음(Am - F - C - G)을 도는 8초짜리 반복 곡
    static AudioClip MakeBgm()
    {
        const float beat = 0.25f;   // 8분음표 길이 (BPM 120)
        float[][] chords =
        {
            new[] { 220f, 261.6f, 329.6f },   // Am
            new[] { 174.6f, 220f, 261.6f },   // F
            new[] { 130.8f, 196f, 261.6f },   // C (낮게)
            new[] { 196f, 246.9f, 293.7f },   // G
        };
        int[] arp = { 0, 1, 2, 1, 0, 1, 2, 1 };
        float length = chords.Length * arp.Length * beat;
        float[] data = new float[Mathf.CeilToInt(length * Rate)];

        for (int c = 0; c < chords.Length; c++)
        {
            float chordStart = c * arp.Length * beat;
            float[] ch = chords[c];

            // 베이스: 한 화음에 두 번
            for (int b = 0; b < 2; b++)
                AddNote(data, new Note(chordStart + b * 4 * beat, 4 * beat * 0.95f, ch[0] / 2f, ch[0] / 2f, Osc.Triangle, 0.55f), 0.01f, 0.6f);

            // 아르페지오 (한 옥타브 위)
            for (int i = 0; i < arp.Length; i++)
            {
                float f = ch[arp[i]] * 2f;
                AddNote(data, new Note(chordStart + i * beat, beat * 0.9f, f, f, Osc.Square, 0.18f), 0.005f, 2f);
            }
        }

        // 하이햇 느낌의 짧은 잡음
        for (int i = 0; i < chords.Length * arp.Length; i++)
            AddNote(data, new Note(i * beat + beat * 0.5f, 0.03f, 8000, 8000, Osc.Noise, 0.08f), 0.001f, 3f);

        Normalize(data, 0.8f);
        return ToClip("bgm", data);
    }
}
