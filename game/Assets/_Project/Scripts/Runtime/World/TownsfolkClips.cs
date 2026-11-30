using System.Collections.Generic;
using UnityEngine;

namespace MyGame
{
    // A friendly soul's life (the generated townsfolk, rigged on townsfolk.py: Idle, Talk, Bow, Work): idling; a bow as
    // you come near (once, till you've gone off again); now and then their work (the Merchant rummages in her drawers).
    // The FBX names its clips after the rig ("TownsfolkRig|Idle"): found by what they end in (2026-11-25: looked up as
    // plain "Idle", none was found and the townsfolk stood still).
    public sealed class TownsfolkClips : MonoBehaviour
    {
        public Animation anim;
        public float greetWithin = 3.2f;
        public Vector2 workEvery = new Vector2(7f, 14f);

        Apprentice apprentice;
        bool greeted;
        float nextWork;
        readonly Dictionary<string, string> names = new Dictionary<string, string>();

        // (the state a clip's short name stands for: "Idle" -> "TownsfolkRig|Idle"; null if it has none)
        string State(string clip)
        {
            if (names.TryGetValue(clip, out var found))
                return found;
            found = null;
            if (anim != null)
                foreach (AnimationState s in anim)
                    if (s.name == clip || s.name.EndsWith("|" + clip))
                    {
                        found = s.name;
                        break;
                    }
            names[clip] = found;
            return found;
        }

        string idle;

        void Start()
        {
            if (anim == null)
                anim = GetComponentInChildren<Animation>();
            apprentice = FindAnyObjectByType<Apprentice>();
            idle = State("Idle");
            if (idle == null)
                return;
            anim[idle].wrapMode = WrapMode.Loop;
            foreach (var once in new[] { "Bow", "Work", "Talk" })
                if (State(once) is string s)
                    anim[s].wrapMode = WrapMode.Once;
            anim[idle].time = Random.value * anim[idle].length; // (not all in step)
            anim.Play(idle);
            nextWork = Time.time + Random.Range(workEvery.x * 0.5f, workEvery.y);
        }

        void OnEnable()
        {
            if (anim != null && State("Idle") is string s)
                anim.Play(s);
        }

        bool Playing(string clip) => State(clip) is string s && anim.IsPlaying(s);
        bool Idling => Playing("Idle") && !Playing("Bow") && !Playing("Work") && !Playing("Talk");

        void Play(string clip)
        {
            if (State(clip) is not string s)
                return;
            anim.CrossFade(s, 0.25f);
            anim.CrossFadeQueued(idle, 0.3f);
        }

        // (a word with you: the Merchant's shop calls it)
        public void Talk() => Play("Talk");

        void Update()
        {
            if (anim == null || idle == null)
                return;
            if (!anim.isPlaying)
                anim.CrossFade(idle, 0.3f);
            float d = apprentice != null ? Vector3.Distance(apprentice.transform.position, transform.position) : 99f;
            if (!greeted && d < greetWithin && Idling)
            {
                greeted = true;
                Play("Bow");
            }
            else if (greeted && d > greetWithin + 3f)
                greeted = false;
            if (Time.time >= nextWork && Idling && d > 1.5f)
            {
                nextWork = Time.time + Random.Range(workEvery.x, workEvery.y);
                Play("Work");
            }
        }
    }
}
