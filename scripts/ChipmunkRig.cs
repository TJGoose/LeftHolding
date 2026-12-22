using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Plays the chipmunk's body animations (from assets/characters/chipmunk.glb, made by
/// tools/blender/meshy_chipmunk.py):
///
///   idle_a..idle_d  the developer's Meshy idles; while idling, a chipmunk plays them one after another in a
///                   random order (never the same one twice in a row), so the table doesn't move in step
///   nervous_loop    while the turret is on it: hunched, arms in, tail tucked, head trembling
///   lose            shot: the head snaps back, then the head and arms flop forward and stay
///
/// Models without an AnimationPlayer (the old chipmunks) are left alone: every method just returns false.
/// </summary>
public static class ChipmunkRig
{
    /// <summary>Pass to <see cref="Play"/> to go back to idling (picks one of <see cref="Idles"/>).</summary>
    public const string Idle = "idle";
    public const string Nervous = "nervous_loop";
    public const string Lose = "lose";

    public static readonly string[] Idles = { "idle_a", "idle_b", "idle_c", "idle_d" };

    private const double Blend = 0.25;
    private const double IdleBlend = 0.4;
    private const string HookedMeta = "lh_idle_hooked";

    /// <summary>Starts idling part-way through a random idle, so a table of chipmunks don't move in step.</summary>
    public static bool StartIdle(Node chipmunk)
    {
        if (Player(chipmunk) is not { } player || !HasIdles(player))
            return false;

        Hook(player);
        var idle = NextIdle(player, null);
        player.Play(idle);
        player.Seek(GD.Randf() * player.GetAnimation(idle).Length, update: true);
        return true;
    }

    /// <summary>Cross-fades to an animation (one of the constants above). False if the model can't.</summary>
    public static bool Play(Node chipmunk, string animation)
    {
        if (Player(chipmunk) is not { } player)
            return false;

        if (animation == Idle)
        {
            if (!HasIdles(player))
                return false;
            Hook(player);
            if (!IsIdle(player.CurrentAnimation) || !player.IsPlaying())
                player.Play(NextIdle(player, null), customBlend: Blend);
            return true;
        }

        if (!player.HasAnimation(animation))
            return false;
        if (player.CurrentAnimation != animation)
            player.Play(animation, customBlend: Blend);
        return true;
    }

    private static AnimationPlayer? Player(Node chipmunk) =>
        chipmunk.FindChild("AnimationPlayer", true, false) as AnimationPlayer;

    private static bool HasIdles(AnimationPlayer player) => player.HasAnimation(Idles[0]);

    private static bool IsIdle(string animation) => System.Array.IndexOf(Idles, animation) >= 0;

    /// <summary>A random idle this model has, other than the one just played.</summary>
    private static string NextIdle(AnimationPlayer player, string? previous)
    {
        var choices = new System.Collections.Generic.List<string>();
        foreach (var idle in Idles)
            if (idle != previous && player.HasAnimation(idle))
                choices.Add(idle);
        return choices.Count == 0 ? previous ?? Idles[0] : choices[(int)(GD.Randi() % (uint)choices.Count)];
    }

    /// <summary>Once per model: idles play once (no loop) and each one hands over to another when it ends;
    /// nervous_loop loops (the import may not mark it).</summary>
    private static void Hook(AnimationPlayer player)
    {
        if (player.HasMeta(HookedMeta))
            return;
        player.SetMeta(HookedMeta, true);

        foreach (var idle in Idles)
            if (player.HasAnimation(idle))
                player.GetAnimation(idle).LoopMode = Animation.LoopModeEnum.None;
        if (player.HasAnimation(Nervous))
            player.GetAnimation(Nervous).LoopMode = Animation.LoopModeEnum.Linear;

        player.AnimationFinished += finished =>
        {
            if (IsIdle(finished))
                player.Play(NextIdle(player, finished), customBlend: IdleBlend);
        };
    }
}
