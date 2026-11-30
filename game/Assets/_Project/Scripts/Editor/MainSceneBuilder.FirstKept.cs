using MyGame;
using UnityEditor;
using UnityEngine;

// The First of the Kept (FirstKept; first_kept_gen.py: a Kept grown huge, 3.6 m, on the Kept's skeleton and clips, with
// its own Slam and the Swipe mirrored as its Backhand): the Hold's Boss since 2026-11-23, in place of the Hold, That
// Would Not Let Go (shelved). It stands pressed into the chamber's north wall over the way out, tears free at half, and
// melts into the floor when it's beaten, the way out open behind it.
public static partial class MainSceneBuilder
{
    // `at`: where it stands, its back to the wall; `yaw`: facing out into its chamber. `wayOut`: what blocks the tunnel
    // behind it till it falls (none in a lab).
    const float FirstKeptOffWall = 1.25f; // (where it stands, off the wall it's pressed into: its body against it)

    static FirstKept FirstKeptBoss(string name, Vector3 at, float yaw, Collider wayOut = null)
    {
        var go = Place("Characters/first_kept", at, yaw);
        go.name = name;
        var controller = go.AddComponent<CharacterController>();
        controller.center = new Vector3(0f, 1.8f, 0f);
        controller.height = 3.6f;
        controller.radius = 0.95f;
        controller.minMoveDistance = 0f;
        var s = go.AddComponent<FirstKept>();
        s.maxHealth = 240f;         // (the first Boss, and quick: about twenty blows of the first oar)
        s.radius = 1.0f;
        s.staggerCapacity = 90f;
        s.staggerDuration = 1.0f;
        s.knockbackResistance = 1f;
        s.aggroRadius = 12f;
        s.viewHalfAngle = 180f;
        s.noticeCloseRadius = 6f;
        s.chaseSpeed = 1.3f;
        s.freeSpeed = 1.3f;         // (its Walk's feet are planted for about this, at its size)
        s.turnSpeed = 70f;          // (heavy: it turns after you slowly; get round it)
        s.leashRadius = 30f;
        s.giveUpRange = 30f;
        s.obols = 400;
        s.eyeHeight = 2.9f;
        s.barHeight = 4.2f;
        s.deathDuration = 2.4f;
        s.dissolveDuration = 1.6f;
        s.fareMotes = 120;
        s.attackRange = 3.3f;
        // The Swipe (its right arm: the Kept's, at its size): from high on its right, down across in front.
        s.primary = new SouredAttack
        {
            name = "Swipe", windupClip = "Windup", strikeClip = "Swipe", recoverClip = "Recover",
            telegraph = 1.0f, strike = 0.42f, recover = 1.0f, impactAt = 0.45f,
            lunge = 0.6f, maxLunge = 1.2f, trackUntil = 0.7f, damage = 12f, reach = 3.4f, arc = 100f, knockback = 7f,
            windupSound = Clips("kept_windup"), swingSound = Clips("kept_swipe"), swingPitch = 0.6f,
        };
        // The Backhand (its left: the Swipe's mirror), when you're to its left.
        s.backhand = s.primary.Copy();
        s.backhand.name = "Backhand";
        s.backhand.windupClip = "BackWindup";
        s.backhand.strikeClip = "Backhand";
        s.backhand.recoverClip = "BackRecover";
        // The Slam: both arms lifted to its head, a tremble, and down on the floor in front; they stay there a moment
        // (the long recovery: your opening). Slower to come, harder, short and narrow.
        s.slam = new SouredAttack
        {
            name = "Slam", windupClip = "SlamWindup", strikeClip = "Slam", recoverClip = "SlamRecover",
            telegraph = 1.3f, strike = 0.4f, recover = 1.4f, impactAt = 0.5f,
            lunge = 0.4f, maxLunge = 1.0f, trackUntil = 0.65f, damage = 20f, reach = 3.0f, arc = 45f, knockback = 9f,
            windupSound = Clips("the_hold_slam_draw"), swingSound = Clips("kept_swipe"), swingPitch = 0.5f,
            impactSound = Clips("the_hold_slam"),
        };
        s.wayOut = wayOut;
        s.music = new[]
        {
            AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "Music/music_the_hold_1.wav"),
            AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "Music/music_the_hold_turned.wav"),
        };
        s.impactSound = Clips("kept_impact");
        s.impactPitch = 0.6f;
        s.hurtSound = Clips("kept_hurt");
        s.deathSound = Clips("kept_death");
        s.tearSound = Clips("kept_emerge");
        // Every blow's swipe, by the claws of the arm that strikes (as the Kept's: tip to palm).
        Swoosh(go, "HandR", "KeptClaw", SouredSwoosh, 0.18f, "KeptPalm", 0f, "Swipe", "Slam");
        Swoosh(go, "HandL", "KeptClaw", SouredSwoosh, 0.18f, "KeptPalm", 0f, "Backhand", "Slam");
        return s;
    }
}
