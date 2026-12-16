namespace Sanzen.Gameplay;

/// <summary>
/// Una schermata che, aperta col focus, lascia camminare il personaggio (SNZ-81: l'inventario, perché in un dungeon mentre si raccoglie si
/// deve vedere e muoversi): il personaggio si muove, salta, scatta e si accovaccia, ma la camera e il combattimento restano fermi come con
/// ogni schermata, e il mouse resta all'interfaccia (<c>PointerControl</c>). Le altre schermate col focus tengono fermo il personaggio.
/// </summary>
public interface IWalkableScreen
{
}
