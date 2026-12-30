using System;

namespace Dawn
{
    /// <summary>효과음과 음악을 파형으로 직접 만든다. Unity API를 쓰지 않아 다른 스레드에서도 돌아간다.</summary>
    public sealed class Synth
    {
        public const int Rate = 44100;
        private const double Tau = Math.PI * 2;

        private readonly float[] _data;
        private readonly bool _loop;
        private readonly Random _random;

        public float[] Data => _data;

        public Synth(float seconds, bool loop = false, int seed = 1)
        {
            _data = new float[(int)(seconds * Rate)];
            _loop = loop;
            _random = new Random(seed);
        }

        private void Add(int index, double value)
        {
            if (_loop) index %= _data.Length;
            else if (index >= _data.Length) return;
            _data[index] += (float)value;
        }

        /// <summary>음높이가 from에서 to로 미끄러지는 소리. shape: 0 사인, 1 삼각, 2 부드러운 톱니.</summary>
        public Synth Tone(double start, double length, double from, double to, double volume, int shape = 0, double attack = 0.004, double curve = 3)
        {
            int first = (int)(start * Rate);
            int count = (int)(length * Rate);
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)count;
                phase += from * Math.Pow(to / from, t) / Rate;
                double p = phase - Math.Floor(phase);
                double wave = shape switch
                {
                    0 => Math.Sin(Tau * p),
                    1 => 1 - 4 * Math.Abs(p - 0.5),
                    _ => Math.Sin(Tau * p) + Math.Sin(Tau * p * 2) * 0.45 + Math.Sin(Tau * p * 3) * 0.26 + Math.Sin(Tau * p * 4) * 0.15 + Math.Sin(Tau * p * 5) * 0.09
                };
                double envelope = Math.Min(1, i / (attack * Rate + 1)) * Math.Pow(1 - t, curve);
                Add(first + i, wave * envelope * volume);
            }
            return this;
        }

        /// <summary>필터를 통과한 잡음. 바람 소리, 타격음, 북소리의 재료.</summary>
        public Synth Noise(double start, double length, double cutFrom, double cutTo, double volume, double attack = 0.002, double curve = 3, double lowCut = 0)
        {
            int first = (int)(start * Rate);
            int count = (int)(length * Rate);
            double low = 0, low2 = 0, bass = 0;
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)count;
                double k = 1 - Math.Exp(-Tau * (cutFrom * Math.Pow(cutTo / cutFrom, t)) / Rate);
                low += (_random.NextDouble() * 2 - 1 - low) * k;
                low2 += (low - low2) * k;
                double value = low2;
                if (lowCut > 0)
                {
                    bass += (value - bass) * (1 - Math.Exp(-Tau * lowCut / Rate));
                    value -= bass;
                }
                double envelope = Math.Min(1, i / (attack * Rate + 1)) * Math.Pow(1 - t, curve);
                Add(first + i, value * envelope * volume);
            }
            return this;
        }

        /// <summary>천천히 커졌다 작아지는 배경 화음의 한 음.</summary>
        public Synth Pad(double start, double length, double frequency, double volume, double bright)
        {
            int first = (int)(start * Rate);
            int count = (int)(length * Rate);
            for (int voice = -1; voice <= 1; voice++)
            {
                double f = frequency * (1 + voice * 0.0045);
                double phase = _random.NextDouble();
                for (int i = 0; i < count; i++)
                {
                    double t = i / (double)count;
                    phase += f / Rate;
                    double envelope = Math.Sin(Math.PI * Math.Pow(t, 0.8));
                    double b = bright * (0.6 + 0.4 * Math.Sin(Tau * (t * 0.8 + voice * 0.2)));
                    double wave = Math.Sin(Tau * phase) + b * Math.Sin(Tau * phase * 2) * 0.5 + b * Math.Sin(Tau * phase * 3) * 0.3 + b * b * Math.Sin(Tau * phase * 5) * 0.14;
                    Add(first + i, wave * envelope * volume / 3);
                }
            }
            return this;
        }

        public Synth Bell(double start, double length, double frequency, double volume)
        {
            double[] ratio = { 0.5, 1, 1.19, 1.5, 2, 2.74, 4.07 };
            double[] level = { 0.5, 1, 0.55, 0.35, 0.5, 0.25, 0.14 };
            for (int i = 0; i < ratio.Length; i++)
                Tone(start, length / (1 + i * 0.35), frequency * ratio[i], frequency * ratio[i] * 0.999, volume * level[i] * 0.4, 0, 0.002, 2.6);
            return this;
        }

        public Synth Echo(double delay, double feedback, int taps)
        {
            int step = (int)(delay * Rate);
            float[] dry = (float[])_data.Clone();
            double gain = feedback;
            for (int n = 1; n <= taps; n++)
            {
                for (int i = 0; i < dry.Length; i++) Add(i + step * n, dry[i] * gain);
                gain *= feedback;
            }
            return this;
        }

        /// <summary>가장 큰 소리를 peak에 맞추고, 튀는 부분은 부드럽게 눌러 준다.</summary>
        public Synth Finish(float peak, double drive = 1)
        {
            float max = 0.0001f;
            for (int i = 0; i < _data.Length; i++)
            {
                _data[i] = (float)Math.Tanh(_data[i] * drive);
                max = Math.Max(max, Math.Abs(_data[i]));
            }
            float gain = peak / max;
            for (int i = 0; i < _data.Length; i++) _data[i] *= gain;
            if (_loop) return this;
            int fade = Math.Min(_data.Length, Rate / 200);
            for (int i = 0; i < fade; i++) _data[_data.Length - 1 - i] *= i / (float)fade;
            return this;
        }

        public static double Note(int midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);
    }
}
