using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.UI;

/// <summary>Un'icona di stato sullo schermo (SNZ-302): il suo centro e che cosa dice.</summary>
/// <param name="At">Il centro, nelle coordinate di chi la disegna.</param>
/// <param name="Badge">Lo stato, quanto resta del suo tempo e le cariche.</param>
public readonly record struct StatusMark(Vector2 At, StatusBadge Badge);

/// <summary>
/// Le icone delle abilità e degli stati (SNZ-302): <c>res://asset/icone/abilita/&lt;id&gt;.png</c> per un'abilità e <c>stato_&lt;stato&gt;.png</c>
/// per uno stato, disegnate da chi fa i modelli (SNZ-303). Finché un file manca l'icona è <c>null</c> e chi la mostra usa il suo ripiego.
/// Si caricano una volta sola.
/// </summary>
public static class HudIcons
{
    public const string Folder = "res://asset/icone/abilita";

    private static readonly Dictionary<string, Texture2D?> Loaded = [];

    /// <summary>L'icona di un'abilità, o <c>null</c> se non c'è ancora.</summary>
    public static Texture2D? Of(AbilityId ability) => Load(ability.Value);

    /// <summary>
    /// L'icona di un nodo dell'albero di una classe (SNZ-351, disegnate in SNZ-380): per un nodo che sblocca un'abilità quella dell'abilità, per gli
    /// altri <c>&lt;nodo&gt;.png</c>; <c>null</c> se non c'è ancora.
    /// </summary>
    public static Texture2D? Of(ClassNodeDef node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Effect is AbilityNodeEffectDef ability ? Of(ability.Ability) : Load(node.Id.Value);
    }

    /// <summary>Lo stemma di una classe (SNZ-351, SNZ-380), <c>stemma_&lt;classe&gt;.png</c>; <c>null</c> se non c'è ancora.</summary>
    public static Texture2D? CrestOf(ClassId characterClass) => Load(CrestPrefix + characterClass.Value);

    private const string CrestPrefix = "stemma_";

    /// <summary>L'icona di uno stato, o <c>null</c> se non c'è (la protezione non ne ha: è lo scudo d'oro, disegnato).</summary>
    public static Texture2D? Of(StatusBadgeKind kind) => kind switch
    {
        StatusBadgeKind.Burning => Load("stato_burn"),
        StatusBadgeKind.Frozen or StatusBadgeKind.Chilled or StatusBadgeKind.Tempered => Load("stato_freeze"),
        StatusBadgeKind.Taunted => Load("stato_taunt"),
        _ => null,
    };

    private static Texture2D? Load(string name)
    {
        if (!Loaded.TryGetValue(name, out var texture))
        {
            var path = $"{Folder}/{name}.png";
            texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            Loaded[name] = texture;
        }

        return texture;
    }
}

/// <summary>
/// Disegna le icone degli stati (SNZ-302, docs/ABILITA_CLASSE.md §7) coi colori e le misure del tema «Forgia», tipo «StatusPainter»: sopra i nemici
/// (<see cref="AwarenessMarks"/>) e sotto la vita di chi gioca (<see cref="CombatHud"/>). Come l'icona dell'attenzione: un disco scuro, la pista e l'arco
/// del colore dello stato che si svuota col suo tempo, e al centro l'icona; il temprato ha il fiocco spento, il gelo del boss le sue cariche in puntini
/// sotto. Senza l'icona disegnata, al centro un tondo del colore dello stato; la protezione è lo scudo d'oro. Niente testo; niente si crea per fotogramma.
/// </summary>
public partial class StatusPainter : Control
{
    private const int Segments = 40;

    private static readonly StringName ThemeType = nameof(StatusPainter);
    private static readonly StringName DarkName = "dark";
    private static readonly StringName TrackName = "track";
    private static readonly StringName LightName = "light";
    private static readonly StringName MarkSizeName = "mark_size";
    private static readonly StringName RingWidthName = "ring_width";
    private static readonly StringName GapName = "gap";
    private static readonly StringName[] KindNames = ["taunt", "burn", "freeze", "freeze", "tempered", "shelter"];

