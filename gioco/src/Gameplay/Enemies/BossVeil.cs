using Godot;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Gameplay.Enemies;

/// <summary>
/// Il nero del buio del boss (SNZ-394), su ogni schermo: copre tutto il mondo, luci, ambiente e sagome, e lascia solo i suoi occhi. Sta sotto
/// l'interfaccia (la sua <c>CanvasLayer</c> ha il livello 0, l'interfaccia l'1 e oltre), quindi la vita e i comandi restano. Quando e quanto lo
/// decide <see cref="BossFighter"/> con le regole di Sanzen.Core (<c>Rules/Ai/BossDarkness</c>); qui si disegna e basta. Gli occhi stanno all'altezza
/// degli occhi del corpo (<see cref="Enemy.Eyes"/>), coi numeri dei dati (<see cref="BossEyesDef"/>), e si vedono da ogni parte: dicono dov'è.
/// </summary>
public partial class BossVeil : Control
{
    public const string ScenePath = "res://scenes/gameplay/boss_veil.tscn";

    /// <summary>Il colore degli occhi.</summary>
    [Export] public Color EyeColor { get; set; } = new(1f, 0.8f, 0.35f);

    /// <summary>L'alone attorno agli occhi: quante volte più grande, e quanto si vede.</summary>
    [Export] public float HaloScale { get; set; } = 2.2f;

    [Export] public float HaloAlpha { get; set; } = 0.25f;

    private Enemy? _boss;
    private BossEyesDef? _eyes;

    /// <summary>Se il nero copre lo schermo.</summary>
    public bool IsCovering => Visible && GetParent<CanvasLayer>() is { Visible: true };

    /// <summary>Gli occhi disegnati nell'ultimo fotogramma: 0 o 2.</summary>
    public int EyesDrawn { get; private set; }

    /// <summary>Copre lo schermo, cogli occhi di <paramref name="boss"/>; o lo scopre.</summary>
    public void Cover(bool covering, Enemy boss, BossEyesDef? eyes)
    {
        (_boss, _eyes) = (boss, eyes);
        GetParent<CanvasLayer>().Visible = covering;
        Visible = covering;
        if (!covering)
        {
            EyesDrawn = 0;
        }

        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (Visible)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, GetViewportRect().Size), Colors.Black);
        EyesDrawn = 0;
        if (_boss is not { } boss || !IsInstanceValid(boss) || _eyes is not { } eyes || GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }

        var forward = -boss.GlobalBasis.Z with { Y = 0f };
        if (forward.LengthSquared() < 1e-6f)
        {
            return;
        }

        forward = forward.Normalized();
        var centre = boss.Eyes + (forward * (float)eyes.AheadMetres);
        if (camera.IsPositionBehind(centre))
        {
            return; // dietro la camera
        }

        var right = forward.Cross(Vector3.Up).Normalized();
        var middle = camera.UnprojectPosition(centre);
        var radius = Mathf.Max(1f, camera.UnprojectPosition(centre + (camera.GlobalBasis.X * (float)(eyes.SizeMetres / 2))).DistanceTo(middle));
        foreach (var side in new[] { -0.5f, 0.5f })
        {
            var at = camera.UnprojectPosition(centre + (right * (float)(eyes.ApartMetres * side)));
            DrawCircle(at, radius * HaloScale, EyeColor with { A = HaloAlpha });
            DrawCircle(at, radius, EyeColor);
            EyesDrawn++;
        }
    }
}
