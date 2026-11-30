using System.Collections.Generic;
using UnityEngine;

namespace MyGame
{
    // The merchant's rescue, the Hub's first errand (optional; the user's, 2026-11-18). His boat went onto the rocks of a
    // bare islet out in the mist, his lamp still guttering there; the Laden found him and shut him in an iron cage, a
    // Laden archers guarding it (the user: "put the merchant in a cage, with some other enemy
    // guarding it", then "two archers instead"; the Drowned that circled him first were too hard to kill without a ranged attack). Row out, put in,
    // and beat his guards (Stranded: he shouts advice through the bars). Then open the cage (its door swings wide:
    // Freed) and take the oars: he thins away from the rock and gathers again in your boat's bow (Aboard). Row him to the respite and put in
    // at its landing: he goes ashore to the empty storehouse and opens it as his shop (Rescued: `shop`, the Merchant,
    // shown; Pitch Pots and an Ember). Anywhere else, he stays sat in the bow; waking at a post, the boat goes home with
    // him still in it.
    // Saved: Stranded, Freed (aboard is saved as freed: he's on his rock again), Rescued, with the Embers he's sold.
    public sealed class MerchantRescue : MonoBehaviour, IInteractable
    {
        public enum Stage { Stranded, Freed, Aboard, Rescued }

        public string id = "merchant";
        public string displayName = "The Merchant Soul";
        public Transform figure;          // him on his islet, by the wreck
        public GameObject boatFigure;     // him in the bow (hidden till he comes aboard)
        public Merchant shop;             // him at the storehouse, trading (hidden till he's there)
        public GameObject stall;          // his things set out there (shown with him)
        public Soured[] guards;           // the Soured guarding his cage
        public Transform cageDoor;        // its door (on its hinge): swung open when you free him
        public float doorOpenAngle = -110f;
        public Dock islet;                // where you put in at his rock
        public Dock home;                 // the respite's landing: where he goes ashore
        public float interactRadius = 2.4f; // (through the bars, or at the door)
        public float boardReach = 9f;     // the boat this near his rock's landing as you take the oars: he comes aboard

        [Header("His words")]
        [TextArea] public string[] beset;      // his guards still about
        [TextArea] public string[] besetAgain; // (spoken to again)
        [TextArea] public string[] freed;      // they're gone
        [TextArea] public string[] waiting;    // spoken to again, freed
        [TextArea] public string[] aboardElsewhere; // put in somewhere that isn't the respite
        [TextArea] public string[] arrived;    // at the respite's landing

        public Stage State { get; private set; }
        public string SaveId => id;
        public string SaveState => $"{(State == Stage.Aboard ? Stage.Freed : State)}:{(shop != null ? shop.EmbersSold : 0)}";
        public bool Aboard => State == Stage.Aboard;

        Boat boat;
        Apprentice apprentice;
        SoulFade figureFade, boatFade, shopFade, stallFade;
        Vector3 basePosition;
        Quaternion baseRotation;
        float boatInAt = -1f, shopInAt = -1f, doorOpenedAt = -1f;
        Quaternion doorShut;
        bool spoken;

        void Awake()
        {
            if (figure == null)
                figure = transform;
            basePosition = figure.position;
            baseRotation = figure.rotation;
            if (cageDoor != null)
                doorShut = cageDoor.localRotation;
            figureFade = Fade(figure.gameObject);
            if (boatFigure != null)
            {
                boatFade = Fade(boatFigure);
                boatFigure.SetActive(false);
            }
            if (shop != null)
            {
                shopFade = Fade(shop.gameObject);
                shop.gameObject.SetActive(false);
            }
            if (stall != null)
            {
                stallFade = Fade(stall);
                stall.SetActive(false);
            }
        }

        static SoulFade Fade(GameObject go) => go.TryGetComponent<SoulFade>(out var f) ? f : go.AddComponent<SoulFade>();

        void Start()
        {
            apprentice = FindAnyObjectByType<Apprentice>();
            boat = FindAnyObjectByType<Boat>();
            if (boat != null)
            {
                boat.Boarded += OnBoarded;
                boat.SteppedAshore += OnAshore;
            }
        }

        void OnDestroy()
        {
            if (boat != null)
            {
                boat.Boarded -= OnBoarded;
                boat.SteppedAshore -= OnAshore;
            }
        }

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        public Vector3 InteractPosition => basePosition;
        public float InteractRadius => interactRadius;
        public bool Available => (State == Stage.Stranded || State == Stage.Freed) && figure.gameObject.activeInHierarchy;
        public string PromptLabel => State == Stage.Stranded && Clear && cageDoor != null ? "Open the cage" : "Speak";
        public bool CageOpen => doorOpenedAt >= 0f;

        // Every one of his guards scattered (they stay so: they don't re-form round him once he's free).
        public bool Clear
        {
            get
            {
                foreach (var s in guards)
                    if (s != null && s.gameObject.activeInHierarchy && s.IsAlive)
                        return false;
                return true;
            }
        }

        public void Interact(Apprentice apprentice)
        {
            if (State == Stage.Stranded && Clear)
                Free(); // (the cage opened: he steps out, and says so)
            var lines = new List<string>();
            if (State == Stage.Stranded)
                lines.AddRange(spoken && besetAgain != null && besetAgain.Length > 0 ? besetAgain : beset);
            else
                lines.AddRange(spoken ? waiting : freed);
            spoken = true;
            apprentice.ShowMenu(new Conversation(displayName, basePosition + Vector3.up * 1.4f, lines));
        }

