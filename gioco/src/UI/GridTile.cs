using Godot;

namespace Sanzen.UI;

/// <summary>Il riquadro di una pila nella griglia (SNZ-81): la cornice alla misura dell'oggetto, l'icona e il numero della pila (vuoto se è uno).</summary>
public sealed record GridTile(Panel Frame, TextureRect Icon, Label Count);
