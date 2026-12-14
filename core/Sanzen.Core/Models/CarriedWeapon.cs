using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Un'arma addosso a un personaggio, coi suoi due posti e la strada dall'uno all'altro (ARCHITETTURA §7.4 «Le armi riposte»). Le pose sono in
/// metri del modello, rispetto all'osso; nessun numero sta nel codice: li dice la scena della classe.
/// </summary>
/// <param name="HandBone">L'osso che la porta: <c>hand_r</c>, <c>hand_l</c> o <c>forearm_l</c>. L'ultima lettera dice quale braccio la estrae.</param>
/// <param name="InHand">Dove ci sta.</param>
/// <param name="StowBone">L'osso su cui sta riposta.</param>
/// <param name="Hanger">Ciò a cui è appesa, come il fodero: il suo perno e il suo giro sull'osso. Senza, l'osso.</param>
/// <param name="Stowed">Dove sta rispetto a <paramref name="Hanger"/>.</param>
/// <param name="Way">Di quanto si sposta, rispetto a <paramref name="Hanger"/>, per uscire dal suo posto prima che la mano la porti via.</param>
/// <param name="Lean">Quanto <paramref name="Hanger"/> gira verso la mano mentre esce.</param>
public sealed record CarriedWeapon(string HandBone, ModelPose InHand, string StowBone, ModelPose Hanger, ModelPose Stowed, Vector3 Way, Quaternion Lean);
