using UnityEngine;

namespace MyGame
{
    // One creature in the Bestiary (Lab_Bestiary): its model on a plinth at the arena's rim, standing in its idle; walk up
    // to it and "Fight" sets one of it down in the middle of the arena, facing you, whatever was there before gone, and
    // you made whole. One enemy at a time.
    public sealed class BestiaryStatue : MonoBehaviour, IInteractable
    {
        public LabSpawner spawner;
        public string kind;                 // (its name among the spawner's kinds)
        public string title;
        public Transform arenaCentre;
        public Animation model;             // (its idle, played on the plinth)
        public float interactRadius = 2.2f;
        public bool trip;                   // (a Boss: fought in its own arena, BestiaryTrip)
        public BestiaryTrip.Boss tripTo;

        public static event System.Action<BestiaryStatue, Soured> Fought; // (tests)

        void Start()
        {
            if (model == null)
                return;
            var idle = model["Idle"] != null ? "Idle" : null;
            if (idle == null)
                foreach (AnimationState s in model)
                {
                    idle = s.name;
                    break;
                }
            if (idle == null)
                return;
            model.wrapMode = WrapMode.Loop;
            model[idle].wrapMode = WrapMode.Loop;
            model[idle].time = Random.value * model[idle].length; // (not all in step)
            model.Play(idle);
        }

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        public Vector3 InteractPosition => transform.position;
        public float InteractRadius => interactRadius;
        public bool Available => trip || spawner != null;
        public string PromptLabel => trip ? $"Fight: {title} (in its arena)" : $"Fight: {title}";

        public void Interact(Apprentice apprentice)
        {
            if (trip)
                BestiaryTrip.Go(tripTo);
            else
                Fight(apprentice);
        }

        public Soured Fight(Apprentice apprentice)
        {
            spawner.ClearSpawned();
            apprentice.RestoreFully();
            spawner.Count = 1;
            spawner.Aggressive = true;
            int index = System.Array.FindIndex(spawner.kinds, k => k.name == kind);
            if (index < 0)
                return null;
            int before = spawner.Spawned.Count;
            if (spawner.kinds[index].inWater)
                spawner.Spawn(index, apprentice); // (a Drowned: in the water nearest you)
            else
            {
                Vector3 towards = apprentice.transform.position - arenaCentre.position;
                towards.y = 0f;
                if (towards.sqrMagnitude < 0.01f)
                    towards = Vector3.back;
                spawner.SpawnAt(kind, arenaCentre.position, towards.normalized);
            }
            var foe = spawner.Spawned.Count > before ? spawner.Spawned[before] : null;
            Fought?.Invoke(this, foe);
            return foe;
        }
    }
}
