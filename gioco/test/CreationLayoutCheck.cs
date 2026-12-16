using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;
using Sanzen.Gameplay;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-195, l'impaginazione della schermata del personaggio: a 1280×720, 1920×1080 e 2560×1440, in ogni scheda,
/// nessun riquadro, etichetta o anteprima si disegna sopra un altro, e i testi e le anteprime di un riquadro stanno dentro il
/// riquadro; i riquadri di un elenco hanno tutti la stessa misura. Il motore headless non disegna: si guardano i rettangoli
/// dei Control, come li ha messi l'impaginazione.
/// Poi le anteprime dei pezzi: ogni voce che non è una tinta è un riquadro col suo pezzo addosso al corpo base, coi colori scelti,
/// e dentro l'inquadratura; un pezzo scelto non le ridisegna, un colore sì, una volta; il corpo delle anteprime non lavora a ogni
/// fotogramma.
/// </summary>
public static class CreationLayoutCheck
{
    private static readonly Vector2I[] Sizes = [new(1280, 720), new(1920, 1080), new(2560, 1440)];

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var window = host.GetWindow();
        var before = window.Size;
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await Frames(host, 1);
        try
        {
            if (main.Menu is not { } menu)
            {
                failures.Add("impaginazione: la scena principale non mostra il menu");
                return failures;
            }

            var screen = menu.CharacterCreation;
            if (screen.Look.Pieces.Count != 0)
            {
                failures.Add($"anteprime: col menu aperto ci sono già {screen.Look.Pieces.Count} anteprime");
            }

            menu.NewGameButton.EmitSignal(BaseButton.SignalName.Pressed);
            menu.NewGameScreen.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (!screen.Visible)
            {
                failures.Add("impaginazione: «Avanti» non apre la schermata del personaggio");
                return failures;
            }

            foreach (var size in Sizes)
            {
                await Resize(host, size);
                foreach (var tab in CreationTabs.All)
                {
                    screen.ShowTab(tab);
                    await Frames(host, 2);
                    failures.AddRange(Overlaps(screen.TabList(tab), $"a {size.X}×{size.Y} nella scheda {tab}"));
                }
            }

            screen.ShowTab(CreationTab.Lineage);
            failures.AddRange(Previews(screen.Look, main.Wardrobe!));

            // La descrizione intera del riquadro col focus si legge sotto le schede, anche col controller.
            var last = screen.JobButtons[^1];
            last.GrabFocus();
            if (screen.Detail.Text != screen.Choices.Jobs[^1].DescriptionKey || !screen.Detail.IsVisibleInTree())
            {
                failures.Add($"impaginazione: col focus su {last.Name} sotto le schede si legge «{screen.Detail.Text}»");
            }

            // Tornando al salvataggio le anteprime si liberano, e riaprendo il personaggio ci sono di nuovo.
            screen.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
            var dropped = screen.Look.Pieces.Count;
            menu.NewGameScreen.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (dropped != 0 || screen.Look.Pieces.Count == 0 || screen.Look.Pieces.Any(card => card.GetParent() is null))
            {
                failures.Add($"anteprime: tornando al salvataggio restano {dropped} anteprime, e riaprendo sono {screen.Look.Pieces.Count}");
            }
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            window.Size = before;
            await Frames(host, 2);
        }

