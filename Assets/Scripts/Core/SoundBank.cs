using System;

namespace HollowPlanet.Core
{
    public enum Sfx
    {
        Laser, Explosion, BigExplosion, EnemyShot, Warp, Abduct, Scream, Death, Mutate, HookOut, HookGrab, HookMiss, HookFull,
        Aboard, DropOff, Bomb, Empty, Hit, Flip, WaveStart, WaveClear, Extra, GameOver, Land, Click,
        EngineLoop, LanderLoop, MutantLoop, AlarmLoop, CaveLoop
    }

    /// <summary>
    /// Original effects made from maths: stepped pitch sweeps and filtered noise in the spirit of 1980s
    /// arcade boards, with added low end and echo. No samples are used.
    /// </summary>
    public static class SoundBank
    {
        public const int Rate = 44100;
        const double Tau = Math.PI * 2;

        /// <summary>Calculates one sample. t is seconds, k runs from 0 to 1 over the sound.</summary>
        delegate double Voice(double t, double k, State s);

        class State
        {
            public readonly Random Rng = new Random(1981);
            readonly double[] phase = new double[8];
            readonly double[] low = new double[4];
            double held; int holdCount;

            public double Phase(int i, double hz) { phase[i] += hz / Rate; phase[i] -= Math.Floor(phase[i]); return phase[i]; }
            public double Sine(int i, double hz) { return Math.Sin(Phase(i, hz) * Tau); }
            public double Saw(int i, double hz) { return Phase(i, hz) * 2 - 1; }
            public double Square(int i, double hz) { return Math.Tanh(Math.Sin(Phase(i, hz) * Tau) * 6); }
            public double Noise() { return Rng.NextDouble() * 2 - 1; }

            /// <summary>Noise that only changes a few thousand times a second: the gritty arcade kind.</summary>
            public double Grit(double hz)
            {
                if (--holdCount <= 0) { held = Noise(); holdCount = Math.Max(1, (int)(Rate / hz)); }
                return held;
            }

            public double Low(int i, double x, double hz)
            {
                low[i] += (1 - Math.Exp(-Tau * hz / Rate)) * (x - low[i]);
                return low[i];
            }
        }

        public static bool IsLoop(Sfx s) { return s >= Sfx.EngineLoop; }

