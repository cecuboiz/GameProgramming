using UnityEngine;

// Sound effects, synthesized in code (no audio files needed).
// Any sound can be replaced by dropping a real AudioClip into its slot in the Inspector.
public class SoundFX : MonoBehaviour
{
    // New sounds go at the end: monsters store their death sound as a number.
    public enum Sound { Shoot, Hit, Coin, DeathBlue, DeathRed, PlayerDie, Click, Hurt, LevelUp, Fire, Ice, Zap, Poison, BossRoar, Block,
                       CarDoor, Crash, Explosion, ZombieGroan }

    public static SoundFX Instance { get; private set; }

    [Range(0f, 1f)] public float volume = 0.7f;

    [Header("Optional: real clips replace the synthesized ones")]
    public AudioClip shoot;
    public AudioClip hit;
    public AudioClip coin;
    public AudioClip deathBlue;
    public AudioClip deathRed;
    public AudioClip playerDie;
    public AudioClip click;
    public AudioClip hurt;
    public AudioClip levelUp;
    public AudioClip fire;
    public AudioClip ice;
    public AudioClip zap;
    public AudioClip poison;
    public AudioClip bossRoar;
    public AudioClip block;
    public AudioClip carDoor;     // #29
    public AudioClip crash;
    public AudioClip explosion;
    public AudioClip zombieGroan; // zombies

    const int Voices = 10;            // how many sounds can overlap
    const float MinRepeat = 0.035f;   // same sound at most every 35 ms (many hits at once)
    const int Rate = 44100;

    AudioSource[] voices;
    int nextVoice;
    AudioClip[] clips;
    float[] lastPlayed;

    void Awake()
    {
        Instance = this;
        AudioListener.volume = PlayerPrefs.GetFloat("volume", 1f); // from the Settings menu

        voices = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0f;
        }

