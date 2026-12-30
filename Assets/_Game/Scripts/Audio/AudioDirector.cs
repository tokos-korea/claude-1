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

        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private readonly AudioClip[] _clips;
        private readonly float[] _lastPlayed;
        private readonly AudioSource[] _music = new AudioSource[4];
        private readonly Task<float[]>[] _tasks;
        private readonly FeelSettings _feel;
        private Music _mood = Music.None;
        private int _next;
        private bool _musicReady;

        public bool MusicReady => _musicReady;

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
            var effects = new float[values.Length][];
            Parallel.For(0, values.Length, i => effects[i] = SoundBank.Effect((Sfx)i));
            for (int i = 0; i < values.Length; i++) _clips[i] = Clip(((Sfx)i).ToString(), effects[i]);

            _tasks = new[] { Task.Run(SoundBank.Calm), Task.Run(SoundBank.Battle), Task.Run(SoundBank.Boss), Task.Run(SoundBank.Dawn) };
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
            voice.volume = volume * _feel.sfxVolume;
            voice.Play();
        }

        public void SetMusic(Music mood) => _mood = mood;

        public void Tick(float raw)
        {
            if (!_musicReady)
            {
                foreach (Task<float[]> task in _tasks)
                    if (!task.IsCompleted) return;
                double start = AudioSettings.dspTime + 0.1;
                for (int i = 0; i < _music.Length; i++)
                {
                    _music[i].clip = Clip("Music" + i, _tasks[i].Result);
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
            _music[index].volume = Mathf.MoveTowards(_music[index].volume, goal * _feel.musicVolume, raw * 0.45f);

        public void Dispose()
        {
            foreach (AudioClip clip in _clips) UnityEngine.Object.Destroy(clip);
            foreach (AudioSource source in _music)
                if (source != null && source.clip != null) UnityEngine.Object.Destroy(source.clip);
        }
    }
}
