using UnityEngine;

namespace MyGame
{
    // What a built thing is in its level's file (the map editor, 2026-11-30: docs/notes/map-editor.md): a marker or a
    // prop, by its id. The scene builder puts every piece made for one entry (a bonfire's pit, flames, light) under one
    // object carrying this (or, for a set piece made of several markers' things, tags each marker's own object), so the
    // Unity level editor can move, turn and scale it as one and write it back to the file. Does nothing in play.
    [DisallowMultipleComponent]
    public sealed class LevelEntry : MonoBehaviour
    {
        public string level;    // the level's file name, without .json ("the_hub")
        public string id;       // its entry's id in that file
        public string kind;     // "marker", "prop"
        public string code;     // a marker's code ("LT"); a prop's model ("Environment/hub_gen_boulder")
        public string label;    // a marker placed in the editor: its label (a word in it can change what's built)
        // Its yaw: the one it was built with (NaN: a set piece whose yaw the builder works out where it can't be given,
        // as a hook post's, facing its pair) and how this object was turned then; turned since, the file's yaw is the
        // built one plus the turn. `derivedYaw`: built facing a way of the builder's own (written only once turned).
        public float builtYaw;
        public float turnAtBuild;
        public bool derivedYaw;
        public float unitScale = 1f; // (this object's scale that means the file's scale 1)
    }
}
