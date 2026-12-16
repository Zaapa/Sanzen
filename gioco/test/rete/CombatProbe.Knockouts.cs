using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using SavedCorpses = Sanzen.Core.Save.Corpses;

namespace Sanzen.Tests.Net;

/// <summary>
/// Il KO in rete (SNZ-203), nella partita della morte, prima che Elio muoia: con Fulvia in partita, un colpo mortale lo mette KO, e l'ospite lo
/// dice a tutti. Elio è a terra, non colpisce e non beve, e il suo segno dice il tempo e che Fulvia può rianimarlo; se si dichiara rianimato da
/// solo l'ospite non gli crede. Fulvia lo vede a terra; da lontano non ha l'invito, vicina sì: tenendo premuto il tasto d'interazione per metà
/// del tempo e lasciandolo non succede niente, tenendolo per tutto il tempo lo rialza, con la vita del parametro, per tutti. Il tempo che
/// scade lo prova la morte che segue (<c>CombatProbe.Deaths.cs</c>, <see cref="RunOutTheKnockout"/>).
/// </summary>
public partial class CombatProbe
{
    private async Task KnockOutAndRescue(Combatant elio)
    {
        var simulation = _main.Simulation!;
        var parameters = simulation.Content.Parameters.Knockout;
        var knockouts = simulation.State.Knockouts;
        var corpses = SavedCorpses.Of(_main.Campaign!).Count;
        // SNZ-210: due goblin colpiscono insieme, e il secondo colpo (già partito) arriva a KO fatto: i nemici lasciano stare chi è KO.
        Damage.Deal(Striker(), elio, elio.Health.Max * 10, simulation.Events.Publish);
        Damage.Deal(Striker(), elio, 5, simulation.Events.Publish);
        Check(await WaitUntil(() => elio.Health.IsDown, BlowSeconds + 3) && !elio.Health.IsDead && knockouts.IsDown(elio.Id),
            $"a vita zero, con Fulvia in partita, Elio va KO (vita {elio.Health.Current}, KO {elio.Health.IsDown})");
        await Delay(BlowSeconds + 0.5);
        Damage.Deal(Striker(), elio, 5, simulation.Events.Publish);
        await Delay(BlowSeconds + 0.5);
        Check(elio.Health.IsDown && !elio.Health.IsDead && knockouts.IsDown(elio.Id),
            $"i colpi dei goblin a KO fatto, già partiti o nuovi, non uccidono Elio (KO {elio.Health.IsDown}, morto {elio.Health.IsDead})");
        Check(!simulation.State.Deaths.IsWaiting(elio.Id) && SavedCorpses.Of(_main.Campaign!).Count == corpses && !Match.Entities.Values.OfType<Corpse>().Any(),
            "da KO Elio non è morto: nessun corpo");
        Step("m-ko", FormatPosition(Where(Elio)));
        await WaitStep("m-ko-elio");
        Check(elio.Health.IsDown && knockouts.Rescuing(elio.Id) is null, "Elio che si dichiara rianimato da solo è respinto");
        Step("m-ko-rianima");
        var health = (int)Math.Round(elio.Health.Max * parameters.RescueHealthShare, MidpointRounding.AwayFromZero);
        Check(await WaitUntil(() => !elio.Health.IsDown, parameters.RescueSeconds + 20), "Fulvia rianima Elio");
        Check(!elio.Health.IsDead && elio.Health.Current == health && !knockouts.IsDown(elio.Id) && !Match.Entities.Values.OfType<Corpse>().Any(),
            $"Elio si rialza con la vita del parametro ({elio.Health.Current}, attesa {health})");
        Step("m-ko-rialzato", health.ToString(CultureInfo.InvariantCulture));
        await WaitStep("m-ko-visto-elio");
        await WaitStep("m-ko-visto-fulvia");
    }

