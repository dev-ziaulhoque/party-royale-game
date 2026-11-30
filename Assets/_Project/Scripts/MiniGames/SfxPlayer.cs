using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Sound effects and the music hook. Clips are synthesized once (no audio files to ship); the Sound
    /// setting mutes everything through AudioListener.volume. Call <see cref="Sfx.Play"/> from anywhere.
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        const int Voices = 8;
        const int SampleRate = 22050;

        AudioSource[] voices;
        AudioSource music;
        AudioClip[] clips;
        int next;

        public static SfxPlayer Instance { get; private set; }

        public static SfxPlayer Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SfxPlayer>();
            Instance.Build();
            return Instance;
        }

        void Build()
        {
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
            }
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0.4f;
            var ids = (SfxId[])System.Enum.GetValues(typeof(SfxId));
            clips = new AudioClip[ids.Length];
            foreach (var id in ids) clips[(int)id] = Synthesize(SfxDefs.Of(id), id.ToString());
        }

        /// <summary>Background music hook: assign a looping clip (or null to stop). No music ships in the base game.</summary>
        public void SetMusic(AudioClip clip)
        {
            music.Stop();
            music.clip = clip;
            if (clip != null) music.Play();
        }

        public void Play(SfxId id)
        {
            if (clips == null) return;
            var v = voices[next];
            next = (next + 1) % Voices;
            v.PlayOneShot(clips[(int)id]);
        }

        static AudioClip Synthesize(SfxDefs.Def d, string name)
        {
            int n = Mathf.Max(1, (int)(d.Duration * SampleRate));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float phase = (t * d.Freq) % 1f;
                float s = d.Wave == SfxDefs.Wave.Square ? (phase < 0.5f ? 1f : -1f)
                        : d.Wave == SfxDefs.Wave.Saw ? 2f * phase - 1f
                        : Mathf.Sin(2f * Mathf.PI * phase);
                float env = Mathf.Pow(1f - (float)i / n, 2f); // exponential-ish decay like the prototype
                data[i] = s * env * d.Volume * 0.35f;
            }
            var clip = AudioClip.Create("sfx_" + name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    /// <summary>Static entry point: <c>Sfx.Play(SfxId.Boost)</c>.</summary>
    public static class Sfx
    {
        public static void Play(SfxId id)
        {
            if (!Application.isPlaying) return;
            SfxPlayer.Ensure().Play(id);
        }
    }
}