        public static float[] Create(Sfx s)
        {
            switch (s)
            {
                case Sfx.Laser: return Make(0.24, 0.12, 0.8, (t, k, v) =>
                {
                    double hz = 220 + 2100 * Math.Exp(-Step(t, 160) * 13);
                    return (v.Square(0, hz) * 0.5 + v.Saw(1, hz * 0.502) * 0.4 + v.Grit(9000) * 0.25 * Decay(t, 60)) * Decay(t, 13);
                });
                case Sfx.Explosion: return Make(0.9, 0.3, 0.95, (t, k, v) =>
                    Boom(t, v, 5200, 70, 5.5));
                case Sfx.BigExplosion: return Make(2.6, 0.5, 0.98, (t, k, v) =>
                    Boom(t, v, 3800, 48, 1.7) + v.Square(5, 30 + 260 * Math.Exp(-Step(t, 24) * 2.4)) * 0.3 * Decay(t, 2));
                case Sfx.EnemyShot: return Make(0.34, 0.2, 0.7, (t, k, v) =>
                    v.Square(0, 520 + 260 * Math.Sin(Step(t, 90) * 75) - 700 * t) * Decay(t, 9));
                case Sfx.Warp: return Make(0.8, 0.4, 0.75, (t, k, v) =>
                {
                    double hz = 70 + 900 * k * k + 160 * Math.Sin(t * 110);
                    return (v.Saw(0, hz) + v.Saw(1, hz * 1.012)) * 0.5 * Math.Sin(Math.PI * k);
                });
                case Sfx.Abduct: return Make(1.0, 0.25, 0.85, (t, k, v) =>
                {
                    // Three rising yelps: somebody needs help.
                    double u = (t * 3) % 1;
                    return (v.Square(0, 380 + 700 * u) * 0.6 + v.Square(1, 383 + 700 * u) * 0.4) * Math.Pow(1 - u, 0.4) * (1 - k * 0.3);
                });
                case Sfx.Scream: return Make(1.5, 0.35, 0.8, (t, k, v) =>
                {
                    double hz = 980 - 520 * k + 38 * Math.Sin(t * 42);
                    double voice = v.Saw(0, hz);
                    double vowel = voice - v.Low(0, voice, 700);
                    return (v.Low(1, vowel, 2600) * 1.3 + v.Sine(1, hz) * 0.4) * Attack(t, 0.03) * Math.Pow(1 - k, 0.7);
                });
                case Sfx.Death: return Make(0.7, 0.3, 0.8, (t, k, v) =>
                    (v.Square(0, 420 * Math.Exp(-Step(t, 28) * 4) + 40) * 0.6 + v.Low(0, v.Noise(), 900) * 0.8) * Decay(t, 5));
                case Sfx.Mutate: return Make(1.3, 0.45, 0.9, (t, k, v) =>
                {
                    double hz = 90 + 60 * Math.Floor(k * 12) + 90 * Math.Sin(t * 190 * (0.3 + k));
                    return (v.Saw(0, hz) * 0.6 + v.Square(1, hz * 0.5) * 0.5 + v.Grit(3000) * 0.25 * k) * (1 - Math.Pow(k, 6));
                });
                case Sfx.HookOut: return Make(0.4, 0.12, 0.8, (t, k, v) =>
                    v.Low(0, v.Noise(), 500 + 4500 * k) * 0.8 * Math.Sin(Math.PI * k) + v.Square(0, 140 + 500 * k) * 0.3 * (Frac(t * 38) < 0.5 ? 1 : 0.2) * (1 - k) + v.Sine(1, 95) * Decay(t, 30));
                case Sfx.HookGrab: return Make(0.5, 0.25, 0.92, (t, k, v) =>
                    (v.Sine(0, 1240) + v.Sine(1, 1873) * 0.7 + v.Sine(2, 2911) * 0.4) * 0.35 * Decay(t, 16) + v.Sine(3, 90) * Decay(t, 22) + v.Noise() * 0.5 * Decay(t, 90)
                    + v.Square(4, t < 0.16 ? 520 : 780) * 0.25 * Decay(Math.Max(0, t - 0.08), 9));
                case Sfx.HookMiss: return Make(0.28, 0.1, 0.55, (t, k, v) =>
                    v.Square(0, 260 - 380 * t) * 0.5 * Decay(t, 14) + v.Noise() * 0.2 * Decay(t, 50));
                case Sfx.HookFull: return Make(0.3, 0.05, 0.6, (t, k, v) => v.Square(0, 170) * (Frac(t * 6.7) < 0.55 ? 1 : 0) * (1 - k * 0.4));
                case Sfx.Aboard: return Make(0.5, 0.25, 0.8, (t, k, v) => Notes(t, v, 0.09, 523, 659, 784, 1047));
                case Sfx.DropOff: return Make(0.7, 0.3, 0.85, (t, k, v) => Notes(t, v, 0.1, 659, 784, 1047, 1319, 1568));
                case Sfx.Bomb: return Make(3.2, 0.55, 0.99, (t, k, v) =>
                    // A sharp crack, a falling roar and a deep sub-bass wave underneath.
                    v.Noise() * 0.9 * Decay(t, 28) + Math.Tanh(v.Low(0, v.Grit(2600), 5200 * Math.Exp(-t * 1.5) + 90) * 3.2) * 0.75 * Decay(t, 1.4)
                    + v.Sine(0, 34 + 95 * Math.Exp(-t * 3)) * 0.95 * Decay(t, 1.1) + v.Saw(1, 60 + 1400 * Math.Exp(-Step(t, 40) * 4)) * 0.3 * Decay(t, 2.6));
                case Sfx.Empty: return Make(0.2, 0.02, 0.5, (t, k, v) => v.Square(0, 110) * (Frac(t * 10) < 0.5 ? 1 : 0));
                case Sfx.Hit: return Make(0.75, 0.25, 0.97, (t, k, v) =>
                    Boom(t, v, 3000, 58, 8) + v.Square(4, 880 - 500 * Math.Floor(Frac(t * 7) * 2)) * 0.25 * (1 - k));
                case Sfx.Flip: return Make(0.32, 0.1, 0.6, (t, k, v) => v.Low(0, v.Noise(), 300 + 5000 * Math.Sin(Math.PI * k)) * Math.Sin(Math.PI * k) * 1.4);
                case Sfx.WaveStart: return Make(1.2, 0.4, 0.85, (t, k, v) =>
                    (v.Saw(0, 110 * Math.Pow(2, Math.Floor(k * 6) / 3)) * 0.5 + v.Saw(1, 110.8 * Math.Pow(2, Math.Floor(k * 6) / 3)) * 0.5) * (1 - 0.6 * Frac(k * 6)) * (1 - Math.Pow(k, 8)));
                case Sfx.WaveClear: return Make(1.3, 0.45, 0.85, (t, k, v) => Notes(t, v, 0.13, 392, 523, 659, 784, 659, 784, 1047));
                case Sfx.Extra: return Make(1.0, 0.4, 0.85, (t, k, v) => Notes(t, v, 0.07, 784, 988, 1175, 1568, 1175, 1568, 1976));
                case Sfx.GameOver: return Make(2.6, 0.5, 0.9, (t, k, v) =>
                    Notes(t, v, 0.38, 392, 370, 311, 262, 196) + v.Sine(5, 49) * 0.4 * (1 - k));
                case Sfx.Land: return Make(0.4, 0.15, 0.7, (t, k, v) => Notes(t, v, 0.08, 440, 587));
                case Sfx.Click: return Make(0.06, 0.02, 0.5, (t, k, v) => v.Square(0, 900) * Decay(t, 70));

                // Loops: every pitch fits a whole number of cycles into two seconds, so the ends meet.
                case Sfx.EngineLoop: return Loop(0.8, (t, v) =>
                    v.Saw(0, 55) * 0.3 + v.Saw(1, 55.5) * 0.3 + v.Sine(2, 27.5) * 0.5 + v.Low(0, v.Noise(), 420) * 1.1);
                case Sfx.LanderLoop: return Loop(0.7, (t, v) =>
                    v.Square(0, 180 + 60 * Math.Sin(t * Tau * 6)) * 0.4 + v.Sine(1, 90) * 0.4);
                case Sfx.MutantLoop: return Loop(0.8, (t, v) =>
                    (v.Saw(0, 130 + 70 * Math.Sin(t * Tau * 17)) * 0.6 + v.Square(1, 65) * 0.3) * (0.65 + 0.35 * Math.Sin(t * Tau * 9)));
                // Air moving through the tunnels, with a low hollow note under it.
                case Sfx.CaveLoop: return Loop(0.7, (t, v) =>
                    v.Low(1, v.Low(0, v.Noise(), 260), 260) * (2.2 + 1.1 * Math.Sin(t * Tau * 0.5)) + v.Sine(2, 41) * 0.22 + v.Sine(3, 61.5) * 0.12 * (1 + Math.Sin(t * Tau)));
                default: return Loop(0.7, (t, v) =>
                    v.Square(0, Frac(t * 2) < 0.5 ? 660 : 495) * 0.5 * (Frac(t * 4) < 0.7 ? 1 : 0));
            }
        }

