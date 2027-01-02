using System;

namespace Dawn
{
    /// <summary>각 소리의 조리법. 전부 직접 만든 소리다.</summary>
    public static class SoundBank
    {
        public const double Beat = 60.0 / 104;
        public const int Bars = 8;
        public static float LoopSeconds => (float)(Beat * 4 * Bars);

        private static readonly int[][] Chords =
        {
            new[] { 50, 57, 62, 65 }, new[] { 46, 53, 58, 62 }, new[] { 41, 53, 57, 60 }, new[] { 48, 55, 60, 64 },
            new[] { 50, 57, 62, 65 }, new[] { 43, 55, 58, 62 }, new[] { 46, 53, 58, 65 }, new[] { 45, 52, 57, 61 }
        };

        private static readonly int[][] DawnChords =
        {
            new[] { 50, 57, 62, 66 }, new[] { 45, 57, 61, 64 }, new[] { 47, 54, 59, 62 }, new[] { 43, 55, 59, 62 },
            new[] { 50, 57, 62, 66 }, new[] { 54, 57, 61, 66 }, new[] { 43, 55, 59, 64 }, new[] { 45, 57, 61, 64 }
        };

        public static float[] Effect(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Swing: return new Synth(0.24f).Noise(0, 0.22, 900, 5200, 1, 0.05, 2, 500).Tone(0, 0.16, 620, 240, 0.05).Finish(0.34f).Data;
                case Sfx.SwingHeavy: return new Synth(0.42f).Noise(0, 0.4, 500, 4300, 1, 0.09, 2, 260).Tone(0, 0.32, 330, 90, 0.16).Finish(0.48f).Data;
                case Sfx.Hit: return new Synth(0.26f, seed: 2).Noise(0, 0.05, 9000, 3000, 1.1, 0.0005, 2).Tone(0, 0.2, 240, 58, 1, 0, 0.001, 2.4).Noise(0.004, 0.16, 2400, 400, 0.7).Tone(0, 0.07, 1900, 900, 0.22, 1).Finish(0.72f, 1.9).Data;
                case Sfx.HitHeavy: return new Synth(0.6f, seed: 3).Noise(0, 0.07, 11000, 2600, 1.3, 0.0005, 2).Tone(0, 0.5, 190, 34, 1.5, 0, 0.001, 2.2).Noise(0.005, 0.38, 1900, 170, 1).Tone(0, 0.13, 2500, 700, 0.25, 1).Finish(0.92f, 2.3).Data;
                case Sfx.Dash: return new Synth(0.32f, seed: 4).Noise(0, 0.3, 3800, 500, 1, 0.012, 2.2, 220).Tone(0, 0.2, 440, 120, 0.12).Finish(0.42f).Data;
                case Sfx.Hurt: return new Synth(0.5f, seed: 5).Noise(0, 0.12, 5000, 600, 1).Tone(0, 0.42, 260, 48, 1.2, 2, 0.001, 2).Tone(0, 0.3, 277, 50, 0.6, 2, 0.001, 2).Finish(0.8f, 1.8).Data;
                case Sfx.Ready: return new Synth(1.1f).Bell(0, 1, 587, 0.7).Bell(0.09, 0.95, 880, 0.6).Bell(0.18, 0.9, 1175, 0.5).Finish(0.5f).Data;
                case Sfx.Charge: return new Synth(0.6f, seed: 6).Tone(0, 0.58, 110, 880, 0.6, 2, 0.3, 0.3).Noise(0, 0.58, 300, 7000, 0.7, 0.4, 0.3).Finish(0.55f).Data;
                case Sfx.Burst: return new Synth(1.8f, seed: 7).Noise(0, 0.1, 12000, 3000, 1.3, 0.0005, 2).Tone(0, 1.2, 150, 26, 1.8, 0, 0.001, 2).Noise(0.01, 1.4, 5200, 120, 1.2, 0.002, 2.4).Bell(0.02, 1.6, 294, 0.5).Finish(0.97f, 2).Data;
                case Sfx.Perfect: return new Synth(0.9f).Bell(0, 0.85, 1319, 0.6).Tone(0, 0.5, 1980, 990, 0.2).Noise(0, 0.5, 9000, 700, 0.35, 0.002, 2, 1000).Finish(0.55f).Data;
                case Sfx.Spawn: return new Synth(0.6f, seed: 8).Tone(0, 0.55, 70, 210, 0.7, 2, 0.2, 1).Noise(0, 0.55, 260, 1800, 0.6, 0.25, 1.2).Finish(0.34f).Data;
                case Sfx.Death: return new Synth(0.55f, seed: 9).Noise(0, 0.42, 6500, 260, 1).Tone(0, 0.36, 420, 52, 0.9, 1).Tone(0.02, 0.2, 1500, 420, 0.2).Finish(0.62f, 1.6).Data;
                case Sfx.EnemySwing: return new Synth(0.26f, seed: 10).Noise(0, 0.24, 700, 3000, 1, 0.05, 2, 260).Tone(0, 0.2, 210, 95, 0.3, 2).Finish(0.4f).Data;
                case Sfx.EnemyDash: return new Synth(0.5f, seed: 11).Noise(0, 0.46, 5200, 300, 1, 0.01, 2).Tone(0, 0.4, 520, 85, 0.45, 2).Finish(0.55f).Data;
                case Sfx.Slam: return new Synth(1f, seed: 12).Tone(0, 0.8, 120, 27, 1.8, 0, 0.001, 2).Noise(0, 0.6, 2600, 90, 1.4, 0.001, 2.4).Finish(0.93f, 2.1).Data;
                case Sfx.Shoot: return new Synth(0.35f, seed: 13).Tone(0, 0.3, 940, 230, 0.8, 1).Tone(0, 0.25, 1410, 340, 0.3).Noise(0, 0.12, 5000, 900, 0.35).Finish(0.42f).Data;
                case Sfx.Warn: return new Synth(0.34f).Tone(0, 0.15, 740, 740, 0.6, 2).Tone(0.13, 0.19, 988, 988, 0.7, 2).Finish(0.3f).Data;
                case Sfx.Roar: return new Synth(1.8f, seed: 14).Tone(0, 1.7, 98, 41, 1, 2, 0.12, 1.2).Tone(0, 1.7, 104, 43, 0.9, 2, 0.12, 1.2).Noise(0, 1.6, 900, 180, 1.4, 0.1, 1.3).Finish(0.85f, 2.4).Data;
                case Sfx.SpellFire: return new Synth(0.7f, seed: 31).Noise(0, 0.66, 500, 5200, 1, 0.22, 1.4, 160).Tone(0, 0.6, 130, 420, 0.5, 2, 0.2, 1.2).Bell(0.02, 0.5, 392, 0.3).Finish(0.5f).Data;
                case Sfx.SpellIce: return new Synth(1.1f, seed: 32).Noise(0, 0.3, 11000, 2400, 0.9, 0.001, 2.4, 1800).Bell(0, 1, 1175, 0.6).Bell(0.05, 0.9, 1568, 0.5).Bell(0.11, 0.8, 2093, 0.4).Tone(0, 0.4, 180, 60, 0.7).Finish(0.55f).Data;
                case Sfx.SpellBolt: return new Synth(0.8f, seed: 33).Noise(0, 0.06, 13000, 5000, 1.5, 0.0005, 1.6).Noise(0.02, 0.7, 6200, 140, 1.2, 0.002, 2.6).Tone(0, 0.24, 1900, 90, 0.5, 2, 0.001, 2).Tone(0, 0.5, 95, 34, 1).Finish(0.72f, 2).Data;
                case Sfx.SpellVoid: return new Synth(1.3f, seed: 34).Tone(0, 1.25, 60, 220, 1, 2, 0.5, 0.8).Tone(0, 1.25, 91, 330, 0.5, 1, 0.5, 0.8).Noise(0, 1.2, 200, 2600, 0.7, 0.6, 0.9).Finish(0.55f, 1.4).Data;
                case Sfx.Zap: return new Synth(0.16f, seed: 35).Noise(0, 0.13, 12000, 3000, 1, 0.0005, 2, 900).Tone(0, 0.1, 2300, 420, 0.5, 2, 0.001, 2).Finish(0.36f).Data;
                case Sfx.Crescent: return new Synth(0.4f, seed: 36).Noise(0, 0.36, 7000, 1500, 0.8, 0.02, 2, 900).Tone(0, 0.34, 1250, 520, 0.4, 1).Bell(0, 0.36, 1319, 0.25).Finish(0.36f).Data;
                case Sfx.ShieldBreak: return new Synth(1f, seed: 37).Noise(0, 0.22, 12000, 3200, 1, 0.0005, 2.2, 1200).Bell(0, 0.95, 1047, 0.7).Bell(0.03, 0.8, 1397, 0.5).Tone(0, 0.5, 160, 45, 1).Finish(0.65f, 1.5).Data;
                case Sfx.Block: return new Synth(0.35f, seed: 38).Bell(0, 0.32, 740, 1).Bell(0, 0.24, 1109, 0.7).Noise(0, 0.05, 9000, 3000, 0.8, 0.0005, 2).Finish(0.5f, 1.4).Data;
                case Sfx.Guard: return new Synth(0.22f, seed: 41).Noise(0, 0.14, 7000, 2600, 0.7, 0.004, 2, 1400).Tone(0, 0.18, 2350, 2300, 0.3, 0, 0.002, 3).Tone(0, 0.14, 3620, 3580, 0.16, 0, 0.002, 3).Finish(0.3f).Data;
                // 쇠가 울리는 소리는 배음이 정수배가 아니다. 가까운 두 음을 겹쳐 떨리게 한다.
                case Sfx.Parry: return new Synth(1.3f, seed: 42).Noise(0, 0.03, 15000, 8000, 1.6, 0.0003, 1.4, 2600).Noise(0.002, 0.2, 9000, 2400, 0.5, 0.001, 2.6, 1600)
                    .Tone(0, 1.2, 1870, 1862, 0.55, 0, 0.0006, 3).Tone(0, 1.1, 1893, 1884, 0.4, 0, 0.0006, 3).Tone(0, 0.9, 2954, 2940, 0.5, 0, 0.0006, 3.4).Tone(0, 0.7, 4217, 4200, 0.36, 0, 0.0005, 3.6)
                    .Tone(0, 0.45, 5632, 5610, 0.26, 0, 0.0005, 3.8).Tone(0, 0.3, 7391, 7360, 0.18, 0, 0.0005, 4).Tone(0, 0.24, 260, 55, 1.1, 0, 0.0008, 2.2).Finish(0.86f, 1.5).Data;
                case Sfx.Sever: return new Synth(1.1f, seed: 43).Noise(0, 0.05, 13000, 5000, 1.5, 0.0004, 1.8, 900).Noise(0.01, 0.6, 8000, 260, 1, 0.002, 2.4).Tone(0, 0.7, 170, 30, 1.6, 0, 0.001, 2.1)
                    .Tone(0, 0.8, 2480, 2460, 0.26, 0, 0.001, 3.2).Tone(0, 0.6, 3910, 3880, 0.18, 0, 0.001, 3.4).Finish(0.92f, 2).Data;
                case Sfx.Fuse: return new Synth(0.7f, seed: 39).Noise(0, 0.68, 9000, 11000, 0.6, 0.05, 0.6, 3000).Tone(0, 0.66, 420, 1250, 0.3, 1, 0.1, 0.5).Finish(0.32f).Data;
                case Sfx.Screech: return new Synth(0.4f, seed: 40).Tone(0, 0.36, 1500, 780, 0.7, 2, 0.02, 1.4).Tone(0, 0.36, 1610, 800, 0.5, 2, 0.02, 1.4).Noise(0, 0.3, 6000, 2200, 0.5, 0.01, 1.8, 900).Finish(0.32f).Data;
                case Sfx.Toll: return new Synth(2.2f).Bell(0, 2.1, 98, 1).Bell(0, 1.7, 147, 0.6).Tone(0, 0.5, 80, 38, 0.8).Finish(0.72f, 1.3).Data;
                case Sfx.Click: return new Synth(0.12f).Tone(0, 0.1, 880, 700, 0.6, 1).Finish(0.28f).Data;
                case Sfx.Choose: return new Synth(1.2f).Bell(0, 1.1, 440, 0.6).Bell(0.08, 1.05, 659, 0.6).Bell(0.16, 1, 880, 0.6).Finish(0.5f).Data;
                case Sfx.Bell: return new Synth(3.4f).Bell(0, 3.3, 147, 1).Bell(0, 2.6, 220, 0.4).Finish(0.62f).Data;
                case Sfx.Clear: return new Synth(2f).Bell(0, 1.6, 294, 0.7).Bell(0.13, 1.5, 440, 0.7).Bell(0.26, 1.5, 587, 0.7).Bell(0.4, 1.5, 880, 0.6).Finish(0.55f).Data;
                default: return new Synth(2.2f, seed: 15).Tone(0, 2, 196, 65, 0.9, 2, 0.02, 1.6).Tone(0, 2, 233, 77, 0.6, 2, 0.02, 1.6).Noise(0, 1.2, 1400, 110, 0.7).Finish(0.7f, 1.4).Data;
            }
        }

