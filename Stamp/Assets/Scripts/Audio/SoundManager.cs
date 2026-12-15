using System.Collections;
using UnityEngine;

namespace StampGame.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public class SoundManager : MonoBehaviour
    {
        [Header("Optional Custom SFX Clips (leave empty for built-in procedural SFX)")]
        [SerializeField] private AudioClip stampClip;
        [SerializeField] private AudioClip undoClip;
        [SerializeField] private AudioClip winClip;

        [Header("Background Music (leave clip empty for built-in ambient loop)")]
        [SerializeField] private bool playBackgroundMusic = true;
        [SerializeField] private AudioClip backgroundMusicClip;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.24f;
        [SerializeField] private float musicFadeInDuration = 0.8f;

        [Header("SFX Volume")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private Coroutine _musicFadeCoroutine;
        private bool _muted;
        private bool _pausedForAd;
        private bool _isMusicPaused;

        public bool IsMuted => _muted;

        private void Awake()
        {
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            if (stampClip == null) stampClip = GenerateStampClip();
            if (undoClip == null) undoClip = GenerateUndoClip();
            if (winClip == null) winClip = GenerateWinClip();

            InitializeMusicSource();
        }

        private void Start()
        {
            RefreshMusicPlayback(fadeIn: true);
        }

        private void InitializeMusicSource()
        {
            if (!playBackgroundMusic)
                return;

            if (backgroundMusicClip == null)
                backgroundMusicClip = GenerateAmbientMusicClip();

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.clip = backgroundMusicClip;
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.ignoreListenerPause = false;
            _musicSource.volume = 0f;
            _musicSource.mute = _muted;
        }

        public void SetMuted(bool muted)
        {
            _muted = muted;
            if (_musicSource != null)
                _musicSource.mute = _muted;

            RefreshMusicPlayback(fadeIn: !_muted);
        }

        public void SetPausedForAd(bool paused)
        {
            _pausedForAd = paused;
            if (_musicSource == null)
                return;

            if (_pausedForAd)
            {
                if (_musicFadeCoroutine != null)
                {
                    StopCoroutine(_musicFadeCoroutine);
                    _musicFadeCoroutine = null;
                }
                if (_musicSource.isPlaying)
                {
                    _musicSource.Pause();
                    _isMusicPaused = true;
                }
            }
            else
            {
                RefreshMusicPlayback(fadeIn: true);
            }
        }

        private void RefreshMusicPlayback(bool fadeIn)
        {
            if (!playBackgroundMusic || _musicSource == null || _musicSource.clip == null)
                return;

            if (_muted || _pausedForAd)
            {
                if (_musicSource.isPlaying)
                {
                    _musicSource.Pause();
                    _isMusicPaused = true;
                }
                return;
            }

            if (!_musicSource.isPlaying)
            {
                if (_isMusicPaused)
                {
                    _musicSource.UnPause();
                    _isMusicPaused = false;
                }

                if (!_musicSource.isPlaying)
                    _musicSource.Play();
            }

            if (fadeIn && musicFadeInDuration > 0.01f && gameObject.activeInHierarchy)
            {
                if (_musicFadeCoroutine != null)
                    StopCoroutine(_musicFadeCoroutine);
                _musicFadeCoroutine = StartCoroutine(FadeMusicVolume(musicVolume, musicFadeInDuration));
            }
            else
            {
                _musicSource.volume = musicVolume;
            }
        }

        private IEnumerator FadeMusicVolume(float targetVolume, float duration)
        {
            float startVolume = _musicSource != null ? _musicSource.volume : 0f;
            float elapsed = 0f;

            while (elapsed < duration && _musicSource != null && !_muted && !_pausedForAd)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float eased = u * u * (3f - 2f * u);
                _musicSource.volume = Mathf.Lerp(startVolume, targetVolume, eased);
                yield return null;
            }

            if (_musicSource != null && !_muted && !_pausedForAd)
                _musicSource.volume = targetVolume;

            _musicFadeCoroutine = null;
        }

        public void PlayStamp()
        {
            if (_muted || _sfxSource == null || stampClip == null) return;
            _sfxSource.pitch = Random.Range(0.95f, 1.06f);
            _sfxSource.PlayOneShot(stampClip, sfxVolume);
        }

        public void PlayUndo()
        {
            if (_muted || _sfxSource == null || undoClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(undoClip, sfxVolume * 0.7f);
        }

        public void PlayWin()
        {
            if (_muted || _sfxSource == null || winClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(winClip, sfxVolume);
        }

        private static AudioClip GenerateAmbientMusicClip()
        {
            const int sampleRate = 22050;
            const float barDuration = 4.0f;
            const int barCount = 4;
            float totalDuration = barDuration * barCount; // 16s seamless loop
            int totalSamples = Mathf.CeilToInt(sampleRate * totalDuration);
            float[] data = new float[totalSamples];

            // Relaxing Cmaj7 -> Am9 -> Fmaj7 -> G6 chord pads (fundamental + warm 5th)
            float[][] padChords =
            {
                new[] { 130.81f, 196.00f, 246.94f, 329.63f }, // Cmaj7
                new[] { 110.00f, 196.00f, 246.94f, 329.63f }, // Am9
                new[] {  87.31f, 174.61f, 220.00f, 329.63f }, // Fmaj7
                new[] {  98.00f, 196.00f, 246.94f, 329.63f }  // G6
            };

            // Gentle kalimba/marimba ostinato notes per bar (16th-note calm spacing: 0.5s each)
            float[][] melodyBars =
            {
                new[] { 523.25f, 659.25f, 783.99f, 659.25f, 493.88f, 659.25f, 783.99f, 987.77f },
                new[] { 440.00f, 659.25f, 783.99f, 659.25f, 493.88f, 659.25f, 783.99f, 659.25f },
                new[] { 349.23f, 523.25f, 659.25f, 523.25f, 440.00f, 523.25f, 659.25f, 880.00f },
                new[] { 392.00f, 587.33f, 659.25f, 587.33f, 493.88f, 587.33f, 783.99f, 659.25f }
            };

            int barSamples = Mathf.CeilToInt(sampleRate * barDuration);

            // Soft evolving harmonic pad per bar with smooth crossfades
            for (int b = 0; b < barCount; b++)
            {
                float[] chord = padChords[b];
                int barStart = b * barSamples;

                for (int i = 0; i < barSamples; i++)
                {
                    int idx = (barStart + i) % totalSamples;
                    float localT = (float)i / sampleRate;
                    float u = localT / barDuration;

                    // Raised-cosine crossfade between bars prevents seams
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
                    env = Mathf.Pow(env, 0.55f);

                    float pad = 0f;
                    for (int c = 0; c < chord.Length; c++)
                    {
                        float quantizedFreq = Mathf.Round(chord[c] * totalDuration) / totalDuration;
                        float globalT = (float)idx / sampleRate;
                        pad += Mathf.Sin(2f * Mathf.PI * quantizedFreq * globalT);
                        pad += 0.14f * Mathf.Sin(4f * Mathf.PI * quantizedFreq * globalT);
                    }

                    float lfo = 0.88f + 0.12f * Mathf.Sin(2f * Mathf.PI * (2f / totalDuration) * ((float)idx / sampleRate));
                    data[idx] += (pad / chord.Length) * env * lfo * 0.28f;
                }
            }

            // Gentle plucked kalimba notes wrapped cyclically so tails never click at loop end
            const float stepDur = 0.5f;
            const float noteDecayDur = 1.15f;
            int noteLen = Mathf.CeilToInt(sampleRate * noteDecayDur);

            for (int b = 0; b < barCount; b++)
            {
                float[] notes = melodyBars[b];
                for (int n = 0; n < notes.Length; n++)
                {
                    // Subtle rhythmic breathing (play 6 of 8 slots lightly)
                    if (n == 3 || n == 7)
                        continue;

                    int startIdx = Mathf.FloorToInt((b * barDuration + n * stepDur) * sampleRate);
                    float freq = notes[n];

                    for (int j = 0; j < noteLen; j++)
                    {
                        float t = (float)j / sampleRate;
                        float u = t / noteDecayDur;
                        float attack = Mathf.Clamp01(t / 0.018f);
                        float decay = Mathf.Exp(-u * 4.2f);
                        float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.82f
                                   + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.18f * Mathf.Exp(-u * 8f);

                        int targetIdx = (startIdx + j) % totalSamples;
                        data[targetIdx] += tone * attack * decay * 0.16f;
                    }
                }
            }

            for (int i = 0; i < totalSamples; i++)
                data[i] = Mathf.Clamp(data[i], -0.85f, 0.85f);

            AudioClip clip = AudioClip.Create("StampAmbientBGM", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateStampClip()
        {
            const int sampleRate = 44100;
            const float duration = 0.095f;
            int length = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float u = t / duration;
                float env = Mathf.Exp(-u * 6.5f);
                float freq = Mathf.Lerp(210f, 78f, u);
                float body = Mathf.Sin(2f * Mathf.PI * freq * t);
                float click = u < 0.08f ? Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.35f : 0f;
                data[i] = (body * 0.75f + click) * env * 0.65f;
            }

            AudioClip clip = AudioClip.Create("StampSFX", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateUndoClip()
        {
            const int sampleRate = 44100;
            const float duration = 0.08f;
            int length = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float u = t / duration;
                float env = Mathf.Sin(u * Mathf.PI);
                float freq = Mathf.Lerp(460f, 290f, u);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create("UndoSFX", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateWinClip()
        {
            const int sampleRate = 44100;
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            const float noteDur = 0.095f;
            const float tail = 0.12f;
            float totalDur = notes.Length * noteDur + tail;
            int length = Mathf.CeilToInt(sampleRate * totalDur);
            float[] data = new float[length];

            for (int n = 0; n < notes.Length; n++)
            {
                int startSample = Mathf.FloorToInt(n * noteDur * sampleRate);
                float freq = notes[n];
                float dur = (n == notes.Length - 1) ? (noteDur + tail) : (noteDur * 1.4f);
                int noteSamples = Mathf.CeilToInt(dur * sampleRate);

                for (int j = 0; j < noteSamples && startSample + j < length; j++)
                {
                    float t = (float)j / sampleRate;
                    float u = t / dur;
                    float attack = Mathf.Clamp01(u / 0.08f);
                    float decay = Mathf.Exp(-u * 4.5f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f
                               + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.2f;
                    data[startSample + j] += wave * attack * decay * 0.35f;
                }
            }

            AudioClip clip = AudioClip.Create("WinSFX", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
