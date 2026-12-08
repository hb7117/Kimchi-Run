using UnityEngine;

// Generates lightweight arcade-style music and impact SFX at runtime.
public class GameAudio : MonoBehaviour
{
    private static GameAudio instance;

    [Range(0f, 1f)] public float musicVolume = 0.2f;
    [Range(0f, 1f)] public float damageVolume = 0.65f;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioClip damageClip;

    public static void EnsureCreated()
    {
        if (instance != null) return;

        GameObject audioObject = new GameObject("Game Audio");
        audioObject.AddComponent<GameAudio>();
    }

    public static void PlayDamage()
    {
        if (instance != null && instance.sfxSource != null && instance.damageClip != null)
            instance.sfxSource.PlayOneShot(instance.damageClip, instance.damageVolume);
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.volume = 1f;

        damageClip = CreateDamageClip();
        musicSource.clip = CreateBackgroundMusic();
        musicSource.Play();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    AudioClip CreateDamageClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.24f;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float normalized = t / duration;
            float envelope = Mathf.Pow(1f - normalized, 3f);
            float frequency = Mathf.Lerp(125f, 48f, normalized);
            float thump = Mathf.Sin(2f * Mathf.PI * frequency * t);
            float click = Mathf.Sin(2f * Mathf.PI * 720f * t) * Mathf.Exp(-t * 65f);
            float grit = Mathf.Sin(2f * Mathf.PI * 1730f * t) * Mathf.Exp(-t * 90f);
            samples[i] = (thump * 0.78f + click * 0.18f + grit * 0.04f) * envelope * 0.8f;
        }

        AudioClip clip = AudioClip.Create("Damage Thump", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateBackgroundMusic()
    {
        const int sampleRate = 44100;
        const float bpm = 112f;
        const float beatDuration = 60f / bpm;
        const int beats = 16;
        int count = Mathf.CeilToInt(sampleRate * beatDuration * beats);
        float[] samples = new float[count];

        // Four-bar, upbeat chiptune loop in C major.
        int[] melody = { 72, 76, 79, 76, 74, 77, 81, 77, 72, 76, 79, 84, 83, 79, 76, 74 };
        int[] bass = { 48, 48, 55, 55, 53, 53, 60, 60, 48, 48, 55, 55, 43, 43, 50, 50 };

        for (int i = 0; i < count; i++)
        {
            float time = i / (float)sampleRate;
            float beatPosition = time / beatDuration;
            int beatIndex = Mathf.Min(beats - 1, Mathf.FloorToInt(beatPosition));
            float beatPhase = beatPosition - beatIndex;

            float melodyFrequency = MidiToFrequency(melody[beatIndex]);
            float bassFrequency = MidiToFrequency(bass[beatIndex]);

            float attack = Mathf.Clamp01(beatPhase / 0.035f);
            float release = Mathf.Clamp01((1f - beatPhase) / 0.13f);
            float noteEnvelope = Mathf.Min(attack, release);

            float melodyWave = Mathf.Sin(2f * Mathf.PI * melodyFrequency * time);
            melodyWave += 0.22f * Mathf.Sin(2f * Mathf.PI * melodyFrequency * 2f * time);
            float bassWave = Mathf.Sin(2f * Mathf.PI * bassFrequency * time);

            // A quiet off-beat pulse gives the runner track a steady arcade rhythm.
            float pulse = Mathf.Sin(2f * Mathf.PI * 110f * time);
            float pulseEnvelope = Mathf.Pow(Mathf.Clamp01(1f - beatPhase), 5f);

            float fadeIn = Mathf.Clamp01(time / 0.08f);
            float fadeOut = Mathf.Clamp01((count / (float)sampleRate - time) / 0.08f);
            float loopFade = Mathf.Min(fadeIn, fadeOut);

            samples[i] = (melodyWave * noteEnvelope * 0.19f +
                          bassWave * 0.12f +
                          pulse * pulseEnvelope * 0.025f) * loopFade;
        }

        AudioClip clip = AudioClip.Create("Kimchi Run Arcade BGM", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    float MidiToFrequency(int midiNote)
    {
        return 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
    }
}