using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Synthesizes all sound effects and a soothing sunlit-sky ambient pad purely via PCM AudioClip.Create.
    /// Every clip has clean fade-in/out envelopes (zero clicks) and routes through a unified Music/SFX gain layer.
    /// </summary>
    public class SynthAudioManager : MonoBehaviour
    {
        public static SynthAudioManager Instance { get; private set; }

        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.55f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;

        private const int SampleRate = 44100;
        private const string PrefMusicKey = "IsoBot_MusicVol";
        private const string PrefSfxKey = "IsoBot_SfxVol";

        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private bool _isDucked;

        private AudioClip _stepClip;
        private AudioClip _pushClip;
        private AudioClip _bumpClip;
        private AudioClip _switchOnClip;
        private AudioClip _switchOffClip;
        private AudioClip _gateOpenClip;
        private AudioClip _portalUnlockClip;
        private AudioClip _fragileCrackClip;
        private AudioClip _winFanfareClip;
        private AudioClip _outOfMovesClip;
        private AudioClip _uiClickClip;
        private AudioClip _undoClip;
        private AudioClip _ambientPadClip;

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefMusicKey, musicVolume);
                ApplyVolumes();
            }
        }

        public float SfxVolume
        {
            get => sfxVolume;
            set
            {
                sfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefSfxKey, sfxVolume);
                ApplyVolumes();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            musicVolume = PlayerPrefs.GetFloat(PrefMusicKey, musicVolume);
            sfxVolume = PlayerPrefs.GetFloat(PrefSfxKey, sfxVolume);

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.playOnAwake = false;
            _ambientSource.spatialBlend = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            SynthesizeAllClips();
            _ambientSource.clip = _ambientPadClip;
            ApplyVolumes();
            _ambientSource.Play();
        }

        public void SetPausedDuck(bool ducked)
        {
            _isDucked = ducked;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float duckMult = _isDucked ? 0.5f : 1f;
            if (_ambientSource != null)
                _ambientSource.volume = musicVolume * 0.24f * duckMult;
            if (_sfxSource != null)
                _sfxSource.volume = sfxVolume;
        }

        public void PlayStep()         => PlayOneShot(_stepClip, 0.42f, Random.Range(0.93f, 1.07f));
        public void PlayPush()         => PlayOneShot(_pushClip, 0.58f, Random.Range(0.94f, 1.06f));
        public void PlayBump()         => PlayOneShot(_bumpClip, 0.55f, Random.Range(0.95f, 1.05f));
        public void PlaySwitchOn()     => PlayOneShot(_switchOnClip, 0.68f, Random.Range(0.98f, 1.04f));
        public void PlaySwitchOff()    => PlayOneShot(_switchOffClip, 0.45f, 1f);
        public void PlayGateOpen()     => PlayOneShot(_gateOpenClip, 0.62f, 1f);
        public void PlayPortalUnlock() => PlayOneShot(_portalUnlockClip, 0.72f, 1f);
        public void PlayFragileCrack() => PlayOneShot(_fragileCrackClip, 0.60f, Random.Range(0.95f, 1.05f));
        public void PlayWinFanfare()   => PlayOneShot(_winFanfareClip, 0.78f, 1f);
        public void PlayOutOfMoves()   => PlayOneShot(_outOfMovesClip, 0.65f, 1f);
        public void PlayUiClick()      => PlayOneShot(_uiClickClip, 0.48f, Random.Range(0.96f, 1.05f));
        public void PlayUndo()         => PlayOneShot(_undoClip, 0.50f, 1f);

        private void PlayOneShot(AudioClip clip, float scale, float pitch)
        {
            if (clip == null || _sfxSource == null || sfxVolume <= 0.001f) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, scale);
        }

        private void SynthesizeAllClips()
        {
            _stepClip = MakeSweep("Step", 0.075f, 340f, 510f, 0.35f, false);
            _pushClip = MakeWoodSlide("WoodPush", 0.14f);
            _bumpClip = MakeSweep("BlockedBump", 0.11f, 185f, 105f, 0.52f, true);
            _switchOnClip = MakeSweep("SwitchOn", 0.13f, 880f, 1320f, 0.55f, false);
            _switchOffClip = MakeSweep("SwitchOff", 0.10f, 660f, 440f, 0.35f, false);
            _gateOpenClip = MakeGateSlide("GateOpen", 0.32f);
            _portalUnlockClip = MakeChordArp("PortalUnlock", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.085f, 0.45f);
            _fragileCrackClip = MakeStoneCrack("FragileCrack", 0.24f);
            _winFanfareClip = MakeChordArp("WinFanfare", new[] { 523.25f, 659.25f, 783.99f, 987.77f, 1046.5f }, 0.095f, 0.55f);
            _outOfMovesClip = MakeChordArp("OutOfMoves", new[] { 392.0f, 349.23f, 311.13f }, 0.13f, 0.35f);
            _uiClickClip = MakeUiClick("UiClick", 0.025f);
            _undoClip = MakeSweep("Undo", 0.09f, 620f, 420f, 0.40f, false);
            _ambientPadClip = MakeSkyAmbientPad("SkyAmbient", 6.0f);
        }

        private static AudioClip MakeSweep(string name, float dur, float fStart, float fEnd, float amp, bool squareMix)
        {
            int n = Mathf.Max(128, Mathf.RoundToInt(SampleRate * dur));
            float[] data = new float[n];
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = Mathf.Lerp(fStart, fEnd, Ease.OutCubic(t));
                phase += 2.0 * System.Math.PI * freq / SampleRate;
                float s = Mathf.Sin((float)phase);
                if (squareMix) s = s * 0.65f + Mathf.Sign(s) * 0.22f;
                float env = FadeEnvelope(i, n, 0.005f) * Mathf.Pow(1f - t, 1.35f);
                data[i] = s * env * amp;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeWoodSlide(string name, float dur)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[n];
            var rng = new System.Random(101);
            float lp = 0f;
            double thudPhase = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.84f + white * 0.16f;
                thudPhase += 2.0 * System.Math.PI * Mathf.Lerp(150f, 82f, t) / SampleRate;
                float thud = Mathf.Sin((float)thudPhase) * Mathf.Pow(1f - t, 2.2f) * 0.45f;
                float scrape = lp * Mathf.Sin(t * Mathf.PI) * 0.55f;
                data[i] = (thud + scrape) * FadeEnvelope(i, n, 0.005f) * 0.72f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeGateSlide(string name, float dur)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[n];
            var rng = new System.Random(303);
            float lp = 0f;
            double humPhase = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.90f + white * 0.10f;
                humPhase += 2.0 * System.Math.PI * Mathf.Lerp(110f, 165f, t) / SampleRate;
                float servo = Mathf.Sin((float)humPhase) * 0.28f;
                float clunk = (t > 0.78f) ? Mathf.Sin((t - 0.78f) * 900f) * Mathf.Exp(-(t - 0.78f) * 28f) * 0.35f : 0f;
                data[i] = (lp * 0.48f + servo + clunk) * FadeEnvelope(i, n, 0.008f) * 0.65f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeStoneCrack(string name, float dur)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[n];
            var rng = new System.Random(707);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.72f + white * 0.28f;
                float burst1 = Mathf.Exp(-t * 24f);
                float burst2 = t > 0.30f ? Mathf.Exp(-(t - 0.30f) * 18f) * 0.7f : 0f;
                float burst3 = t > 0.58f ? Mathf.Exp(-(t - 0.58f) * 22f) * 0.45f : 0f;
                data[i] = lp * (burst1 + burst2 + burst3) * FadeEnvelope(i, n, 0.004f) * 0.75f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeChordArp(string name, float[] notes, float stepDur, float tailDur)
        {
            float totalDur = notes.Length * stepDur + tailDur;
            int n = Mathf.RoundToInt(SampleRate * totalDur);
            float[] data = new float[n];

            for (int k = 0; k < notes.Length; k++)
            {
                int startSample = Mathf.RoundToInt(k * stepDur * SampleRate);
                int noteLen = Mathf.RoundToInt((tailDur + 0.12f) * SampleRate);
                float freq = notes[k];
                for (int j = 0; j < noteLen && (startSample + j) < n; j++)
                {
                    float u = j / (float)noteLen;
                    float time = j / (float)SampleRate;
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * time) * 0.75f
                               + Mathf.Sin(2f * Mathf.PI * freq * 2f * time) * 0.18f;
                    float env = Mathf.Min(1f, j / (SampleRate * 0.008f)) * Mathf.Pow(1f - u, 1.8f);
                    data[startSample + j] += wave * env * 0.26f;
                }
            }

            for (int i = 0; i < n; i++)
                data[i] = Mathf.Clamp(data[i] * FadeEnvelope(i, n, 0.005f), -0.95f, 0.95f);

            return BuildClip(name, data);
        }

        private static AudioClip MakeUiClick(string name, float dur)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[n];
            var rng = new System.Random(55);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.6f + white * 0.4f;
                float tone = Mathf.Sin(2f * Mathf.PI * 1100f * (i / (float)SampleRate)) * 0.4f;
                data[i] = (lp * 0.5f + tone) * Mathf.Pow(1f - t, 2.5f) * FadeEnvelope(i, n, 0.002f) * 0.55f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeSkyAmbientPad(string name, float dur)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[n];
            // Seamless integer-cycle harmonics of Cmaj7 airy sunlit pad + soft breeze
            float[] freqs = { 130.0f, 195.0f, 260.0f, 325.0f, 390.0f }; // exact integer cycles over 6s!
            var rng = new System.Random(909);
            float brown = 0f;

            for (int i = 0; i < n; i++)
            {
                float time = i / (float)SampleRate;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * time / dur);
                float pad = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float w = (f == 0 ? 0.22f : (f < 3 ? 0.16f : 0.10f));
                    pad += Mathf.Sin(2f * Mathf.PI * freqs[f] * time) * w;
                }
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.992f + white * 0.018f, -0.3f, 0.3f);
                data[i] = (pad * swell * 0.45f + brown * 0.22f);
            }
            return BuildClip(name, data);
        }

        private static float FadeEnvelope(int sample, int total, float fadeSeconds)
        {
            int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * fadeSeconds));
            float fi = Mathf.Clamp01(sample / (float)fadeSamples);
            float fo = Mathf.Clamp01((total - 1 - sample) / (float)fadeSamples);
            return Mathf.Min(fi, fo);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