        public static float[] Calm()
        {
            var s = new Synth(LoopSeconds, true, 20);
            for (int bar = 0; bar < Bars; bar++)
            {
                double at = bar * Beat * 4;
                foreach (int note in Chords[bar]) s.Pad(at, Beat * 5, Synth.Note(note), 0.32, 0.5);
                int[] order = { 1, 3, 2, 3, 1, 2, 3, 2 };
                for (int i = 0; i < 8; i++)
                {
                    if ((bar + i) % 5 == 4) continue;
                    s.Tone(at + i * Beat / 2, 1.3, Synth.Note(Chords[bar][order[i]] + 12), Synth.Note(Chords[bar][order[i]] + 12), 0.13, 1, 0.004, 4);
                }
            }
            return s.Echo(Beat * 0.75, 0.36, 3).Finish(0.6f).Data;
        }

        public static float[] Battle()
        {
            var s = new Synth(LoopSeconds, true, 21);
            for (int bar = 0; bar < Bars; bar++)
            {
                double at = bar * Beat * 4;
                int root = Chords[bar][0];
                while (root > 45) root -= 12;
                for (int i = 0; i < 8; i++)
                {
                    int jump = i == 3 || i == 6 ? 12 : 0;
                    s.Tone(at + i * Beat / 2, Beat * 0.48, Synth.Note(root + jump), Synth.Note(root + jump), 0.42, 2, 0.004, 1.6);
                }
                for (int i = 0; i < 16; i++)
                {
                    int note = Chords[bar][1 + (i * 3 + bar) % 3] + 12;
                    s.Tone(at + i * Beat / 4, 0.16, Synth.Note(note), Synth.Note(note), i % 4 == 0 ? 0.17 : 0.1, 2, 0.003, 2);
                }
                Drum(s, at, new[] { 0, 1.5, 2, 3.5 }, 0.95);
                foreach (double beat in new[] { 1.0, 3.0 }) s.Noise(at + beat * Beat, 0.2, 5200, 900, 0.62, 0.001, 3, 380).Tone(at + beat * Beat, 0.12, 230, 150, 0.35);
                for (int i = 0; i < 8; i++) s.Noise(at + i * Beat / 2, 0.05, 13000, 9000, i % 2 == 0 ? 0.2 : 0.36, 0.001, 3, 5000);
            }
            for (int i = 0; i < 6; i++) s.Tone(LoopSeconds - Beat + i * Beat / 6, 0.2, 170 - i * 14, 70, 0.5);
            return s.Finish(0.7f, 1.3).Data;
        }

