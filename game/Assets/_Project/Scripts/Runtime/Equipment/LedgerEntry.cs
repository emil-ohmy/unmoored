namespace MyGame
{
    // An entry in the Ledger (the character screen's): a kind of Soured, a miniboss or a Boss, written in the first
    // time the Apprentice scatters one (a Boss: beats it). What it is, where it's met, what it couldn't let go of, and
    // what's known of how to deal with it. In the order they're met on the way, Area by Area.
    public sealed class LedgerEntry
    {
        public enum Rank { Soured, Miniboss, Boss }

        public readonly string Id, Name, Area, Description, Known;
        public readonly Rank Kind;
        public readonly string Model; // its model, for the page (Characters/<Model>)

        LedgerEntry(string id, string name, Rank kind, string area, string model, string description, string known)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Area = area;
            Model = model;
            Description = description;
            Known = known;
        }

        public bool Standing => this != Moths && this != FatherMoth; // (on the page: a figure on its feet, facing you; a Moth's seen from above)

        // How high up it's framed on the page, metres from its feet (the Hour's cables run on up out of the picture).
        public float FramedBelow => this == OneWhoWaits ? 7.4f : float.MaxValue;

        public string KindLine => (Kind == Rank.Soured ? "Soured" : Kind == Rank.Miniboss ? "Miniboss" : "Boss") + "  ·  " + Area;

        const string Hold = "The Hold", DrownedCity = "The Drowned City", Orchard = "The Orchard of Last Autumn", LastHour = "The Hall of the Last Hour";

        public static readonly LedgerEntry TheKept = new LedgerEntry("kept", "The Kept", Rank.Soured, Hold, "kept",
            "What the walls let go of: small, hunched, black as wet tar, two pale eyes. Whoever they were, they've been kept so long that this is all that's left.",
            "Watch the long arm rise, then step from the swipe or block it. They're frail, but there's never only one.");

        public static readonly LedgerEntry Mourner = new LedgerEntry("mourner", "The Mourner", Rank.Soured, Hold, "mourner",
            "Tall and thin as a candle burnt down, a veil of tar over its face. It carries something small, wrapped in grey, against its chest, and it will not set it down. Come near what it carries and it comes at you, again and again, as if it can't stop.",
            "Its grief comes in threes: block one just as it lands and it breaks off, open. When it sinks low, it's coming a long way: step aside.");

        public static readonly LedgerEntry TheHold = new LedgerEntry("the_hold", "The Hold, That Would Not Let Go", Rank.Boss, Hold, "the_hold",
            "At the way out, the cave itself: a great face in the stone and two hands that would not let you leave. Whatever it was made of, it had held on so long it had forgotten how not to.",
            "A hand that slams down lies stunned a while: strike it (struck idle, it takes less). Wound both, and the face sags down within reach. At half it turns itself inside out, and there's nothing left to strike: keep out from under it, and let it break itself on the stone.");

        public static readonly LedgerEntry FirstKept = new LedgerEntry("first_kept", "The First of the Kept, Who Would Not Let Go", Rank.Boss, Hold, "first_kept",
            "The first soul the Ferryman ever kept, at the way out of his hold. Every one kept after it clung to it, and it held on to every one, until it was more of them than of itself.",
            "Pressed into the wall, it can only turn and reach: get in close, under its claws. At half it tears itself free and comes after you, and those clinging to it start to let go: deal with them, or keep moving.");

        public static readonly LedgerEntry Laden = new LedgerEntry("laden", "The Laden", Rank.Soured, DrownedCity, "laden",
            "Each carries all it ever owned, roped in a heap on its back. Come close and it lifts the heap like a shield: it would sooner be crushed under it than set it down.",
            "Get round it: the heap guards only its front, and the slam leaves it open a long while. The Hook tears the heap away.");

        public static readonly LedgerEntry LadenArcher = new LedgerEntry("laden_archer", "The Laden archer", Rank.Soured, DrownedCity, "laden_archer",
            "A Laden that let most of its heap go, and kept a bow. It keeps its distance and shoots: one arrow, or three.",
            "Rush it: it has no guard, and less to it. A sidestep or a dash slips the arrows.");

        public static readonly LedgerEntry Clinger = new LedgerEntry("clinger", "The Clinger", Rank.Soured, DrownedCity, "clinger",
            "They come in twos, circling, and leap onto your back to hold on, the way they once held on to someone. It was never you they wanted.",
            "Dash to throw one off, even out of breath. Scatter one and the other grows frantic.");

        public static readonly LedgerEntry Drowned = new LedgerEntry("drowned", "The Drowned", Rank.Soured, DrownedCity, "drowned",
            "They wait under the water, holding the breath they took as it closed over them, and rise to spit poison at whoever comes too near.",
            "A perfect block turns the spit back, and its own spit is the end of it. Hide, and it comes ashore looking for you. The Hook hauls it out.");

        public static readonly LedgerEntry Unparted = new LedgerEntry("unparted", "The Unparted, of the Last Embrace", Rank.Miniboss, DrownedCity, "unparted",
            "Two souls so long together that they grew into one great hunched thing: Hold, who carries, and Fast, who rides its back.",
            "Scatter Fast first and Hold goes berserk. Scatter Hold first and Fast weeps where it fell.");

        public static readonly LedgerEntry Anchoress = new LedgerEntry("anchoress", "The Antediluvian Anchoress, of Fleeting Memories", Rank.Boss, DrownedCity, "anchoress",
            "She chained the Ferryman's anchor to herself, fastened with his stolen Hook, so his ferry could never leave her. She keeps vigil in the drowned chapel still.",
            "Her anchor reaches further than it looks. Beaten, she gave up the Hook.");

        public static readonly LedgerEntry Moths = new LedgerEntry("moths", "The Moths", Rank.Soured, Orchard, "moth",
            "Pale and dusty, they circle a light, and come to yours. Each carries a memory; when one goes, the memory goes with it: a note, as from a music box.",
            "One at a time, each stalls, flaring, before it dives. A heavy swing goes through several; fire takes the whole flock.");

        public static readonly LedgerEntry Gleaners = new LedgerEntry("gleaners", "The Gleaners", Rank.Soured, Orchard, "gleaner",
            "After the harvest failed they went on gleaning, walking the rows at night with lanterns on long poles, picking the field over for grain that was never there.",
            "Hard to catch: it skips back from the oar, but not while it winds up to throw. Turn its fire back with a perfect block and it goes up at once. The Hook brings it close.");

        public static readonly LedgerEntry Threshers = new LedgerEntry("threshers", "The Threshers", Rank.Soured, Orchard, "thresher",
            "The orchard's old threshing machines, and the men who drove them, still in the seat, grown into the levers. They run the rows as if there were still a harvest to bring in.",
            "It charges straight and barely turns: step aside, and let it run into something. From the front the oar glances off; reach the driver from behind. Fire only stokes it. The Hook wrenches its chain off.");

        public static readonly LedgerEntry Watchman = new LedgerEntry("watchman", "Abner Wick, Who Merits Flame", Rank.Miniboss, Orchard, "watchman",
            "The man who worked the orchard, a scarecrow among scarecrows in the Unreaped Rows, still keeping watch over a harvest that never came.",
            "Straw: the oar goes through him. Turn his own fire back at him.");

        public static readonly LedgerEntry FatherMoth = new LedgerEntry("father_moth", "Father Moth, Who Gathered Autumn", Rank.Boss, Orchard, "father_moth",
            "The man who tended the orchard and its glasshouse. He gathered every memory of the last autumn, and they gathered to him, as Moths to a light, until he was the greatest of them.",
            "On the wing the oar can't reach him: dodge his leaves, block them, step between them, until his wings give out. Spent, he lies on the floor a while: that's the time. Fire burns him badly.");

        public static readonly LedgerEntry Punctual = new LedgerEntry("punctual", "The Punctual", Rank.Soured, LastHour, "punctual",
            "The household of the Hall, still keeping its hours. Where the heart was, a watch has grown; it does nothing that isn't on the beat.",
            "Listen: every blow lands on the tick. Block one right on the beat and it loses count, and stands lost until it finds the bar again.");

        public static readonly LedgerEntry Wound = new LedgerEntry("wound", "The Wound", Rank.Soured, LastHour, "wound",
            "The household's hounds. They wanted more time, and were given it a turn of a key at a time: they run as they did when they were young, run down, and wind themselves again.",
            "Outlast it: it slows as it runs down, and sits to wind its key. That's the time. The Stroke knocks the key loose.");

        public static readonly LedgerEntry Keener = new LedgerEntry("keener", "The Keener", Rank.Soured, LastHour, "keener",
            "The mourners who stopped the Hall's clocks at the minute of a death, and never let them go again. They keep the minute in their hands still, and keen it.",
            "Listen for the breath: a knell follows, rings rolling across the floor. Dash through them, in to it; it's frail, and doesn't last.");

        public static readonly LedgerEntry WidowHale = new LedgerEntry("widow", "The Widow Hale, Who Kept the Minute", Rank.Miniboss, LastHour, "widow",
            "The widow of the Hall, who stopped the great clock at the minute of the death, as her mourners stopped the small ones. If time runs, the death comes after all; so she kept vigil at its heart, in the belfry, and the hour never came.",
            "Held in the stillness, nothing touches her. Set one of the engine's parts going with the Stroke: in the time round it she can be hurt, and she'll come to stop it. Strike her while her hands are on it.");

        public static readonly LedgerEntry OneWhoWaits = new LedgerEntry("the_hour", "The One Who Waits, the Hour That Never Struck", Rank.Boss, LastHour, "the_hour",
            "The Hall's last hour, the one its mourners stopped the clocks to keep from striking, given a body: a robe, a dial for a face, long arms ending in a hammer and a blade, hung on cables in the room behind the great dial. It has waited there ever since for its time to come.",
            "Found as the Hall was left, stopped, it's a husk that a few blows bring down, and the hour never comes. Set the Hall going first and it fights in quarters, adding something at each. Hurt it too fast and it winds itself back: strike it while it winds.");

        public static readonly LedgerEntry[] All = { TheKept, Mourner, FirstKept, TheHold, Laden, LadenArcher, Clinger, Drowned, Unparted, Anchoress, Moths, Gleaners, Threshers, Watchman, FatherMoth, Punctual, Wound, Keener, WidowHale, OneWhoWaits };

        public static LedgerEntry ById(string id) => System.Array.Find(All, e => e.Id == id);

        // The entry a scattered Soured is written in as (none: it's part of a Boss, written in when the Boss is beaten;
        // or it has no soul, a scarecrow).
        public static LedgerEntry For(Soured s) => s switch
        {
            IBoss _ => null,
            MyGame.UnpartedHold _ => null,
            MyGame.HoldPart _ => null, // (a hand or the face of the Hold: written in when it's beaten)
            MyGame.Clinger c when c.mount != null => null, // (Fast, on Hold's back: the Unparted)
            MyGame.Scarecrow _ => null,
            MyGame.Kept _ => TheKept,
            MyGame.Mourner _ => Mourner,
            MyGame.LadenArcher _ => LadenArcher,
            MyGame.Laden _ => Laden,
            MyGame.Clinger _ => Clinger,
            MyGame.Drowned _ => Drowned,
            MyGame.Moth _ => Moths,
            MyGame.Gleaner _ => Gleaners,
            MyGame.Thresher _ => Threshers,
            MyGame.Punctual _ => Punctual,
            MyGame.Wound _ => Wound,
            MyGame.Keener _ => Keener,
            _ => null,
        };

        // The entry a beaten Boss is written in as.
        public static LedgerEntry For(IBoss boss) => boss switch
        {
            MyGame.Anchoress _ => Anchoress,
            MyGame.Unparted _ => Unparted,
            MyGame.Watchman _ => Watchman,
            MyGame.FatherMoth _ => FatherMoth,
            MyGame.TheHoldWall _ => TheHold,
            MyGame.FirstKept _ => FirstKept,
            MyGame.TheHour _ => OneWhoWaits,
            MyGame.Widow _ => WidowHale,
            _ => null,
        };
    }
}