    // Lo scudo della protezione: cinque angoli.
    private readonly Vector2[] _shield = new Vector2[5];

    /// <summary>Le icone da disegnare.</summary>
    public IReadOnlyList<StatusMark>? Marks { get; set; }

    /// <summary>Il diametro di un'icona, in pixel a 1080p.</summary>
    public int MarkSize => GetThemeConstant(MarkSizeName, ThemeType);

    /// <summary>Lo spessore dell'arco.</summary>
    public int RingWidth => GetThemeConstant(RingWidthName, ThemeType);

    /// <summary>Lo spazio fra due icone vicine.</summary>
    public int Gap => GetThemeConstant(GapName, ThemeType);

    /// <summary>Il fondo scuro del disco.</summary>
    public Color Dark => GetThemeColor(DarkName, ThemeType);

    /// <summary>La pista dell'arco.</summary>
    public Color Track => GetThemeColor(TrackName, ThemeType);

    /// <summary>Il chiaro: le cariche del gelo.</summary>
    public Color Light => GetThemeColor(LightName, ThemeType);

    /// <summary>Il colore di uno stato: il suo arco, e il ripiego senza icona.</summary>
    public Color ColorOf(StatusBadgeKind kind) => GetThemeColor(KindNames[(int)kind], ThemeType);

    /// <summary>La tinta dell'icona disegnata di uno stato: spenta per il temprato, piena per gli altri.</summary>
    public Color TintOf(StatusBadgeKind kind) => kind == StatusBadgeKind.Tempered ? ColorOf(kind) : Colors.White;

    /// <summary>Dove sta un'icona: il disco, e dentro il quadrato dell'immagine.</summary>
    public (float Radius, float Ring, Rect2 Picture) Geometry(Vector2 center)
    {
        var radius = MarkSize / 2f;
        var width = Math.Max(2f, RingWidth);
        var inner = (radius - width) * 1.5f;
        return (radius, width, new Rect2(center - (Vector2.One * inner / 2f), Vector2.One * inner));
    }

    /// <summary>Gli angoli dello scudo della protezione attorno a <paramref name="center"/>, alto <paramref name="tall"/>.</summary>
    public static void Shield(Vector2 center, float tall, Span<Vector2> into)
    {
        var (half, top) = (tall * 0.42f, tall / 2f);
        into[0] = center + new Vector2(-half, -top);
        into[1] = center + new Vector2(half, -top);
        into[2] = center + new Vector2(half, top * 0.1f);
        into[3] = center + new Vector2(0f, top);
        into[4] = center + new Vector2(-half, top * 0.1f);
    }

    public override void _Draw()
    {
        if (Marks is not { } marks)
        {
            return;
        }

        for (var index = 0; index < marks.Count; index++)
        {
            Paint(marks[index].At, marks[index].Badge);
        }
    }

    private void Paint(Vector2 center, StatusBadge badge)
    {
        var (radius, width, picture) = Geometry(center);
        var ring = radius - (width / 2f);
        var color = ColorOf(badge.Kind);
        DrawCircle(center, radius, Dark);
        DrawArc(center, ring, 0f, Mathf.Tau, Segments, Track, width, true);
        if (badge.Fill > 0)
        {
            DrawArc(center, ring, -Mathf.Pi / 2f, (-Mathf.Pi / 2f) + (Mathf.Tau * (float)Math.Clamp(badge.Fill, 0, 1)), Segments, color, width, true);
        }

        if (badge.Kind == StatusBadgeKind.Sheltered)
        {
            Shield(center, picture.Size.Y, _shield);
            DrawColoredPolygon(_shield, color);
        }
        else if (HudIcons.Of(badge.Kind) is { } icon)
        {
            DrawTextureRect(icon, picture, false, TintOf(badge.Kind));
        }
        else
        {
            DrawCircle(center, picture.Size.X * 0.32f, color);
        }

        // Le cariche del gelo: un puntino chiaro per carica, sotto il disco.
        for (var stack = 0; stack < badge.Stacks; stack++)
        {
            var at = center + new Vector2((stack - ((badge.Stacks - 1) / 2f)) * width * 2f, radius + width);
            DrawCircle(at, width * 0.7f, Light);
        }
    }
}
