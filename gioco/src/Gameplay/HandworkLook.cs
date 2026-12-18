using Sanzen.Core.Models;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.Gameplay;

/// <summary>
/// Come si vede un gesto del lavoro a mano (SNZ-276), uguale per chi lavora e per chi guarda: la clip <c>forge_</c> del corpo
/// (<see cref="CharacterMotion"/>), le scintille e il vapore (<see cref="HandworkBody"/>). Dalla SNZ-284 anche nel Laboratorio: le clip
/// <c>alch_</c>, il soffietto sopra il mestolo, la boccetta sotto il becco e tappata.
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
        HandworkPose.Pestle => CharacterMotion.AlchGrind,
        HandworkPose.Stir => CharacterMotion.AlchStir,
        HandworkPose.Distill => CharacterMotion.AlchDistillRemove,
        HandworkPose.Cork => CharacterMotion.AlchCork,
        _ => CharacterMotion.ForgeString,
    };

    /// <summary>
    /// La posa di un gesto visto da fuori: il segno dipende dall'attrezzo della sequenza (<paramref name="sequencePose"/>); nel Laboratorio
    /// (<paramref name="laboratory"/>, un lavoro col calderone) il soffietto è quello del calderone e il versamento quello del mortaio.
    /// </summary>
    public static HandworkPose PoseOf(HandworkGesture gesture, HandworkPose sequencePose, bool laboratory = false) => gesture switch
    {
        HandworkGesture.Bellows => laboratory ? HandworkPose.Stir : HandworkPose.Bellows,
        HandworkGesture.Pour => laboratory ? HandworkPose.Pestle : HandworkPose.Pour,
        HandworkGesture.Beat => HandworkPose.Pestle,
        HandworkGesture.Cut => HandworkPose.Distill,
        HandworkGesture.Fill => HandworkPose.Cork,
        HandworkGesture.Strike => HandworkPose.Hammer,
        HandworkGesture.Dip => HandworkPose.Quench,
        _ => sequencePose,
    };

    /// <summary>Il gesto <paramref name="gesture"/> com'è andato (<paramref name="hit"/>), nella posa <paramref name="pose"/>: la clip e gli effetti.</summary>
    public static void Gesture(CharacterAnimator animator, HandworkBody? body, HandworkGesture gesture, HandworkHit hit, HandworkPose pose)
    {
        body?.PlayTool(gesture);
        switch (gesture)
        {
            case HandworkGesture.Bellows when pose == HandworkPose.Stir:
                // Il soffietto del calderone: solo la sinistra, sopra il mestolo che gira.
                if (animator.ForgeGesture != CharacterMotion.AlchStir)
                {
                    animator.PlayForge(CharacterMotion.AlchStir);
                }

                animator.PlayForgeOver(CharacterMotion.AlchBlow);
                body?.Puff();
                break;
            case HandworkGesture.Bellows:
                animator.PlayForge(CharacterMotion.ForgeBellows);
                break;
            case HandworkGesture.Pour when pose == HandworkPose.Pestle:
                break;
            case HandworkGesture.Pour:
                animator.PlayForge(CharacterMotion.ForgePour);
                break;
            case HandworkGesture.Beat:
                // Il pestello va da sé, in ciclo, a tempo coi battiti: un gesto lo fa partire se non c'è.
                if (animator.ForgeGesture != CharacterMotion.AlchGrind)
                {
                    animator.PlayForge(CharacterMotion.AlchGrind);
                }

                break;
            case HandworkGesture.Cut:
                // Il primo taglio mette la boccetta sotto il becco, il secondo la toglie.
                animator.PlayForge(animator.ForgeGesture == CharacterMotion.AlchDistillPlace ? CharacterMotion.AlchDistillRemove : CharacterMotion.AlchDistillPlace);
                break;
            case HandworkGesture.Fill:
                animator.PlayForge(CharacterMotion.AlchCork);
                body?.Cork();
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
