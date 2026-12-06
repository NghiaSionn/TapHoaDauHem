// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using System;
using UnityEngine;

namespace TapHoa.Prototype.Carry
{
    /// <summary>Placeholder "ASMR" sounds generated in code. No audio files needed.</summary>
    public class SoftSfx
    {
        const int SampleRate = 44100;

        readonly AudioSource _main;
        readonly AudioSource _coins;
        readonly AudioClip _ting, _coin, _click, _pop, _thud;

        public SoftSfx(GameObject host, float ambientVolume)
        {
            _main = host.AddComponent<AudioSource>();
            _main.playOnAwake = false;
            _coins = host.AddComponent<AudioSource>();
            _coins.playOnAwake = false;

            _ting = Make("ting", 0.9f, t =>
                Env(t, 0.004f, 5f) * (Sin(1568f, t) * 0.6f + Sin(3136f, t) * 0.22f + Sin(4704f, t) * 0.07f) * 0.32f);

            _coin = Make("coin", 0.2f, t =>
                Mathf.Exp(-t * 38f) * (Sin(3520f, t) + Sin(5280f, t) * 0.55f + Sin(2637f, t) * 0.3f) * 0.12f);

            var rng = new System.Random(7);
            _click = Make("click", 0.14f, t =>
                ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 140f) * 0.18f
                + Sin(210f, t) * Mathf.Exp(-t * 32f) * 0.32f);

            _pop = Make("pop", 0.12f, t =>
            {
                // rising blip, 520 Hz to 900 Hz
                float phase = 2f * Mathf.PI * (520f * t + 0.5f * (380f / 0.12f) * t * t);
                return Mathf.Sin(phase) * Mathf.Exp(-t * 26f) * 0.22f;
            });

            var rng2 = new System.Random(3);
            _thud = Make("thud", 0.3f, t =>
                Sin(85f - t * 60f, t) * Mathf.Exp(-t * 16f) * 0.45f
                + ((float)rng2.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.12f);

            var amb = host.AddComponent<AudioSource>();
            amb.clip = MakeAmbient(6f);
            amb.loop = true;
            amb.volume = ambientVolume;
            amb.Play();
        }

        public void Ting() => _main.PlayOneShot(_ting);
        public void Click() => _main.PlayOneShot(_click);
        public void Pop() => _main.PlayOneShot(_pop, 0.8f);
        public void Thud() => _main.PlayOneShot(_thud);

        public void Coin()
        {
            _coins.pitch = UnityEngine.Random.Range(0.9f, 1.12f);
            _coins.PlayOneShot(_coin);
        }

        static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        static float Env(float t, float attack, float decay) =>
            (t < attack ? t / attack : 1f) * Mathf.Exp(-t * decay);

        static AudioClip Make(string name, float seconds, Func<float, float> f)
        {
            int n = (int)(SampleRate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = f(i / (float)SampleRate);
            var clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Soft brown noise, like a far-off street, crossfaded so the loop has no click.</summary>
        static AudioClip MakeAmbient(float seconds)
        {
            int len = (int)(SampleRate * seconds);
            int fade = SampleRate; // 1 s crossfade
            var raw = new float[len + fade];
            var rng = new System.Random(11);
            float last = 0f, max = 0.0001f;
            for (int i = 0; i < raw.Length; i++)
            {
                last = (last + 0.02f * ((float)rng.NextDouble() * 2f - 1f)) * 0.998f;
                raw[i] = last;
                max = Mathf.Max(max, Mathf.Abs(last));
            }
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float v = raw[i];
                if (i < fade)
                {
                    float w = i / (float)fade;
                    v = raw[i] * w + raw[len + i] * (1f - w);
                }
                data[i] = v / max * 0.6f;
            }
            var clip = AudioClip.Create("ambient", len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
