using UnityEngine;
using UnityEngine.InputSystem;

namespace MyGame
{
    // The pad's rumble (a Boss's scream shaking it). Set it each frame it should go on, Stop when it's done; it stops
    // by itself too if nothing sets it for a moment, on a pause, and when the game loses focus or quits.
    public sealed class Rumble : MonoBehaviour
    {
        static Rumble instance;
        float low, high, until;
        bool on;

        public static float Low => instance != null && instance.on ? instance.low : 0f; // (tests)

        public static void Set(float low, float high, float hold = 0.1f)
        {
            Ensure();
            instance.low = Mathf.Clamp01(low);
            instance.high = Mathf.Clamp01(high);
            instance.until = Time.unscaledTime + hold;
        }

        public static void Stop()
        {
            if (instance != null)
                instance.until = 0f;
        }

        static void Ensure()
        {
            if (instance != null)
                return;
            instance = new GameObject("Rumble").AddComponent<Rumble>();
            DontDestroyOnLoad(instance.gameObject);
        }

        void Update()
        {
            bool want = Time.unscaledTime < until && !Pause.IsPaused && Application.isFocused;
            if (want)
                Pad(low, high);
            else if (on)
                Pad(0f, 0f);
            on = want;
        }

        static void Pad(float low, float high)
        {
            var pad = Gamepad.current;
            if (pad != null)
                pad.SetMotorSpeeds(low, high);
        }

        void OnDisable() => Pad(0f, 0f);
        void OnApplicationQuit() => Pad(0f, 0f);
    }
}