        clips = new[]
        {
            shoot != null ? shoot : Sweep("Shoot", 0.09f, 900f, 320f, Wave.Square, 0.05f, 0.30f),
            hit != null ? hit : Sweep("Hit", 0.07f, 240f, 110f, Wave.Sine, 0.55f, 0.55f),
            coin != null ? coin : CoinChime(),
            deathBlue != null ? deathBlue : Sweep("DeathBlue", 0.22f, 560f, 140f, Wave.Triangle, 0.15f, 0.6f),
            deathRed != null ? deathRed : Sweep("DeathRed", 0.32f, 400f, 80f, Wave.Square, 0.25f, 0.45f),
            playerDie != null ? playerDie : Sweep("PlayerDie", 0.8f, 460f, 60f, Wave.Triangle, 0.05f, 0.7f, vibrato: 9f),
            click != null ? click : Sweep("Click", 0.045f, 1300f, 900f, Wave.Sine, 0f, 0.35f),
            hurt != null ? hurt : Sweep("Hurt", 0.28f, 320f, 140f, Wave.Square, 0.2f, 0.5f, vibrato: 30f),
            levelUp != null ? levelUp : Notes("LevelUp", new[] { 523.25f, 659.25f, 783.99f, 1046.5f },   // C5 E5 G5 C6
                                              new[] { 0.08f, 0.08f, 0.08f, 0.4f }, 0.35f),
            fire != null ? fire : Sweep("Fire", 0.3f, 180f, 50f, Wave.Sine, 0.75f, 0.6f),                 // boom
            ice != null ? ice : Notes("Ice", new[] { 2093f, 2637f }, new[] { 0.05f, 0.14f }, 0.22f),       // crystal tink
            zap != null ? zap : Sweep("Zap", 0.14f, 1800f, 600f, Wave.Square, 0.35f, 0.28f, vibrato: 60f),  // buzz
            poison != null ? poison : Sweep("Poison", 0.18f, 260f, 420f, Wave.Sine, 0.1f, 0.4f, vibrato: 25f), // bubble
            bossRoar != null ? bossRoar : Sweep("BossRoar", 0.9f, 150f, 55f, Wave.Square, 0.45f, 0.6f, vibrato: 14f), // growl
            block != null ? block : Sweep("Block", 0.09f, 2400f, 1700f, Wave.Square, 0.15f, 0.22f),              // shell clink
            carDoor != null ? carDoor : Sweep("CarDoor", 0.12f, 140f, 70f, Wave.Square, 0.5f, 0.5f),              // thunk
            crash != null ? crash : Sweep("Crash", 0.35f, 300f, 60f, Wave.Square, 0.8f, 0.55f),                  // metal bang
            explosion != null ? explosion : Sweep("Explosion", 1.1f, 120f, 30f, Wave.Sine, 0.85f, 0.75f),        // big boom
            zombieGroan != null ? zombieGroan : Sweep("ZombieGroan", 0.95f, 118f, 72f, Wave.Triangle, 0.3f, 0.55f, vibrato: 6f), // "uuurgh"
        };
        lastPlayed = new float[clips.Length];
        for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -1f;
    }

    public static void Play(Sound sound, float pitchJitter = 0.08f)
    {
        if (Instance != null) Instance.PlayInternal(sound, pitchJitter);
    }

    void PlayInternal(Sound sound, float pitchJitter)
    {
        int index = (int)sound;
        if (Time.unscaledTime - lastPlayed[index] < MinRepeat) return;
        lastPlayed[index] = Time.unscaledTime;

        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.clip = clips[index];
        voice.volume = volume;
        voice.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        voice.Play();
    }

    // ------------------------------------------------------------------ synthesis

    static AudioClip engineLoop;

    // A rumbling engine that loops without a click; the car changes its pitch with the speed (#29).
    public static AudioClip EngineLoop()
    {
        if (engineLoop != null) return engineLoop;
        int period = Mathf.RoundToInt(Rate / 55f);     // samples per wave (~55 Hz)
        int count = period * 20;                         // exactly 20 waves: loops cleanly
        float[] data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float phase = 2f * Mathf.PI * i / period;
            float s = Mathf.Sin(phase) * 0.5f + Mathf.Sin(phase * 2f) * 0.3f + Mathf.Sin(phase * 3f) * 0.15f;
            float pulse = 0.75f + 0.25f * Mathf.Sin(phase * 0.5f);   // "brum-brum"
            data[i] = s * pulse * 0.5f;
        }
        engineLoop = MakeClip("Engine", data);
        return engineLoop;
    }

    enum Wave { Sine, Square, Triangle }

    static float Oscillator(Wave wave, float phase)
    {
        float s = Mathf.Sin(phase);
        switch (wave)
        {
            case Wave.Square: return s >= 0 ? 0.6f : -0.6f;
            case Wave.Triangle: return Mathf.Asin(s) * (2f / Mathf.PI);
            default: return s;
        }
    }

    // A tone sliding from startHz to endHz, mixed with some noise, fading out.
    static AudioClip Sweep(string name, float duration, float startHz, float endHz, Wave wave,
                           float noise, float gain, float vibrato = 0f)
    {
        int count = Mathf.CeilToInt(duration * Rate);
        float[] data = new float[count];
        var random = new System.Random(name.GetHashCode());
        float phase = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;                                    // 0..1
            float freq = Mathf.Lerp(startHz, endHz, t * t * (3f - 2f * t)); // smooth slide
            if (vibrato > 0f) freq *= 1f + 0.04f * Mathf.Sin(i / (float)Rate * vibrato * Mathf.PI * 2f);
            phase += 2f * Mathf.PI * freq / Rate;

            float tone = Oscillator(wave, phase);
            float n = (float)(random.NextDouble() * 2.0 - 1.0);
            float sample = Mathf.Lerp(tone, n, noise);

            data[i] = sample * Envelope(i, count) * gain;
        }
        return MakeClip(name, data);
    }

    // Two bright notes going up, with a soft overtone: "ding-ding".
    static AudioClip CoinChime()
    {
        return Notes("Coin", new[] { 1046.5f, 1568f }, new[] { 0.06f, 0.18f }, 0.4f);   // C6, G6
    }

    // A short melody: each note is a sine with a soft overtone and its own fade.
    static AudioClip Notes(string name, float[] notes, float[] lengths, float gain)
    {
        float seconds = 0f;
        foreach (float l in lengths) seconds += l;
        int total = Mathf.CeilToInt(seconds * Rate);
        float[] data = new float[total];

        int offset = 0;
        for (int n = 0; n < notes.Length; n++)
        {
            int count = Mathf.CeilToInt(lengths[n] * Rate);
            float phase = 0f;
            for (int i = 0; i < count && offset + i < total; i++)
            {
                phase += 2f * Mathf.PI * notes[n] / Rate;
                float sample = Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.2f;
                data[offset + i] = sample * Envelope(i, count) * gain;
            }
            offset += count;
        }
        return MakeClip(name, data);
    }

    // Very short attack, then a smooth fade so there are no clicks.
    static float Envelope(int i, int count)
    {
        float attack = Mathf.Min(1f, i / (Rate * 0.004f));
        float t = (float)i / count;
        float release = (1f - t) * (1f - t);
        return attack * release;
    }

    static AudioClip MakeClip(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