        public static float[] Boss()
        {
            var s = new Synth(LoopSeconds, true, 22);
            for (int bar = 0; bar < Bars; bar++)
            {
                double at = bar * Beat * 4;
                int root = Chords[bar][0];
                while (root > 40) root -= 12;
                s.Pad(at, Beat * 4.4, Synth.Note(root), 0.7, 1.4).Pad(at, Beat * 4.4, Synth.Note(root + 7), 0.42, 1.2);
                int[] motif = { 0, 0, 3, 0, 0, 5, 3, 1 };
                for (int i = 0; i < 16; i++)
                {
                    int note = root + 24 + motif[i % 8];
                    s.Tone(at + i * Beat / 4, 0.17, Synth.Note(note), Synth.Note(note), i % 4 == 0 ? 0.32 : 0.2, 2, 0.003, 1.7);
                }
                Drum(s, at, new[] { 0, 0.75, 1.5, 2, 2.75, 3.5 }, 1.15);
                foreach (double beat in new[] { 1.0, 3.0 }) s.Noise(at + beat * Beat, 0.28, 4200, 500, 0.85, 0.001, 2.6, 250).Tone(at + beat * Beat, 0.2, 190, 90, 0.5);
                if (bar % 4 == 0) s.Bell(at, 3.2, Synth.Note(50), 0.6);
                if (bar % 2 == 1) for (int i = 0; i < 4; i++) s.Tone(at + (3 + i * 0.25) * Beat, 0.24, 140 - i * 12, 52, 0.7);
            }
            return s.Finish(0.74f, 1.5).Data;
        }

