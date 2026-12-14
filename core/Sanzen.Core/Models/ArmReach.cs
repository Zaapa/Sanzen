using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Porta una mano dove serve, piegando il braccio del minimo che basta (<see cref="DrawMotion"/>): il gomito si apre o si chiude quanto chiede la
/// distanza, la spalla punta, il polso gira, e ciò che il polso non può lo fa l'avambraccio girando su di sé. Se è troppo lontana ci va vicino.
/// Ogni osso resta nei <see cref="BendLimits"/>. Non crea memoria.
/// </summary>
internal sealed class ArmReach(PoseRig rig)
{
    private const float MostElbow = 88f;

    // Il braccio non si stende mai del tutto, in gradi: vicino al dritto il gomito scatterebbe, e la mano ci guadagnerebbe un niente.
    private const float SoftElbow = 15f;

    // Se il polso non arriva al verso giusto il pugno finisce di lato: si ripunta la mano così che il pugno torni sull'elsa.
    private const int Tries = 4;

    /// <summary>
    /// Il pugno della mano <paramref name="hand"/>, che sta a <paramref name="fist"/> da lei, va su <paramref name="goal"/>, nello spazio del modello,
    /// per la parte <paramref name="weight"/>; <paramref name="posed"/> si aggiorna.
    /// </summary>
    public void Reach(int hand, ModelPose fist, ModelPose goal, float weight, Quaternion[] rotations, Vector3[] positions, ModelPose[] posed)
    {
        var forearm = rig.Parents[hand];
        var upper = rig.Parents[forearm];
        var chest = posed[rig.Parents[upper]];
        var shoulder = chest.Apply(rig.Rests[upper].Position + positions[upper]);
        var inChest = chest.Rotation * rig.Rests[upper].Rotation;
        var (toElbow, toHand) = (rig.Rests[forearm].Position, rig.Rests[hand].Position);
        var (a, b) = (toElbow.Length(), toHand.Length());
        var along = toHand / b;
        var drawn = TurnAround(along, rotations[forearm]);
        var wantedHand = goal.Rotation * Quaternion.Conjugate(fist.Rotation);

        // Il gomito: verso dove è già piegato, e quanto chiede la distanza.
        var axis = Vector3.Cross(along, Vector3.Transform(along, rotations[forearm]));
        axis = axis.LengthSquared() > 1e-4f ? Vector3.Normalize(axis) : Vector3.UnitX;
        var (arm, lower, wrist, turned) = (Quaternion.Identity, Quaternion.Identity, Quaternion.Identity, wantedHand);
        for (var tries = 0; tries < Tries; tries++)
        {
            var target = goal.Position - Vector3.Transform(fist.Position, turned) - shoulder;
            var bend = MathF.Acos(Math.Clamp((target.LengthSquared() - (a * a) - (b * b)) / (2f * a * b), -1f, 1f));
            bend = Math.Min(MathF.Sqrt((bend * bend) + MathF.Pow(float.DegreesToRadians(SoftElbow), 2f)), float.DegreesToRadians(MostElbow));
            var elbow = Quaternion.CreateFromAxisAngle(axis, bend);

            // La spalla: la mano, col gomito così, sulla riga che va dove serve.
            var reach = toElbow + Vector3.Transform(toHand, elbow);
            arm = BendLimits.Clamp(Quaternion.Normalize(Between(Vector3.Transform(reach, rotations[upper]), Vector3.Transform(target, Quaternion.Conjugate(inChest))) * rotations[upper]), BendLimits.Joint);

            // Il polso: il giro attorno all'avambraccio lo fa l'avambraccio, fin dove può. Fra i due sensi in cui ci si arriva, quello verso cui è
            // già girato: se no al confine fra i due scatterebbe dall'altra parte.
            var inUpper = inChest * arm * rig.Rests[forearm].Rotation;
            wrist = Quaternion.Conjugate(inUpper * elbow * rig.Rests[hand].Rotation) * wantedHand;
            var turn = drawn + MathF.IEEERemainder(TurnAround(along, wrist) - drawn, MathF.Tau);
            var most = MathF.Acos(Math.Clamp(MathF.Cos(float.DegreesToRadians(BendLimits.Joint / 2f)) / MathF.Cos(bend / 2f), -1f, 1f)) * 2f;
            var roll = Quaternion.CreateFromAxisAngle(along, Math.Clamp(turn, -most, most));
            lower = Quaternion.Normalize(elbow * roll);
            wrist = BendLimits.Clamp(Quaternion.Normalize(Quaternion.Conjugate(roll) * wrist), BendLimits.Of("hand_r"));
            turned = inUpper * lower * rig.Rests[hand].Rotation * wrist;
        }

        rotations[upper] = Quaternion.Slerp(rotations[upper], arm, weight);
        rotations[forearm] = BendLimits.Clamp(Quaternion.Slerp(rotations[forearm], lower, weight), BendLimits.Joint);
        rotations[hand] = Quaternion.Slerp(rotations[hand], wrist, weight);
        posed[upper] = chest.Compose(new ModelPose(rig.Rests[upper].Rotation * rotations[upper], rig.Rests[upper].Position + positions[upper]));
        posed[forearm] = posed[upper].Compose(new ModelPose(rig.Rests[forearm].Rotation * rotations[forearm], toElbow + positions[forearm]));
        posed[hand] = posed[forearm].Compose(new ModelPose(rig.Rests[hand].Rotation * rotations[hand], toHand + positions[hand]));
    }

    // Quanto una rotazione gira su un asse, in radianti.
    private static float TurnAround(Vector3 axis, Quaternion rotation) =>
        MathF.IEEERemainder(2f * MathF.Atan2(Vector3.Dot(new Vector3(rotation.X, rotation.Y, rotation.Z), axis), rotation.W), MathF.Tau);

    // La rotazione più corta da un verso all'altro.
    private static Quaternion Between(Vector3 from, Vector3 to)
    {
        var (one, other) = (Vector3.Normalize(from), Vector3.Normalize(to));
        var dot = Vector3.Dot(one, other);
        return dot < -0.9999f ? Quaternion.Identity : Quaternion.Normalize(new Quaternion(Vector3.Cross(one, other), 1f + dot));
    }
}