    // Il colpo è già partito: Elio va KO, e nessuno lo rianima. Il tempo del KO si fa passare qui, sull'orologio delle regole di chi decide.
    private async Task RunOutTheKnockout(Combatant elio)
    {
        var simulation = _main.Simulation!;
        var parameters = simulation.Content.Parameters.Knockout;
        Check(await WaitUntil(() => elio.Health.IsDown, BlowSeconds + 3), "il nemico mette Elio KO");
        simulation.State.Knockouts.Step(parameters.Seconds - 0.5, Fighters, parameters, simulation.Events.Publish);
        await Delay(0.3);
        Check(elio.Health.IsDown && !Match.Entities.Values.OfType<Corpse>().Any(), "prima della fine del tempo del KO Elio non muore");
        simulation.State.Knockouts.Step(1, Fighters, parameters, simulation.Events.Publish);
    }

    private async Task KnockedOutAndRescued()
    {
        var parameters = _main.Simulation!.Content.Parameters.Knockout;
        await WaitStep("m-ko");
        Check(await WaitUntil(() => Own.Health.IsDown && Play!.Player.IsDown && Play.Player.Animator.IsDown && !Play.Player.IsDead, 5),
            "l'ospite dice che Elio è KO: è a terra, e non è morto");
        Check(Play!.PlayerCombat.Attack() is not { IsSuccess: true } && !Play.PlayerCombat.CanDrinkPotion && Mine.Slots.Any(pile => pile?.ItemId == Potion),
            "da KO Elio non colpisce e non beve, e ha ancora le sue pozioni");
        var rings = Match.Knockouts!.Rings!;
        Check(await WaitUntil(() => rings.Own is { Icon: KnockoutIcon.Cross } && rings.Caption.Visible && rings.Caption.Text.Contains(Fulvia, StringComparison.Ordinal), 3),
            $"l'anello del KO di Elio ha la croce e la riga piccola dice chi può rianimarlo ({rings.Caption.Text})");
        Check(rings.Own is { Fill: > 0 and <= 1 }, "l'anello di Elio si svuota col tempo del KO");
        Match.RequestRescue(new RescueRequest(Own.Id, true));
        await Delay(parameters.RescueSeconds + 1);
        Check(Own.Health.IsDown, "rianimarsi da solo non vale");
        Step("m-ko-elio");

        // Mentre Fulvia lo rianima, Elio la vede in ginocchio: lo dice l'ospite.
        var (kneeling, hearted, risen) = (false, false, 0.0);
        void Look()
        {
            hearted |= rings.Own is { Icon: KnockoutIcon.Heart };
            risen = Math.Max(risen, rings.Own is { Icon: KnockoutIcon.Heart } own ? own.Fill : 0);
            Seen();
        }

        void Seen() => kneeling |= Match.Present.FirstOrDefault(present => present.Name == Fulvia) is { } fulvia
            && Match.Avatars.TryGetValue(fulvia.Peer, out var pawn) && pawn is PlayerAvatar { Animator.IsReviving: true };
        GetTree().PhysicsFrame += Look;
        var health = int.Parse(await WaitStep("m-ko-rialzato"), CultureInfo.InvariantCulture);
        GetTree().PhysicsFrame -= Look;
        Check(kneeling, "Elio vede Fulvia in ginocchio che lo rianima");
        Check(hearted && risen > 0.2, $"mentre Fulvia rianima, l'anello di Elio ha il cuore e si riempie (cuore {hearted}, fino al {risen.ToString("P0", CultureInfo.InvariantCulture)})");
        Check(await WaitUntil(() => !Own.Health.IsDown && !Play.Player.IsDown && Own.Health.Current == health && rings.Own is null && !rings.Caption.Visible, 5),
            $"rianimato, Elio è in piedi con {Own.Health.Current} di vita (attesa {health}), e il segno sparisce");
        Step("m-ko-visto-elio");
    }

