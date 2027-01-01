using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Dawn
{
    public enum Music { None, Calm, Battle, Boss, Dawn }

    /// <summary>효과음 재생과 음악 층 전환. 음악은 시작 화면이 뜬 뒤 뒤에서 만들어진다.</summary>
    public sealed class AudioDirector
    {
        private const int Voices = 20;
        private const float RepeatGap = 0.035f;
        private const string MusicKey = "dawn.music", SfxKey = "dawn.sfx";

        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private readonly AudioClip[] _clips;
        private readonly float[] _lastPlayed;
        private readonly AudioSource[] _music = new AudioSource[4];
#if !UNITY_WEBGL || UNITY_EDITOR
        private readonly Task<float[]>[] _tasks;
#endif
        private readonly FeelSettings _feel;
        private Music _mood = Music.None;
        private int _next;
        private bool _musicReady;
        private float _musicLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1));
        private float _sfxLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1));

        public bool MusicReady => _musicReady;

        /// <summary>플레이어가 정한 크기 (0~1). 다음에 켜도 남는다.</summary>
        public float MusicLevel
        {
            get => _musicLevel;
            set => PlayerPrefs.SetFloat(MusicKey, _musicLevel = Mathf.Clamp01(value));
        }

        public float SfxLevel
        {
            get => _sfxLevel;
            set => PlayerPrefs.SetFloat(SfxKey, _sfxLevel = Mathf.Clamp01(value));
        }

        public AudioDirector(FeelSettings feel, Transform parent)
        {
            _feel = feel;
            var root = new GameObject("Audio");
            root.transform.SetParent(parent, false);
            for (int i = 0; i < Voices; i++) _voices[i] = Source(root, false);
            for (int i = 0; i < _music.Length; i++) _music[i] = Source(root, true);

            Array values = Enum.GetValues(typeof(Sfx));
            _clips = new AudioClip[values.Length];
            _lastPlayed = new float[values.Length];
#if UNITY_WEBGL && !UNITY_EDITOR
            // Web builds have no managed thread pool. Load the game's pre-rendered loops.
            for (int i = 0; i < values.Length; i++) _clips[i] = Clip(((Sfx)i).ToString(), SoundBank.Effect((Sfx)i));
            for (int i = 0; i < _music.Length; i++)
            {
                AudioClip loop = Resources.Load<AudioClip>("DawnWeb/Loop" + i);
                _music[i].clip = loop;
                if (loop != null && loop.loadState == AudioDataLoadState.Unloaded) loop.LoadAudioData();
            }
#else
            var effects = new float[values.Length][];
            Parallel.For(0, values.Length, i => effects[i] = SoundBank.Effect((Sfx)i));
            for (int i = 0; i < values.Length; i++) _clips[i] = Clip(((Sfx)i).ToString(), effects[i]);

            _tasks = new[] { Task.Run(SoundBank.Calm), Task.Run(SoundBank.Battle), Task.Run(SoundBank.Boss), Task.Run(SoundBank.Dawn) };
#endif
        }

        private static AudioSource Source(GameObject root, bool loop)
        {
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0;
            return source;
        }

        private static AudioClip Clip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Synth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Play(Sfx sfx, float volume = 1, float variation = 0)
        {
            int id = (int)sfx;
            float now = Time.unscaledTime;
            if (now - _lastPlayed[id] < RepeatGap) return;
            _lastPlayed[id] = now;
            AudioSource voice = _voices[_next];
            _next = (_next + 1) % Voices;
            voice.clip = _clips[id];
            voice.pitch = 1 + UnityEngine.Random.Range(-variation, variation);
            voice.volume = volume * _feel.sfxVolume * _sfxLevel;
            voice.Play();
        }

        public void SetMusic(Music mood) => _mood = mood;

        public void Tick(float raw)
        {
            if (!_musicReady)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                foreach (AudioSource track in _music)
                    if (track.clip == null || track.clip.loadState != AudioDataLoadState.Loaded) return;
#else
                foreach (Task<float[]> task in _tasks)
                    if (!task.IsCompleted) return;
#endif
                double start = AudioSettings.dspTime + 0.1;
                for (int i = 0; i < _music.Length; i++)
                {
#if !UNITY_WEBGL || UNITY_EDITOR
                    _music[i].clip = Clip("Music" + i, _tasks[i].Result);
#endif
                    _music[i].volume = 0;
                    _music[i].PlayScheduled(start);
                }
                _musicReady = true;
            }
            Fade(0, _mood == Music.Calm ? 1 : _mood == Music.Battle ? 0.55f : _mood == Music.Boss ? 0.2f : 0, raw);
            Fade(1, _mood == Music.Battle ? 0.9f : 0, raw);
            Fade(2, _mood == Music.Boss ? 1 : 0, raw);
            Fade(3, _mood == Music.Dawn ? 1 : 0, raw);
        }

        private void Fade(int index, float goal, float raw) =>
            _music[index].volume = Mathf.MoveTowards(_music[index].volume, goal * _feel.musicVolume * _musicLevel, raw * 0.45f);

        public void Dispose()
        {
            foreach (AudioClip clip in _clips) UnityEngine.Object.Destroy(clip);
#if !UNITY_WEBGL || UNITY_EDITOR
            foreach (AudioSource source in _music)
                if (source != null && source.clip != null) UnityEngine.Object.Destroy(source.clip);
#endif
        }
    }
}