        static double Boom(double t, State v, double grit, double sub, double decay)
        {
            double body = v.Low(0, v.Grit(grit), 200 + 5000 * Math.Exp(-t * decay * 0.9));
            return Math.Tanh(body * 2.4) * 0.8 * Decay(t, decay) + v.Sine(3, sub * (0.6 + 1.6 * Math.Exp(-t * 14))) * 0.9 * Decay(t, decay * 0.8) + v.Noise() * 0.4 * Decay(t, 70);
        }

        static double Notes(double t, State v, double each, params double[] hz)
        {
            int i = Math.Min((int)(t / each), hz.Length - 1);
            double since = t - i * each;
            double fade = i == hz.Length - 1 ? Decay(since, 5) : Decay(since, 4);
            return (v.Square(0, hz[i]) * 0.35 + v.Sine(1, hz[i]) * 0.4 + v.Square(2, hz[i] * 0.5) * 0.2) * fade * Attack(since, 0.004);
        }

        static double Decay(double t, double rate) { return Math.Exp(-t * rate); }
        static double Attack(double t, double time) { return t < time ? t / time : 1; }
        static double Frac(double x) { return x - Math.Floor(x); }
        /// <summary>Quantises time so sweeps move in audible steps, as the old hardware did.</summary>
        static double Step(double t, double perSecond) { return Math.Floor(t * perSecond) / perSecond; }

        static float[] Make(double seconds, double echo, double peak, Voice voice)
        {
            int body = (int)(seconds * Rate), tail = (int)(echo * 1.6 * Rate);
            var x = new double[body + tail];
            var s = new State();
            for (int i = 0; i < body; i++)
            {
                x[i] = voice(i / (double)Rate, i / (double)body, s);
            }
            // Centre the wave first, then fade the end, so nothing stops with a click.
            double mean = 0;
            for (int i = 0; i < body; i++) mean += x[i] / body;
            for (int i = 0; i < body; i++) x[i] = (x[i] - mean) * Math.Min(1, (body - i) / 400.0) * Math.Min(1, i / 30.0);
            Echo(x, echo);
            int end = x.Length;
            for (int i = 0; i < 600 && i < end; i++) x[end - 1 - i] *= i / 600.0;
            return Finish(x, peak);
        }

        static float[] Loop(double peak, Func<double, State, double> voice)
        {
            // Render a little extra and blend it into the start, which also hides the seam in the noise.
            int n = Rate * 2, blend = Rate / 8;
            var raw = new double[n + blend];
            var s = new State();
            for (int i = 0; i < raw.Length; i++) raw[i] = voice(i / (double)Rate, s);
            var x = new double[n];
            for (int i = 0; i < n; i++)
            {
                double w = i < blend ? i / (double)blend : 1;
                x[i] = w >= 1 ? raw[i] : raw[i] * w + raw[n + i] * (1 - w);
            }
            return Finish(x, peak);
        }

        /// <summary>A small room: four damped echoes of different lengths.</summary>
        static void Echo(double[] x, double amount)
        {
            int[] delays = { 1557, 2017, 2591, 3371 };
            var dry = (double[])x.Clone();
            foreach (int d in delays)
            {
                var line = new double[d];
                double damp = 0;
                double feedback = 0.45 + 0.35 * amount;
                for (int i = 0, j = 0; i < x.Length; i++, j = (j + 1) % d)
                {
                    double y = line[j];
                    damp += 0.45 * (y - damp);
                    line[j] = dry[i] + damp * feedback;
                    x[i] += y * amount * 0.28;
                }
            }
        }

        static float[] Finish(double[] x, double peak)
        {
            double max = 1e-9;
            foreach (double v in x) max = Math.Max(max, Math.Abs(v));
            var o = new float[x.Length];
            for (int i = 0; i < x.Length; i++) o[i] = (float)(x[i] / max * peak);
            return o;
        }
    }
}