        return failures;
    }

    // Ciò che si vede: le etichette, i riquadri e le anteprime. Due che non stanno uno dentro l'altro non si toccano; ciò che sta
    // dentro un riquadro sta tutto nel suo rettangolo.
    private static List<string> Overlaps(Node root, string where)
    {
        var failures = new List<string>();
        var pieces = root.FindChildren("*", nameof(Control), true, false).OfType<Control>()
            .Where(control => control is Label or BaseButton or SubViewportContainer && control.IsVisibleInTree() && control.Size is { X: > 0f, Y: > 0f })
            .ToList();
        for (var i = 0; i < pieces.Count; i++)
        {
            var a = pieces[i];
            var rectA = a.GetGlobalRect();
            for (var j = i + 1; j < pieces.Count; j++)
            {
                var b = pieces[j];
                var rectB = b.GetGlobalRect();
                if (a.IsAncestorOf(b) || b.IsAncestorOf(a))
                {
                    var (outer, inner) = a.IsAncestorOf(b) ? (rectA, rectB) : (rectB, rectA);
                    if (!outer.Grow(1f).Encloses(inner))
                    {
                        failures.Add($"impaginazione: {where} {Name(a.IsAncestorOf(b) ? b : a)} {inner} esce dal suo riquadro {outer}");
                    }

                    continue;
                }

                if (rectA.Intersection(rectB).Area > 1f)
                {
                    failures.Add($"impaginazione: {where} {Name(a)} {rectA} si sovrappone a {Name(b)} {rectB}");
                }
            }
        }

        foreach (var list in root.FindChildren("*", nameof(Container), true, false).OfType<Container>())
        {
            var cards = list.GetChildren().OfType<Control>().Where(control => control is ChoiceCard or PieceCard && control.IsVisibleInTree()).ToList();
            if (cards.Select(card => card.Size).Distinct().Count() > 1)
            {
                failures.Add($"impaginazione: {where} i riquadri di {list.Name} hanno misure diverse: {string.Join(", ", cards.Select(card => card.Size).Distinct())}");
            }
        }

        return [.. failures.Take(8)];
    }

    private static List<string> Previews(AppearancePicker picker, Wardrobe wardrobe)
    {
        var failures = new List<string>();
        var content = wardrobe.Content;
        var chosen = picker.Chosen!;
        foreach (var slot in AppearanceSlots.All.Where(slot => !AppearanceSlots.IsDye(slot)))
        {
            var ids = AppearanceSlots.Choices(content, slot);
            var cards = picker.OptionsOf(slot).OfType<PieceCard>().ToList();
            if (!cards.Select(card => card.PieceId).SequenceEqual(ids))
            {
                failures.Add($"anteprime: {slot} ha i riquadri {string.Join(", ", cards.Select(card => card.PieceId))}, attese le voci {string.Join(", ", ids)}");
                continue;
            }

            GD.Print($"[test-game] anteprime: {slot} in {cards.Count} riquadri, la camera vede {cards[0].Camera.Size:0.00} m attorno a {cards[0].Camera.Position}");
            foreach (var card in cards)
            {
                var expected = AppearanceSlots.Preview(content, chosen, slot, card.PieceId);
                if (card.Body.Look != expected || card.NameLabel.Text != AppearanceSlots.NameKey(slot, card.PieceId))
                {
                    failures.Add($"anteprime: il riquadro {card.PieceId} di {slot} ha addosso {card.Body.Look}, atteso {expected}");
                }

                if (Shown(card.Body, slot) is not { } mesh)
                {
                    if (slot is not (AppearanceSlot.Hair or AppearanceSlot.Beard) || content.Wearables.Get(new(card.PieceId)).Model is not null)
                    {
                        failures.Add($"anteprime: il riquadro {card.PieceId} di {slot} non mostra il pezzo");
                    }

                    continue;
                }

                var view = new Rect2(Vector2.Zero, card.Viewport.Size);
                var box = mesh.GlobalTransform * mesh.GetAabb();
                var outside = Enumerable.Range(0, 8).Select(corner => card.Camera.UnprojectPosition(box.GetEndpoint(corner))).Where(point => !view.Grow(1f).HasPoint(point)).ToList();
                if (outside.Count > 0)
                {
                    failures.Add($"anteprime: il pezzo {card.PieceId} di {slot} esce dall'inquadratura: {outside[0]} in {view.Size}");
                }

                foreach (var node in card.Viewport.FindChildren("*", "Node", true, false).Where(node => (node.IsProcessing() || node.IsPhysicsProcessing()) && node.CanProcess()))
                {
                    failures.Add($"anteprime: nel riquadro {card.PieceId} {node.Name} lavora a ogni fotogramma");
                }
            }
        }

        // Un pezzo scelto non ridisegna le anteprime; un colore sì, ognuna una volta.
        var draws = picker.Pieces.Select(card => card.Draws).ToList();
        Next(picker, AppearanceSlot.Hair);
        Next(picker, AppearanceSlot.Top);
        if (!picker.Pieces.Select(card => card.Draws).SequenceEqual(draws))
        {
            failures.Add("anteprime: scegliendo un altro pezzo le anteprime si ridisegnano");
        }

        Next(picker, AppearanceSlot.TopDye);
        if (!picker.Pieces.Select(card => card.Draws).SequenceEqual(draws.Select(count => count + 1)))
        {
            failures.Add($"anteprime: cambiando il colore del vestito le anteprime si ridisegnano {string.Join(", ", picker.Pieces.Select((card, index) => card.Draws - draws[index]).Distinct())} volte, attesa una");
        }

        picker.Restart();
        return [.. failures.Take(12)];
    }

    private static void Next(AppearancePicker picker, AppearanceSlot slot)
    {
        var options = picker.OptionsOf(slot);
        var at = options.ToList().FindIndex(option => option.ButtonPressed);
        options[(at + 1) % options.Count].EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static MeshInstance3D? Shown(ModularRig body, AppearanceSlot slot) => slot switch
    {
        AppearanceSlot.Eyes => body.Mounted(Wardrobe.FaceSocket)?.GetNodeOrNull<MeshInstance3D>("Skeleton3D/Mesh"),
        AppearanceSlot.Hair => Wardrobe.Worn(body, WearablePart.Hair),
        AppearanceSlot.Beard => Wardrobe.Worn(body, WearablePart.Beard),
        AppearanceSlot.Top => Wardrobe.Worn(body, WearablePart.Top),
        AppearanceSlot.Bottom => Wardrobe.Worn(body, WearablePart.Bottom),
        _ => Wardrobe.Worn(body, WearablePart.Shoes),
    };

    private static string Name(Control control) => control is Label label ? $"«{label.Text}»" : control.Name;

    private static async Task Resize(Node host, Vector2I size)
    {
        host.GetWindow().Size = size;
        await Frames(host, 2);
        host.GetWindow().Size = size;
        await Frames(host, 2);
    }

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