        void Update()
        {
            if (State == Stage.Stranded && Clear && cageDoor == null)
                Free(); // (no cage: free as soon as they're gone)
            if (cageDoor != null && doorOpenedAt >= 0f)
            {
                // The door swings wide, quick then slowing, a little bounce off its stop.
                float t = Mathf.Clamp01((Time.time - doorOpenedAt) / 0.9f);
                float swing = 1f - Mathf.Pow(1f - t, 3f) + Mathf.Sin(t * Mathf.PI) * 0.06f * t;
                cageDoor.localRotation = doorShut * Quaternion.Euler(0f, doorOpenAngle * swing, 0f);
            }
            if (Aboard && boatInAt >= 0f && Time.time >= boatInAt)
            {
                boatInAt = -1f;
                boatFade.In(0.9f);
            }
            if (Aboard && !figureFade.Busy && figureFade.Amount >= 1f && figure.gameObject.activeSelf)
                figure.gameObject.SetActive(false); // (gone from his rock)
            if (shopInAt >= 0f && Time.time >= shopInAt)
            {
                shopInAt = -1f;
                shopFade?.In(1.1f);
                stallFade?.In(1.6f);
            }
            if (figure.gameObject.activeInHierarchy && State != Stage.Aboard)
            {
                // A soul breathes a little: a slow bob and sway (more of a fidget while they're about him).
                float t = Time.time, fret = State == Stage.Stranded ? 2.2f : 1f;
                figure.SetPositionAndRotation(basePosition + Vector3.up * (0.02f * Mathf.Sin(t * 1.1f * fret)),
                    baseRotation * Quaternion.Euler(1.5f * Mathf.Sin(t * 0.7f * fret), 3f * (fret - 1f) * Mathf.Sin(t * 0.5f), 2f * Mathf.Sin(t * 0.9f + 1f)));
            }
        }

        // The last of them gone, the cage opened: they won't re-form round him again (Rest or no).
        void Free()
        {
            State = Stage.Freed;
            spoken = false;
            OpenCage(false);
            Disperse(true);                // (those already scattered, out of the world at once)
            Invoke(nameof(DisperseAll), 4f); // (and the last, once its fall has played out)
        }

        void DisperseAll() => Disperse(false);

        void OpenCage(bool already)
        {
            if (cageDoor == null || doorOpenedAt >= 0f)
                return;
            doorOpenedAt = already ? Time.time - 10f : Time.time;
            if (already)
                cageDoor.localRotation = doorShut * Quaternion.Euler(0f, doorOpenAngle, 0f);
            else
                Sfx.Instance?.GateOpen(cageDoor.position + Vector3.up);
        }

        void Disperse(bool scatteredOnly)
        {
            foreach (var s in guards)
                if (s != null && (!scatteredOnly || s.CurrentState == Soured.State.Scattered))
                    s.gameObject.SetActive(false); // (out of the world's list: not re-formed on a Rest)
        }

        // Taking the oars at his rock, freed: he comes aboard (thinning away from the rock, gathering in the bow).
        void OnBoarded()
        {
            if (State != Stage.Freed || boatFigure == null || boat == null || islet == null)
                return;
            if (Flat(boat.transform.position - islet.mooring.position).magnitude > boardReach)
                return;
            State = Stage.Aboard;
            figureFade.Out(0.9f);
            boatFigure.SetActive(true);
            boatFade.Set(1f);
            boatInAt = Time.time + 0.5f;
            Sfx.Instance?.SoulAbsorb(basePosition + Vector3.up * 0.6f);
        }

        // Put in somewhere: at the respite's landing, he goes ashore to his shop; anywhere else, he stays in the bow.
        void OnAshore(Dock dock)
        {
            if (!Aboard)
                return;
            if (dock != home)
            {
                if (dock != islet && aboardElsewhere != null && aboardElsewhere.Length > 0 && apprentice != null)
                    apprentice.ShowMenu(new Conversation(displayName, boatFigure.transform.position + Vector3.up, aboardElsewhere));
                return;
            }
            Arrive();
            if (apprentice != null && arrived != null && arrived.Length > 0)
                apprentice.ShowMenu(new Conversation(displayName, boatFigure.transform.position + Vector3.up, arrived));
        }

        void Arrive()
        {
            State = Stage.Rescued;
            boatFade.Out(1.0f);
            if (shop != null)
            {
                shop.gameObject.SetActive(true);
                shopFade.Set(1f);
            }
            if (stall != null)
            {
                stall.SetActive(true);
                stallFade.Set(1f);
            }
            shopInAt = Time.time + 0.8f;
            Sfx.Instance?.SoulAbsorb(boatFigure.transform.position + Vector3.up * 0.6f);
            Invoke(nameof(HideBoatFigure), 1.2f);
        }

        void HideBoatFigure()
        {
            if (boatFigure != null && State == Stage.Rescued)
                boatFigure.SetActive(false);
        }

        // Loading a save: "Stage:embersSold".
        public void Restore(string saved)
        {
            var parts = saved.Split(':');
            if (shop != null && parts.Length > 1 && int.TryParse(parts[1], out int sold))
                shop.EmbersSold = sold;
            if (!System.Enum.TryParse(parts[0], out Stage stage) || stage == Stage.Stranded)
                return;
            State = stage == Stage.Rescued ? Stage.Rescued : Stage.Freed;
            OpenCage(true);
            foreach (var s in guards)
                if (s != null)
                    s.gameObject.SetActive(false);
            if (State == Stage.Rescued)
            {
                figure.gameObject.SetActive(false);
                if (shop != null)
                {
                    shop.gameObject.SetActive(true);
                    shopFade.Set(0f);
                }
                if (stall != null)
                {
                    stall.SetActive(true);
                    stallFade.Set(0f);
                }
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