        public static float[] Dawn()
        {
            var s = new Synth(LoopSeconds, true, 23);
            int[] melody = { 78, 76, 74, 69, 71, 74, 73, 69, 66, 69, 74, 78, 79, 78, 76, 73 };
            for (int bar = 0; bar < Bars; bar++)
            {
                double at = bar * Beat * 4;
                foreach (int note in DawnChords[bar]) s.Pad(at, Beat * 5.2, Synth.Note(note), 0.34, 0.6);
                for (int i = 0; i < 2; i++) s.Bell(at + i * Beat * 2, 2.2, Synth.Note(melody[bar * 2 + i]), 0.3);
                for (int i = 0; i < 8; i++)
                    s.Tone(at + i * Beat / 2, 1.2, Synth.Note(DawnChords[bar][1 + i % 3] + 12), Synth.Note(DawnChords[bar][1 + i % 3] + 12), 0.1, 1, 0.005, 4);
            }
            return s.Echo(Beat * 0.75, 0.38, 3).Finish(0.62f).Data;
        }

        private static void Drum(Synth s, double at, double[] beats, double volume)
        {
            foreach (double beat in beats) s.Tone(at + beat * Beat, 0.32, 125, 38, volume, 0, 0.001, 2.4).Noise(at + beat * Beat, 0.03, 4000, 900, 0.3);
        }
    }
}
