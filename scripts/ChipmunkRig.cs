using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Plays the chipmunk's body animations (from assets/characters/chipmunk.glb, made by
/// tools/blender/meshy_chipmunk.py):
///
///   idle_loop     standing, breathing, tail sway, an ear flick (the default)
///   nervous_loop  while the turret is on it: hunched, arms in, tail tucked, head trembling
///   lose          shot: the head snaps back, then the head and arms flop forward and stay
///
/// Models without an AnimationPlayer (the old chipmunks) are left alone: every method just returns false.
/// </summary>
public static class ChipmunkRig
{
    public const string Idle = "idle_loop";
    public const string Nervous = "nervous_loop";
    public const string Lose = "lose";

    private const double Blend = 0.25;

    /// <summary>Starts the idle loop at a random point, so a table of chipmunks don't breathe in step.</summary>
    public static bool StartIdle(Node chipmunk)
    {
        if (Player(chipmunk) is not { } player || !player.HasAnimation(Idle))
            return false;

        Loop(player, Idle);
        Loop(player, Nervous);
        player.Play(Idle);
        player.Seek(GD.Randf() * player.GetAnimation(Idle).Length, update: true);
        return true;
    }

    /// <summary>Cross-fades to an animation (one of the constants above). False if the model can't.</summary>
    public static bool Play(Node chipmunk, string animation)
    {
        if (Player(chipmunk) is not { } player || !player.HasAnimation(animation))
            return false;

        if (player.CurrentAnimation != animation)
            player.Play(animation, customBlend: Blend);
        return true;
    }

    private static AnimationPlayer? Player(Node chipmunk) =>
        chipmunk.FindChild("AnimationPlayer", true, false) as AnimationPlayer;

    /// <summary>The import may not mark loops as looping; make sure.</summary>
    private static void Loop(AnimationPlayer player, string animation)
    {
        if (player.HasAnimation(animation))
            player.GetAnimation(animation).LoopMode = Animation.LoopModeEnum.Linear;
    }
}
