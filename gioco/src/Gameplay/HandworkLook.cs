using Sanzen.Core.Models;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.Gameplay;

/// <summary>
/// Come si vede un gesto del lavoro a mano (SNZ-276), uguale per chi lavora e per chi guarda: la clip <c>forge_</c> del corpo
/// (<see cref="CharacterMotion"/>), le scintille e il vapore (<see cref="HandworkBody"/>).
/// </summary>
public static class HandworkLook
{
    /// <summary>La clip con cui il corpo aspetta il primo gesto di una posa.</summary>
    public static string RestClip(HandworkPose pose) => pose switch
    {
        HandworkPose.Bellows => CharacterMotion.ForgeBellows,
        HandworkPose.Pour => CharacterMotion.ForgeQuenchLift,
        HandworkPose.Hammer => CharacterMotion.ForgeHammer,
        HandworkPose.Quench => CharacterMotion.ForgeQuenchLift,
        HandworkPose.Grind => CharacterMotion.ForgeGrind,
        HandworkPose.Rivet => CharacterMotion.ForgeRivet,
        _ => CharacterMotion.ForgeString,
    };

    /// <summary>La posa di un gesto visto da fuori: il segno dipende dall'attrezzo della sequenza (<paramref name="sequencePose"/>).</summary>
    public static HandworkPose PoseOf(HandworkGesture gesture, HandworkPose sequencePose) => gesture switch
    {
        HandworkGesture.Bellows => HandworkPose.Bellows,
        HandworkGesture.Pour => HandworkPose.Pour,
        HandworkGesture.Strike => HandworkPose.Hammer,
        HandworkGesture.Dip => HandworkPose.Quench,
        _ => sequencePose,
    };

    /// <summary>Il gesto <paramref name="gesture"/> com'è andato (<paramref name="hit"/>), nella posa <paramref name="pose"/>: la clip e gli effetti.</summary>
    public static void Gesture(CharacterAnimator animator, HandworkBody? body, HandworkGesture gesture, HandworkHit hit, HandworkPose pose)
    {
        switch (gesture)
        {
            case HandworkGesture.Bellows:
                animator.PlayForge(CharacterMotion.ForgeBellows);
                break;
            case HandworkGesture.Pour:
                animator.PlayForge(CharacterMotion.ForgePour);
                break;
            case HandworkGesture.Strike:
                animator.PlayForge(CharacterMotion.ForgeHammer);
                body?.Spark(hit, false);
                break;
            case HandworkGesture.Dip:
                animator.PlayForge(CharacterMotion.ForgeQuench);
                body?.Steam(true);
                break;
            case HandworkGesture.Sign:
                animator.PlayForge(RestClip(pose));
                if (pose == HandworkPose.Grind && hit != HandworkHit.Miss)
                {
                    body?.Spark(hit, true);
                }
                else if (pose == HandworkPose.Rivet)
                {
                    body?.Spark(hit, false);
                }

                break;
        }
    }
}
