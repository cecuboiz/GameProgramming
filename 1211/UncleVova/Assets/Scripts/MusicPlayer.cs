using System.Collections.Generic;
using UnityEngine;

// Background music, composed and synthesized in code (no audio files).
// Menu: calm (92 BPM, soft pad + arpeggio). Game: upbeat (128 BPM, bass + arpeggio + drums).
// Drop a real AudioClip into Override Clip to use your own music instead.
public class MusicPlayer : MonoBehaviour
{
    public enum Track { Menu, Game }

    public static MusicPlayer Instance { get; private set; }

    public Track track = Track.Game;
    public AudioClip overrideClip;
    [Range(0f, 1f)] public float volume = 0.35f;
    public float fadeSpeed = 1.2f;

    static readonly Dictionary<Track, AudioClip> cache = new Dictionary<Track, AudioClip>();
    AudioSource source;
    float targetVolume;

    void Awake()
    {
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.clip = overrideClip != null ? overrideClip : GetTrack(track);
        source.volume = 0f;          // fade in
        targetVolume = volume;
        source.Play();
    }

    void Update()
    {
        source.volume = Mathf.MoveTowards(source.volume, targetVolume, fadeSpeed * Time.unscaledDeltaTime);
    }

    // 1 = normal, 0 = silent (e.g. fade out on game over or when leaving the menu).
    public static void FadeTo(float fraction)
    {
        if (Instance != null) Instance.targetVolume = Instance.volume * fraction;
    }

    static AudioClip GetTrack(Track t)
    {
        if (!cache.TryGetValue(t, out AudioClip clip) || clip == null)
        {
            clip = Compose(t);
            cache[t] = clip;
        }
        return clip;
    }

    // ------------------------------------------------------------------ composition

    const int Rate = 44100;

