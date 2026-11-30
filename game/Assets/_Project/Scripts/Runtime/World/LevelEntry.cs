using UnityEngine;

namespace MyGame
{
    // What a built thing is in its level's file (the map editor, 2026-11-30: docs/notes/map-editor.md): a marker, a prop
    // or a floor, by its id. The scene builder puts every piece made for one entry (a bonfire's pit, flames, light) under
    // one object carrying this, so the Unity level editor can move it as one and write it back to the file. Does nothing
    // in play.
    [DisallowMultipleComponent]
    public sealed class LevelEntry : MonoBehaviour
    {
        public string level;   // the level's file name, without .json ("the_hub")
        public string id;      // its entry's id in that file
        public string kind;    // "marker", "prop", "floor"
        public string code;    // a marker's code ("LT"); a prop's model ("Environment/hub_gen_boulder")
        public bool derivedYaw; // (built facing a way of the builder's own, not a yaw of its own in the file)
    }
}