    private async Task RescueElio()
    {
        var parameters = _main.Simulation!.Content.Parameters.Knockout;
        await WaitStep("m-ko");
        Check(await WaitUntil(() => Pawn(Elio).IsDown && !Pawn(Elio).IsDead && Pawn(Elio).Animator.Motion is { IsDown: true }, 5), "Fulvia vede Elio KO, a terra");
        var knockouts = Match.Knockouts!;
        var invite = knockouts.Invite!;
        var rings = knockouts.Rings!;
        Check(await WaitUntil(() => rings.Others.Count == 1 && rings.Others[0].Gauge.Icon == KnockoutIcon.Cross, 3), "Fulvia vede sopra Elio l'anello del KO, con la croce");
        Check(invite.Chosen is null, "da lontano l'invito a rianimare non c'è");
        await WaitStep("m-ko-rianima");
        var elioAt = Pawn(Elio).GlobalPosition;
        await WalkTo(elioAt + ((FulviaAt - elioAt).Normalized() * 1.2f));
        Check(await WaitUntil(() => invite.Chosen is not null && invite.Label.Visible && invite.Label.Text.Contains(Elio, StringComparison.Ordinal), 3),
            $"vicina, Fulvia vede l'invito a rianimare Elio ({invite.Label.Text})");

        // Lasciato a metà, non succede niente; tenuto per tutto il tempo, Elio si rialza.
        Input.ActionPress(InteractionInvite.Action);
        await Delay(parameters.RescueSeconds / 2);
        Input.ActionRelease(InteractionInvite.Action);
        await Delay(parameters.RescueSeconds * 0.75);
        Check(Pawn(Elio).IsDown && knockouts.Rescuing is null, "lasciato il tasto, la rianimazione si interrompe");
        var (seen, kneeled, nearest, hearts) = (0.0, false, float.MaxValue, 0.0);
        Input.ActionPress(InteractionInvite.Action);
        var raised = await WaitUntil(() =>
        {
            seen = Math.Max(seen, knockouts.Progress);
            hearts = Math.Max(hearts, rings.Others.Count == 1 && rings.Others[0].Gauge.Icon == KnockoutIcon.Heart ? rings.Others[0].Gauge.Fill : 0);
            kneeled |= Play!.Player.Animator.IsReviving;
            var torso = Pawn(Elio).GlobalPosition + ((-Pawn(Elio).GlobalBasis.Z with { Y = 0f }).Normalized() * 0.30f);
            nearest = Math.Min(nearest, MathF.Abs(((Play.Player.GlobalPosition - torso) with { Y = 0f }).Length() - 0.47f));
            return !Pawn(Elio).IsDown;
        }, parameters.RescueSeconds + 5);
        Input.ActionRelease(InteractionInvite.Action);
        Check(raised && !Pawn(Elio).IsDead && seen > 0.5, $"tenendo premuto Fulvia rialza Elio (si vedeva al {seen.ToString("P0", CultureInfo.InvariantCulture)})");
        Check(hearts > 0.2, $"rianimando, l'anello sopra Elio ha il cuore e si riempie (fino al {hearts.ToString("P0", CultureInfo.InvariantCulture)})");
        Check(kneeled && nearest < 0.1f, $"rianimando Fulvia s'inginocchia di fronte al busto di Elio (in ginocchio {kneeled}, a {nearest:0.00} m dal posto)");
        Check(await WaitUntil(() => !Play!.Player.Animator.IsReviving && Play.Player.KneelAt is null, 2), "rialzato Elio, Fulvia smette di rianimarlo");
        await WaitStep("m-ko-rialzato");
        Check(await WaitUntil(() => invite.Chosen is null, 2), "rialzato Elio, l'invito sparisce");
        await WalkTo(FulviaAt);
        Step("m-ko-visto-fulvia");
    }

    // Chi colpisce: un nemico che non c'è nella scena, e non fa niente da sé.
    private static Combatant Striker() =>
        new(Guid.NewGuid(), CombatTeam.Enemies, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 1, [StatId.Damage] = 1 }));
}