    static readonly int[][] GameChords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 60, 64 }, new[] { 55, 59, 62 } }; // Am F C G
    static readonly int[] GameBass = { 45, 41, 48, 43 };
    static readonly int[][] MenuChords = { new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 } }; // C Am F G
    static readonly int[] MenuBass = { 48, 45, 41, 43 };

    static AudioClip Compose(Track t)
    {
        bool game = t == Track.Game;
        float bpm = game ? 128f : 92f;
        const int bars = 16;
        float beat = 60f / bpm;
        float bar = beat * 4f;
        float[] mix = new float[Mathf.RoundToInt(bars * bar * Rate)];
        var random = new System.Random(game ? 7 : 3);

        int[][] chords = game ? GameChords : MenuChords;
        int[] bassNotes = game ? GameBass : MenuBass;

        for (int b = 0; b < bars; b++)
        {
            float barStart = b * bar;
            int[] chord = chords[b % 4];
            int root = bassNotes[b % 4];
            bool secondHalf = b >= bars / 2;

            if (game)
            {
                // Bass: driving eighth notes with octave jumps.
                int[] bassPattern = { 0, 0, 12, 0, 0, 12, 0, 7 };
                for (int i = 0; i < 8; i++)
                    Tone(mix, barStart + i * beat / 2f, beat / 2f * 0.9f, Midi(root + bassPattern[i]), Wave.Pulse50, 0.16f, 0.005f, 1.5f);

                // Arpeggio: sixteenth notes, one octave higher in the second half.
                int[] arp = { 0, 1, 2, 1 };
                int lift = secondHalf ? 24 : 12;
                for (int i = 0; i < 16; i++)
                    Tone(mix, barStart + i * beat / 4f, beat / 4f * 0.8f, Midi(chord[arp[i % 4]] + lift), Wave.Pulse25, 0.055f, 0.003f, 2f);

                // Drums: kick on every beat, snare on 2 and 4, hi-hat on the off-beats.
                for (int i = 0; i < 4; i++)
                {
                    Kick(mix, barStart + i * beat, 0.45f);
                    if (i % 2 == 1) Noise(mix, random, barStart + i * beat, 0.12f, 0.16f, false);
                    Noise(mix, random, barStart + i * beat + beat / 2f, 0.03f, 0.05f, true);
                }
            }
            else
            {
                // Soft pad: the whole chord held for the bar.
                foreach (int note in chord)
                    Tone(mix, barStart, bar, Midi(note), Wave.Sine, 0.045f, 0.4f, 0.6f);

                // Bass: half notes.
                Tone(mix, barStart, bar / 2f * 0.95f, Midi(root), Wave.Triangle, 0.18f, 0.01f, 1f);
                Tone(mix, barStart + bar / 2f, bar / 2f * 0.95f, Midi(root + 7), Wave.Triangle, 0.15f, 0.01f, 1f);

                // Gentle arpeggio in eighth notes.
                int[] arp = { 0, 1, 2, 1, 0, 2, 1, 2 };
                int lift = secondHalf ? 24 : 12;
                for (int i = 0; i < 8; i++)
                    Tone(mix, barStart + i * beat / 2f, beat / 2f * 0.9f, Midi(chord[arp[i]] + lift), Wave.Triangle, 0.07f, 0.005f, 2.5f);

                // Soft kick on 1 and 3, light shaker.
                Kick(mix, barStart, 0.22f);
                Kick(mix, barStart + 2f * beat, 0.18f);
                for (int i = 0; i < 8; i++)
                    Noise(mix, random, barStart + i * beat / 2f, 0.025f, 0.025f, true);
            }
        }

        // Gentle limiter so nothing clips.
        for (int i = 0; i < mix.Length; i++)
            mix[i] = (float)System.Math.Tanh(mix[i] * 1.3f) * 0.8f;

        AudioClip clip = AudioClip.Create(game ? "Music_Game" : "Music_Menu", mix.Length, 1, Rate, false);
        clip.SetData(mix, 0);
        return clip;
    }

    enum Wave { Sine, Triangle, Pulse50, Pulse25 }

    static float Midi(int note)
    {
        return 440f * Mathf.Pow(2f, (note - 69) / 12f);
    }

    // One note added into the mix. decay: higher = shorter, plucky sound.
    static void Tone(float[] mix, float start, float duration, float freq, Wave wave, float gain, float attack, float decay)
    {
        int first = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(duration * Rate);
        int attackSamples = Mathf.Max(1, Mathf.RoundToInt(attack * Rate));
        float phase = 0f;
        float step = freq / Rate;

        for (int i = 0; i < count && first + i < mix.Length; i++)
        {
            phase += step;
            phase -= Mathf.Floor(phase);   // 0..1
            float s;
            switch (wave)
            {
                case Wave.Triangle: s = 4f * Mathf.Abs(phase - 0.5f) - 1f; break;
                case Wave.Pulse50: s = phase < 0.5f ? 0.7f : -0.7f; break;
                case Wave.Pulse25: s = phase < 0.25f ? 0.7f : -0.7f; break;
                default: s = Mathf.Sin(phase * 2f * Mathf.PI); break;
            }
            float t = (float)i / count;
            float env = Mathf.Min(1f, (float)i / attackSamples) * Mathf.Pow(1f - t, decay);
            mix[first + i] += s * env * gain;
        }
    }

    // Kick drum: a sine that drops quickly from 150 Hz to 45 Hz.
    static void Kick(float[] mix, float start, float gain)
    {
        int first = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(0.14f * Rate);
        float phase = 0f;
        for (int i = 0; i < count && first + i < mix.Length; i++)
        {
            float t = (float)i / count;
            float freq = Mathf.Lerp(150f, 45f, Mathf.Sqrt(t));
            phase += 2f * Mathf.PI * freq / Rate;
            mix[first + i] += Mathf.Sin(phase) * (1f - t) * (1f - t) * gain;
        }
    }

    // Snare (bright = false) or hi-hat / shaker (bright = true) from white noise.
    static void Noise(float[] mix, System.Random random, float start, float duration, float gain, bool bright)
    {
        int first = Mathf.RoundToInt(start * Rate);
        int count = Mathf.RoundToInt(duration * Rate);
        float previous = 0f;
        for (int i = 0; i < count && first + i < mix.Length; i++)
        {
            float n = (float)(random.NextDouble() * 2.0 - 1.0);
            float s = bright ? n - previous : n;   // difference = crude high-pass, sounds thinner
            previous = n;
            float t = (float)i / count;
            mix[first + i] += s * (1f - t) * (1f - t) * gain;
        }
    }
}
