using UnityEngine;

namespace MyGame
{
    // The Ferryman's journal on his desk (2026-11-26, the user: "the journal of the ferryman giving the synopsis of
    // what's going on"): Read it and its next page comes up like a find (Apprentice.AnnounceFind), round again after
    // the last. The world's voice: sincere, never joking (docs/brief.md, Tone and voice). The pages are set by the
    // scene builder (MainSceneBuilder.JournalPages).
    public sealed class Journal : MonoBehaviour, IInteractable
    {
        public string title = "The Ferryman's journal";
        [TextArea] public string[] pages = { "" };
        public float interactRadius = 1.3f;

        public int Page { get; private set; }   // (the next page to read)
        public int Read { get; private set; }   // (tests)

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);

        public Vector3 InteractPosition => transform.position;
        public float InteractRadius => interactRadius;
        public bool Available => pages != null && pages.Length > 0;
        public string PromptLabel => Read == 0 ? "Read the journal" : "Turn the page";

        public void Interact(Apprentice by)
        {
            if (!Available)
                return;
            int page = Page;
            Page = (Page + 1) % pages.Length;
            Read++;
            by.AnnounceFind($"{title} ({page + 1}/{pages.Length})", pages[page]);
        }
    }
}
