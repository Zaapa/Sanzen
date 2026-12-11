namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Un comando legato a un'azione, descritto senza Godot: un tasto col nome che gli dà il motore, un
/// pulsante del mouse o del controller col suo indice, o una levetta con l'asse e il verso.
/// </summary>
/// <param name="Code">L'indice del pulsante o dell'asse; 0 per un tasto.</param>
/// <param name="Direction">Il verso della levetta, -1 o +1; 0 per gli altri comandi.</param>
/// <param name="KeyName">Il nome del tasto (es. <c>A</c>, <c>Space</c>); solo per i tasti.</param>
public sealed record InputBinding(InputBindingKind Kind, int Code, int Direction, string? KeyName)
{
    public static InputBinding Key(string keyName) => new(InputBindingKind.Key, 0, 0, keyName);

    public static InputBinding MouseButton(int button) => new(InputBindingKind.MouseButton, button, 0, null);

    public static InputBinding GamepadButton(int button) => new(InputBindingKind.GamepadButton, button, 0, null);

    public static InputBinding GamepadAxis(int axis, float value) => new(InputBindingKind.GamepadAxis, axis, Math.Sign(value), null);

    /// <summary>Vero per tastiera e mouse, falso per il controller.</summary>
    public bool IsKeyboardMouse => Kind is InputBindingKind.Key or InputBindingKind.MouseButton;
}
