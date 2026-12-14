using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Models;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-145: i capelli lunghi cadono. Ogni capigliatura lunga, addosso a una pedina che fa tutto ciò che fa un giocatore,
/// a 60 fotogrammi al secondo: quanto entra nel corpo, quanto si stacca dal punto d'attacco sulla testa e quanto sporge, cioè i gradi
/// fra il filo che va dall'attacco alla punta e com'è da ferma. Le misure sono sulla mesh, in unità del modello.
/// </summary>
public sealed class HairCheck
{
    private const string AvatarScene = "res://scenes/gameplay/player_avatar.tscn";
    private const float Frame = 1f / 60f;
    private const float Units = 16f;

    // Quanto si ammette, in unità e in gradi. Da fermi i capelli sono quelli del modello.
    private const float MostInside = 0.3f;

    // La mezza coda è disegnata appena dentro il petto della camicia già da ferma, e da ferma non si cambia: non deve entrare di più.
    private const float MostInsideHalfUp = 0.36f;

    // Partendo di lato il busto gira di 70° in un decimo di secondo: per qualche fotogramma un dreadlock sfiora la camicia e la manica.
    private const float MostInsideTurning = 0.5f;

    // Coi pezzi della classe (SNZ-153), muovendosi: le ciocche, i blocchi fermi sulla testa, e gli stessi contro spallacci e collare.
    private const float MostInsideMoving = 0.7f;
    private const float MostInsideRigid = 0.85f;
    private const float MostInsidePads = 1.5f;
    private const float MostInsideDrawing = 1.5f;

    // I movimenti nuovi, il 14/12/2026. I colpi di spada alzano lo spallaccio fin nelle trecce (due trecce 0,92), e l'arco che torna sulla schiena per un
    // pugno passa fra i dreadlock (0,95); estraendo, il braccio che sale dietro la spalla entra nei capelli lunghi (1,41) e nei dreadlock (1,40).
    // La profondità si conta fino a metà dello spessore del pezzo, che negli spallacci è 1,5: un limite di 1,5 lì non cadrebbe mai.
    private const float MostInsideStriking = 1f;
    private const float MostStrandDrawing = 1.45f;

    // Un pezzo della classe poggia sul corpo se gli arriva a meno di così, in unità. Lo scudo lo tiene la sua imbracciatura.
    private const float MostGap = 0.5f;
    private const string ShieldGrip = "imbracciatura";

    // Quanto acciaio del petto può vedersi in mezzo a una barba, fermi o accovacciati e guardando di fronte, in unità quadre: due fessure di un
    // quarto, di qua e di là dal primo anello della barba intrecciata.
    private const float MostSteel = 0.5f;
    private static readonly string[] Steel = ["piastra", "gorgiera"];

    // Barbe e baffi (SNZ-151). Ciò che cade, contro il busto, muovendosi. Sotto il mento il colletto di chiunque ne tocca l'attaccatura, e
    // resta dietro: la barba è spessa due o tre unità. Le braccia e le ginocchia che le passano attraverso sono delle animazioni.
    private const float MostInsideChest = 0.5f;
    private const float MostInsideCollar = 0.6f;
    private const float MostInsideLimbs = 1.5f;
    // In scivolata il mento è chino sul petto, e la corazza copre l'attaccatura della barba.
    private const float MostInsideSliding = 1.3f;
    private static readonly string[] Collars = ["gorgiera", "sciarpa"];

    // Ciò che sta fermo sulla testa: com'è disegnato sopra colletti e fazzoletti, e chinando la testa.
    private const float MostInsideDrawn = 1f;
    private const float MostInsideChin = 1.5f;
    private static readonly string[] Pads = ["lama_", "spallaccio", "gorgiera", "sciarpa"];
    private const float MostDetached = 0.1f;
    private const float MostDegrees = 65f;
    private const float MostDegreesStill = 1f;

    // Correndo restano indietro di almeno tanti gradi; a terra non stanno più sotto di così, in unità (la
    // nuca dei capelli lunghi, che è della testa).
    private const float LeastDegrees = 15f;
    private const float MostUnderFloor = 1.6f;

    // Dove comincia e dove finisce, a riposo, ogni pezzo che cade: le misure del modello.
    private static readonly Dictionary<string, Strand[]> Long = new()
    {
        ["hair_long"] = [new(new(0f, 28.5f, 4.5f), new(0f, 19.5f, 4.5f))],
        ["hair_braid"] = [new(new(0f, 33f, 7f), new(0f, 20.5f, 7f))],
        ["hair_ponytail"] = [new(new(0f, 37f, 8.5f), new(0f, 22.5f, 9f))],
        ["hair_two_braids"] = [new(new(-5f, 33f, 4f), new(-5.7f, 20.3f, 8.6f)), new(new(5f, 33f, 4f), new(5.7f, 20.3f, 8.6f))],
        ["hair_dreadlocks"] =
        [
            new(new(-4f, 29.5f, 4.5f), new(-4.4f, 21.5f, 4.5f)), new(new(-1.5f, 29.5f, 4.5f), new(-1.7f, 18.5f, 4.5f)),
            new(new(1.5f, 29.5f, 4.5f), new(1.8f, 20.5f, 4.5f)), new(new(4f, 29.5f, 4.5f), new(4.5f, 19.5f, 4.5f)),
        ],
        ["hair_half_up"] =
        [
            new(new(-3.5f, 32f, 3f), new(-4.35f, 27.04f, 3.76f)), new(new(-0.5f, 32f, 4f), new(-0.4f, 26.02f, 4.81f)), new(new(3f, 32.5f, 3f), new(3.89f, 27.54f, 3.76f)),
        ],
    };

    private static readonly Deed[] Deeds =
    [
        new("fermo", 1f, (_, _) => Vector3.Zero, MostDegreesStill),
        new("accovacciato", 1.5f, (avatar, _) =>
        {
            avatar.IsLow = true;
            return Vector3.Zero;
        }, MostDegrees),
        new("accovacciato che cammina", 1.5f, (avatar, _) =>
        {
            avatar.IsLow = true;
            return new(0f, 0f, -2.5f);
        }, MostDegrees),
        new("corsa", 2f, (_, time) => time < 1.6f ? new(0f, 0f, -8f) : Vector3.Zero, MostDegrees, LeastDegrees),
        new("corsa di lato e indietro", 2f, (_, time) => time < 1f ? new(8f, 0f, 0f) : new(0f, 0f, 5f), MostDegrees, MostInside: MostInsideTurning),
        new("salto", 1.6f, (avatar, time) =>
        {
            const float Up = 5.75f;
            const float Gravity = 15f;
            var flight = time - 0.4f;
            var airborne = flight >= 0f && flight < 2f * Up / Gravity;
            (avatar.IsAirborne, avatar.Jumps) = (airborne, airborne ? (byte)1 : (byte)0);
            return new(0f, airborne ? Up - (Gravity * flight) : 0f, -8f);
        }, MostDegrees),
        new("dash", 1.3f, (avatar, time) =>
        {
            var dashing = time is >= 0.4f and < 0.7f;
            avatar.Impulse = dashing ? ImpulseKind.Dash : ImpulseKind.None;
            return new(0f, 0f, dashing ? -8f * Mathf.Lerp(3.05f, 0.3f, (time - 0.4f) / 0.3f) : -8f);
        }, MostDegrees),
        new("scivolata", 1.8f, (avatar, time) =>
        {
            var sliding = time is >= 0.4f and < 1.2f;
            avatar.Impulse = sliding ? ImpulseKind.Slide : ImpulseKind.None;
            return new(0f, 0f, sliding ? -8f * Mathf.Lerp(1.1f, 0.3f, (time - 0.4f) / 0.8f) : -8f);
        }, MostDegrees),
        new("girandosi di scatto", 2f, (avatar, time) =>
        {
            avatar.Rotation = new Vector3(0f, time < 0.5f ? 0f : time < 1f ? Mathf.Min((time - 0.5f) * 15f, Mathf.Pi) : Mathf.Max(Mathf.Pi - ((time - 1f) * 15f), -Mathf.Pi / 2f), 0f);
            return Vector3.Zero;
        }, MostDegrees),
        new("accovacciato che si gira", 2f, (avatar, time) =>
        {
            avatar.IsLow = true;
            avatar.Rotation = new Vector3(0f, Mathf.Sin(time * 6f) * 1.5f, 0f);
            return Vector3.Zero;
        }, MostDegrees),
        new("morto", 2.5f, (avatar, _) =>
        {
            avatar.ShowLife(isDead: true);
            return Vector3.Zero;
        }, 180f, OnFloor: true),
    ];

    // La mano che va alla schiena passa per un istante fra i capelli lunghi: è il suo posto, e qui ha il suo limite.
    private static readonly Deed Draw = new("estrae e ripone", 1.9f, (avatar, time) =>
    {
        avatar.Animator.IsWeaponDrawn = time is > 0.3f and < 1.1f;
        return Vector3.Zero;
    }, MostDegrees, MostInside: MostInsideDrawing);

    private static readonly Deed Blow = new("colpo", 1f, (avatar, time) =>
    {
        if (time == 0f)
        {
            avatar.Animator.PlayAttack();
        }

        return Vector3.Zero;
    }, MostDegrees);

    private readonly Node _host;
    private readonly Wardrobe _wardrobe;
    private readonly List<string> _failures = [];

    private HairCheck(Node host, Wardrobe wardrobe) => (_host, _wardrobe) = (host, wardrobe);

    public static async Task<List<string>> Run(Node host, Wardrobe wardrobe)
    {
        var check = new HairCheck(host, wardrobe);
        foreach (var deed in Deeds)
        {
            await check.LongHairHangs(deed);
        }

        check.NothingIsDetached();
        await check.WithEveryClass();
        await check.HairAndBeard_FallEachOnItsSide();
        await check.TheClassBringsItsShapes();
        await check.CrouchedInTheGame();
        await check.ItSettlesAtOnce_AndStopsFarAway();
        await check.TheBonesBelongToTheHair();

        return check._failures;
    }

    /// <summary>SNZ-153: ogni capigliatura, anche corta, coi pezzi di ogni classe, in ogni movimento e colpendo.</summary>
    private async Task WithEveryClass()
    {
        foreach (var characterClass in _wardrobe.Outfits.Classes)
        {
            foreach (var deed in Deeds.Append(Blow))
            {
                await LongHairHangs(deed, characterClass);
                await LongHairHangs(deed, characterClass, isDrawn: true);
            }

            await LongHairHangs(Draw, characterClass);
        }
    }

    /// <summary>
    /// SNZ-153: nessun pezzo della classe resta staccato dal corpo. Ognuno ci poggia sopra, o sta attaccato a uno che ci poggia e che non è più
    /// piccolo di lui: la faretra su un bastoncino galleggiava.
    /// </summary>
    private void NothingIsDetached()
    {
        var starting = Appearances.Starting(_wardrobe.Content);
        foreach (var characterClass in _wardrobe.Outfits.Classes)
        {
            var body = GameScenes.Instantiate<ModularRig>("res://scenes/visual/base_body.tscn");
            _host.AddChild(body);
            _wardrobe.Dress(body, starting);
            _wardrobe.Outfits.Wear(body, characterClass.Value);
            foreach (var isDrawn in new[] { false, true })
            {
                body.Outfit!.Show(body.GetNode<Skeleton3D>("Model/Skeleton3D"), isDrawn);
                var loose = new Worn("hair_short", _wardrobe.Content.Wearables.Get(new WearableId("hair_short")).Model!, body, []).Loose().ToList();
                GD.Print($"[test-game] classi: {characterClass}, armi {(isDrawn ? "in mano" : "riposte")}, pezzi staccati dal corpo: {loose.Count}");
                _failures.AddRange(loose.Select(piece => $"classi: {characterClass}, armi {(isDrawn ? "in mano" : "riposte")}: {piece}"));
            }

            body.Free();
        }
    }

    private static float MostInsideOf(string hair) => hair == "hair_half_up" ? MostInsideHalfUp : MostInside;

    private async Task LongHairHangs(Deed deed, ClassId? characterClass = null, bool isDrawn = false)
    {
        var movement = ProvisionalParameters.LoadMovement().Value;
        var worn = new List<Worn>();
        var starting = Appearances.Starting(_wardrobe.Content) with { Hair = Appearances.Of(_wardrobe.Content, WearablePart.Hair).First(one => one.Model is null).Id };
        foreach (var (hair, part) in _wardrobe.Content.Wearables.All.Where(one => one.Model is not null && (one.Part == WearablePart.Beard || (one.Part == WearablePart.Hair && (characterClass is not null || Long.ContainsKey(one.Id.Value))))).Select(one => (one.Id.Value, one.Part)))
        {
            var isBeard = part == WearablePart.Beard;
            var avatar = GameScenes.Instantiate<PlayerAvatar>(AvatarScene);
            _host.AddChild(avatar);
            avatar.Position = new Vector3(worn.Count, 0f, 0f);
            avatar.Animator.SetSpeeds(movement);
            avatar.Animator.SetProcess(false);
            var body = avatar.GetNode<ModularRig>("Body");
            _wardrobe.Dress(body, isBeard ? starting with { Beard = new WearableId(hair) } : starting with { Hair = new WearableId(hair) });
            _wardrobe.Outfits.Wear(body, characterClass?.Value);
            avatar.IsArmed = body.Outfit?.Draw.StrikesWithWeapon ?? false;
            avatar.Animator.IsWeaponDrawn = isDrawn || (deed == Blow && avatar.IsArmed); // chi colpisce con la sua arma la tiene fuori
            worn.Add(new Worn(hair, _wardrobe.Content.Wearables.Get(new WearableId(hair)).Model!, body, Long.GetValueOrDefault(hair) ?? [], isBeard) { Avatar = avatar });
        }

        var camera = new Camera3D { Current = true };
        _host.AddChild(camera);
        for (var time = 0f; time < deed.Seconds; time += Frame)
        {
            foreach (var one in worn)
            {
                one.Avatar!.Position += deed.Act(one.Avatar, time) * Frame;
                one.Avatar.Animator._Process(Frame);
                camera.Position = worn[worn.Count / 2].Avatar!.Position + new Vector3(0f, 1.5f, 8f); // più in là delle facce le molle si fermano
                one.Step(Frame);
                if (deed.OnFloor && time < deed.Seconds - 0.5f)
                {
                    one.Lowest = float.PositiveInfinity; // conta com'è a terra, non mentre cade
                }
            }

            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        foreach (var one in worn)
        {
            if (characterClass is { } worse)
            {
                JudgeOutfit(one, deed, worse, isDrawn);
                one.Avatar!.Free();
                continue;
            }

            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"[test-game] capelli: {one.Hair} {deed.Name}: {one.Inside:0.00} unità nel corpo, staccati di {one.Detached:0.00}, sporgono di {one.Degrees:0}° (media {one.MeanDegrees:0}°), punto più basso {one.Lowest:0.0} ({one.Where}){(one.IsBeard ? FormattableString.Invariant($", braccia e gambe {one.Limbs.Depth:0.00} ({one.Limbs.Where}), ferma sulla testa {one.Rigid.Depth:0.00} ({one.Rigid.Where})") : "")}"));

            JudgeBeard(one, deed, $"{one.Hair} {deed.Name}");

            // A terra la testa ci è sopra, e l'attaccatura si alza fino al pavimento.
            var (mostInside, mostDetached) = deed.OnFloor ? (2f, 1.5f) : (one.IsBeard ? MostInsideBeard(deed) : Math.Max(deed.MostInside, MostInsideOf(one.Hair)), MostDetached);
            var leastDegrees = one.IsBeard ? 0f : deed.LeastDegrees; // correndo una barba sta contro il petto
            if (one.Inside > mostInside || one.Detached > mostDetached || one.Degrees > deed.MostDegrees || one.Degrees < leastDegrees || one.Lowest < -MostUnderFloor || one.Frames < deed.Seconds / Frame * 0.9f)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture,
                    $"capelli: {one.Hair} {deed.Name}: {one.Inside:0.00} unità nel corpo e nei vestiti ({one.Where}; al più {mostInside}), staccati di {one.Detached:0.00} ({mostDetached}), sporgono di {one.Degrees:0.0}° (da {deed.LeastDegrees} a {deed.MostDegrees}), punto più basso {one.Lowest:0.0} (almeno {-MostUnderFloor}), {one.Frames} fotogrammi"));
            }

            one.Avatar!.Free();
        }

        camera.Free();
    }

    private static bool IsStill(Deed deed) => deed.MostDegrees == MostDegreesStill;

    private static float MostInsideBeard(Deed deed) => IsStill(deed) ? MostInside : MostInsideChest;

    // Di una barba: contro i pezzi della classe, e quanto entrano nel corpo i pezzi fermi sulla testa e le braccia e le gambe in lei.
    private static float MostInOutfit(Worn one, Deed deed, bool isStrand, string piece) =>
        !isStrand ? MostInsideChin
        : one.IsLimb(piece) ? MostInsideLimbs
        : Collars.Contains(piece) ? (IsStill(deed) ? MostInsideCollar : MostInsideChin)
        : IsStill(deed) ? MostInside
        : deed.Name == "scivolata" ? MostInsideSliding : MostInsideMoving;

    private void JudgeBeard(Worn one, Deed deed, string what)
    {
        var mostRigid = IsStill(deed) ? MostInsideDrawn : MostInsideChin;
        if (one.IsBeard && (one.Rigid.Depth > mostRigid + 0.01f || one.Limbs.Depth > (IsStill(deed) ? MostInside : MostInsideLimbs + 0.01f)))
        {
            _failures.Add(string.Create(CultureInfo.InvariantCulture, $"barbe: {what}: ferma sulla testa è {one.Rigid.Depth:0.00} unità dentro ({one.Rigid.Where}; al più {mostRigid}), e una gamba o un braccio {one.Limbs.Depth:0.00} in ciò che cade ({one.Limbs.Where})"));
        }
    }

    // Da fermi niente entra nei pezzi della classe. Muovendosi una ciocca può sfiorarli, e un blocco fisso della testa entra nello
    // spallaccio e nel collare quanto ci entra la testa stessa: sono le animazioni del corpo, e le misure di oggi stanno in ARCHITETTURA §7.4.
    private void JudgeOutfit(Worn one, Deed deed, ClassId characterClass, bool isDrawn)
    {
        var what = $"{one.Hair} {characterClass} {deed.Name}{(isDrawn ? " armi in mano" : "")}";
        JudgeBeard(one, deed, what);
        if (one.IsBeard && (IsStill(deed) || deed.Name == "accovacciato"))
        {
            var steel = one.SteelInBeard();
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"[test-game] barbe: {what}: {steel:0.00} unità quadre d'acciaio in mezzo alla barba"));
            if (steel > MostSteel)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture, $"barbe: {what}: in mezzo alla barba si vedono {steel:0.00} unità quadre d'acciaio (al più {MostSteel})"));
            }
        }

        foreach (var ((isStrand, block, piece), depth) in one.InOutfit)
        {
            var most = one.IsBeard ? MostInOutfit(one, deed, isStrand, piece) : deed.MostDegrees == MostDegreesStill ? MostInside : isStrand ? (deed == Draw ? MostStrandDrawing : deed == Blow ? MostInsideStriking : MostInsideMoving) : Pads.Any(piece.StartsWith) ? MostInsidePads : MostInsideRigid;
            if (depth > most)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture, $"capelli: {what}: {block} è {depth:0.00} unità dentro {piece} (al più {most})"));
            }
        }

        var worst = one.InOutfit.OrderByDescending(pair => pair.Value).FirstOrDefault();
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"[test-game] capelli: {what}: {worst.Value:0.00} unità nei pezzi della classe ({worst.Key.Block} in {worst.Key.Piece}), {one.Inside:0.00} nel corpo{(one.IsBeard ? FormattableString.Invariant($" ({one.Where}), braccia e gambe {one.Limbs.Depth:0.00} ({one.Limbs.Where}), ferma sulla testa {one.Rigid.Depth:0.00} ({one.Rigid.Where})") : "")}"));
        if (!deed.OnFloor && (one.Inside > (one.IsBeard ? MostInsideBeard(deed) : deed == Draw ? deed.MostInside : MostInsideMoving) || one.Detached > MostDetached || one.Degrees > MostDegrees))
        {
            _failures.Add(string.Create(CultureInfo.InvariantCulture, $"capelli: {what}: {one.Inside:0.00} unità nel corpo ({one.Where}; al più {MostInsideMoving}), staccati di {one.Detached:0.00}, sporgono di {one.Degrees:0.0}°"));
        }
    }

    /// <summary>
    /// SNZ-151: una barba lunga insieme ai capelli lunghi. Ogni pezzo si appoggia dal suo lato, la barba ha il materiale dei capelli, e
    /// togliendo l'uno o l'altra cade solo ciò che resta.
    /// </summary>
    private async Task HairAndBeard_FallEachOnItsSide()
    {
        var body = GameScenes.Instantiate<ModularRig>("res://scenes/visual/base_body.tscn");
        _host.AddChild(body);
        _wardrobe.Outfits.Wear(body, "archer");
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        var starting = Appearances.Starting(_wardrobe.Content);
        foreach (var beard in Appearances.Of(_wardrobe.Content, WearablePart.Beard).Where(one => one.Model is not null))
        {
            foreach (var (hair, chains) in new[] { ("hair_two_braids", 2), ("hair_short", 0), ("hair_none", 0), ("hair_two_braids", 2) })
            {
                _wardrobe.Dress(body, starting with { Hair = new WearableId(hair), Beard = beard.Id });
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
                var (mesh, hairMesh) = (Wardrobe.Worn(body, WearablePart.Beard)!, Wardrobe.Worn(body, WearablePart.Hair));
                var isLong = Enumerable.Range(0, mesh.Skin.GetBindCount()).Any(bind => mesh.Skin.GetBindName(bind).ToString().StartsWith(HairMotion.BeardPrefix, StringComparison.Ordinal));
                if (mesh.GetSurfaceOverrideMaterial(0) is not { } material || material == mesh.Mesh.SurfaceGetMaterial(0) || (hairMesh is not null && hairMesh.GetSurfaceOverrideMaterial(0) != material))
                {
                    _failures.Add($"barbe: {beard.Id} con {hair} non ha il materiale tinto dei capelli");
                }

                var motion = skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName);
                if ((motion?.SettingCount ?? 0) != chains + (isLong ? 1 : 0))
                {
                    _failures.Add($"barbe: {beard.Id} con {hair}: {motion?.SettingCount} pezzi che cadono, attesi {chains + (isLong ? 1 : 0)}");
                }

                for (var chain = 0; chain < (motion?.SettingCount ?? 0); chain++)
                {
                    var felt = Felt(motion!, chain);
                    var isBeard = motion!.GetRootBoneName(chain).StartsWith(HairMotion.BeardPrefix, StringComparison.Ordinal);
                    if (felt.Contains("Back") == isBeard || felt.Contains("Chest") != isBeard || !felt.Contains("Floor") || !felt.Contains("Head"))
                    {
                        _failures.Add($"barbe: {beard.Id} con {hair}: {motion.GetRootBoneName(chain)} sente {string.Join(", ", felt)}");
                    }
                }
            }
        }

        _wardrobe.Dress(body, starting);
        if (skeleton.GetNode<HairMotion>(HairMotion.NodeName).SettingCount != 0 || Wardrobe.Worn(body, WearablePart.Beard) is not null)
        {
            _failures.Add($"barbe: tolta la barba resta {Wardrobe.Worn(body, WearablePart.Beard)?.Name}");
        }

        body.Free();
    }

    private static HashSet<string> Felt(HairMotion motion, int chain) => [.. Enumerable.Range(0, motion.GetCollisionCount(chain)).Select(index => motion.GetCollisionPath(chain, index).ToString())];

    // Le forme arrivano con la classe, in qualunque ordine ci si vesta, stanno dove la sua scena le mette e se ne vanno con lei.
    private async Task TheClassBringsItsShapes()
    {
        var camera = new Camera3D { Current = true, Position = new Vector3(0f, 1.5f, 5f) };
        _host.AddChild(camera);
        foreach (var classFirst in new[] { true, false })
        {
            var body = GameScenes.Instantiate<ModularRig>("res://scenes/visual/base_body.tscn");
            _host.AddChild(body);
            var look = Appearances.Starting(_wardrobe.Content) with { Hair = new WearableId("hair_two_braids") };
            if (!classFirst)
            {
                _wardrobe.Dress(body, look);
            }

            foreach (var characterClass in new[] { "warrior", "archer", null })
            {
                _wardrobe.Outfits.Wear(body, characterClass);
                _wardrobe.Dress(body, look);
                var motion = body.GetNode<HairMotion>($"Model/Skeleton3D/{HairMotion.NodeName}");
                var (wanted, stowed) = (0, 0);
                if (characterClass is not null)
                {
                    var scene = GD.Load<PackedScene>($"res://scenes/visual/{characterClass}.tscn").Instantiate();
                    var supports = scene.GetNode(ClassOutfits.HairSupports);
                    (wanted, stowed) = (supports.GetChildCount() - 1, supports.GetNode(ClassOutfits.StowedSupports).GetChildCount());
                    scene.Free();
                }

                List<string> lost = ["nessun giro"];
                void Look() => lost = [.. motion.LostShapes()];
                var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
                skeleton.SkeletonUpdated += Look;
                for (var frame = 0; frame < 5; frame++)
                {
                    await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
                }

                skeleton.SkeletonUpdated -= Look;
                if (motion.ClassShapes != wanted + stowed || (characterClass is not null && (wanted == 0 || stowed == 0)) || lost.Count > 0)
                {
                    _failures.Add($"capelli: con «{characterClass}» le forme della classe sono {motion.ClassShapes}, la sua scena ne ha {wanted} e {stowed} delle armi riposte; fuori posto {string.Join(", ", lost)}");
                }

                // Quelle delle armi riposte valgono solo finché sono lì: per ogni ciocca.
                var felt = Enumerable.Range(0, motion.SettingCount).Select(chain => Felt(motion, chain)).ToList();
                body.Outfit?.Show(skeleton, isDrawn: true);
                var drawn = Enumerable.Range(0, motion.SettingCount).Select(chain => Felt(motion, chain)).ToList();
                body.Outfit?.Show(skeleton, isDrawn: false);
                var back = Enumerable.Range(0, motion.SettingCount).Select(chain => Felt(motion, chain)).ToList();
                if (felt.Where((paths, chain) => drawn[chain].Count != paths.Count - stowed || !back[chain].SetEquals(paths)).Any())
                {
                    _failures.Add($"capelli: con «{characterClass}» le forme delle armi riposte non vanno e vengono con le armi");
                }
            }

            body.Free();
        }

        camera.Free();
    }

    // Come nella foto della persona: il personaggio di questo PC nella scena di prova, accovacciato, col giro del motore e la sua camera.
    private async Task CrouchedInTheGame()
    {
        foreach (var (hair, strands) in Long)
        {
            var scene = GD.Load<PackedScene>("res://scenes/world/test_play.tscn").Instantiate<Node3D>();
            _host.AddChild(scene);
            var player = scene.GetNode<PlayerController>("Player");
            var body = player.GetNode<ModularRig>("Body");
            _wardrobe.Dress(body, Appearances.Starting(_wardrobe.Content) with { Hair = new WearableId(hair) });
            var one = new Worn(hair, _wardrobe.Content.Wearables.Get(new WearableId(hair)).Model!, body, strands);
            await _host.ToSignal(_host.GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            _host.GetViewport().GuiReleaseFocus(); // il menu è aperto dietro, e terrebbe i comandi
            _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = true });
            _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = false });
            await _host.ToSignal(_host.GetTree().CreateTimer(1.2), SceneTreeTimer.SignalName.Timeout);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"[test-game] capelli: {hair} in partita: {one.Inside:0.00} unità nel corpo, staccati di {one.Detached:0.00}, sporgono di {one.Degrees:0}° (media {one.MeanDegrees:0}°), punto più basso {one.Lowest:0.0} ({one.Where}; basso {player.Animator.Motion?.LowWeight}, molle {one.Skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.Active})"));
            if (one.Inside > MostInsideOf(hair) || player.Animator.Motion?.LowWeight < 0.99f)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture, $"capelli: {hair} accovacciato in partita: {one.Inside:0.00} unità ({one.Where}; al più {MostInsideOf(hair)}), basso {player.Animator.Motion?.LowWeight}"));
            }

            scene.Free();
        }
    }

    // Vestito, spostato di colpo, girato o tornato vicino: al primo fotogramma i capelli sono come da fermo. Oltre la distanza delle
    // facce, o dietro la camera, le molle si fermano; e un fotogramma non alloca niente.
    private async Task ItSettlesAtOnce_AndStopsFarAway()
    {
        var camera = new Camera3D { Current = true, Position = new Vector3(0f, 1.5f, 5f) };
        _host.AddChild(camera);
        var body = GameScenes.Instantiate<ModularRig>("res://scenes/visual/base_body.tscn");
        _host.AddChild(body);
        _wardrobe.Dress(body, Appearances.Starting(_wardrobe.Content) with { Hair = new WearableId("hair_two_braids") });
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        skeleton.ModifierCallbackModeProcess = Skeleton3D.ModifierCallbackModeProcessEnum.Manual;
        if (skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName) is not { } motion)
        {
            _failures.Add("capelli: le due trecce non hanno chi le muove");
            camera.Free();
            body.Free();
            return;
        }

        motion.SetProcess(false);
        var tip = skeleton.FindBone("hair_left_4");
        var (rest, seen, isSeen) = (skeleton.GetBoneGlobalRest(tip).Origin, Vector3.Zero, false);
        skeleton.SkeletonUpdated += () => (seen, isSeen) = (skeleton.GetBoneGlobalPose(tip).Origin, true);

        async Task<float> Moved()
        {
            isSeen = false;
            motion._Process(Frame);
            skeleton.Advance(Frame);
            for (var wait = 0; wait < 5 && !isSeen; wait++)
            {
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame); // la posa arriva a fine fotogramma, o a quello dopo
            }

            return seen.DistanceTo(rest) * Units;
        }

        async Task Expect(string what, bool active, float most)
        {
            var moved = await Moved();
            if (motion.Active != active || moved > most)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture, $"capelli: {what} la punta si sposta di {moved:0.00} unità (al più {most}), molle {motion.Active}, attese {active}"));
            }
        }

        await Expect("appena messi,", true, 0.1f);
        body.Position = new Vector3(0f, 0f, -0.1f);
        if (await Moved() < 0.3f)
        {
            _failures.Add("capelli: partendo a sei metri al secondo non restano indietro");
        }

        camera.Position = new Vector3(300f, 21.5f, 5f);
        (body.Position, body.Rotation) = (new Vector3(300f, 20f, 0f), new Vector3(0f, 2f, 0f));
        await Expect("dopo un viaggio,", true, 0.1f);
        await Expect("al fotogramma dopo il viaggio,", true, 0.1f);
        camera.Position = new Vector3(300f, 21.5f, 25f);
        await Expect("a 25 metri", false, 0.1f);
        camera.Position = new Vector3(300f, 21.5f, 5f);
        await Expect("tornati vicino", true, 0.1f);
        camera.Position = new Vector3(300f, 21.5f, -5f);
        await Expect("dietro la camera", false, 0.1f);
        camera.Position = new Vector3(300f, 21.5f, 5f);

        var least = long.MaxValue;
        for (var turn = 0; turn < 5; turn++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 0; frame < 100; frame++)
            {
                motion._Process(Frame);
            }

            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        if (least != 0)
        {
            _failures.Add($"capelli: 100 fotogrammi allocano {least} byte");
        }

        camera.Free();
        body.Free();
    }

    // Le ossa arrivano con la capigliatura: chi ha i capelli corti ha solo quelle del corpo, e chi li cambia riusa quelle che ci sono.
    private async Task TheBonesBelongToTheHair()
    {
        var body = GameScenes.Instantiate<ModularRig>("res://scenes/visual/base_body.tscn");
        _host.AddChild(body);
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        var own = skeleton.GetBoneCount();
        var starting = Appearances.Starting(_wardrobe.Content);
        foreach (var (hair, bones, chains) in new[] { ("hair_short", 0, -1), ("hair_braid", 4, 1), ("hair_ponytail", 4, 1), ("hair_short", 4, 0), ("hair_none", 4, 0), ("hair_two_braids", 12, 2), ("hair_braid", 12, 1) })
        {
            _wardrobe.Dress(body, starting with { Hair = new WearableId(hair) });
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
            var found = skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.SettingCount ?? -1;
            if (skeleton.GetBoneCount() - own != bones || found != chains)
            {
                _failures.Add($"capelli: con {hair} lo scheletro ha {skeleton.GetBoneCount() - own} ossa in più (attese {bones}) e {found} pezzi che cadono (attesi {chains})");
            }
        }

        // Nel giro del motore, senza farlo avanzare a mano: la posa che si vede resta indietro.
        var (tip, most) = (skeleton.FindBone("hair_back_4"), 0f);
        skeleton.SkeletonUpdated += () => most = Math.Max(most, skeleton.GetBoneGlobalPose(tip).Origin.DistanceTo(skeleton.GetBoneGlobalRest(tip).Origin) * Units);
        var camera = new Camera3D { Current = true, Position = new Vector3(0f, 1.5f, 5f) };
        _host.AddChild(camera);
        for (var frame = 0; frame < 20; frame++)
        {
            body.Position += new Vector3(0f, 0f, -5f * (float)_host.GetProcessDeltaTime());
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        if (most < 0.5f)
        {
            _failures.Add($"capelli: nel gioco la treccia di chi corre si sposta di {most:0.00} unità");
        }

        camera.Free();
        body.Free();
    }

    private sealed record Strand(Vector3 From, Vector3 To);

    private sealed record Deed(string Name, float Seconds, Func<PlayerAvatar, float, Vector3> Act, float MostDegrees, float LeastDegrees = 0f, bool OnFloor = false, float MostInside = HairCheck.MostInside);

    // Una pedina con la sua capigliatura, e le misure peggiori viste finora. Contro il corpo e tutti i vestiti insieme, blocco per blocco:
    // i capelli stanno sopra al più largo, qualunque cosa si porti. Di una ciocca si guardano i blocchi interi, non le ossa.
    private sealed class Worn
    {
        private static readonly string[] Surfaces =
        [
            "base", "abito_sopra_camicia", "abito_sopra_tunica", "abito_sopra_gilet", "abito_sotto_pantaloni", "abito_sotto_corti", "abito_sotto_gonnellino",
        ];

        private readonly int _head;
        private readonly (Vector3 From, Vector3 To, int First, int Last, Transform3D FirstRest, Transform3D LastRest)[] _strands;
        private readonly (int Bone, string Name, Vector3[] Points, Vector3 Middle, Basis Turn, Vector3 Half)[] _blocks;
        private readonly (int Bone, string Name, Transform3D ToBox, Vector3 Half)[] _body;
        private readonly ModularRig _rig;
        private (int Bone, string Name, Transform3D ToBox, Vector3 Half)[] _outfit = [];
        private bool? _drawn;
        private readonly (int Bone, string Name, Vector3[] Points, Vector3 Middle, Basis Turn, Vector3 Half)[] _all;
        private float _seconds;

        public Worn(string hair, string model, ModularRig body, Strand[] strands, bool isBeard = false)
        {
            (Hair, IsBeard, Skeleton) = (hair, isBeard, body.GetNode<Skeleton3D>("Model/Skeleton3D"));
            _head = Skeleton.FindBone("head");
            _body = [.. Surfaces.SelectMany(name => Blocks(name).Where(block => Skeleton.GetBoneName(block.Bone) != "head").Select(block => (block.Bone, $"{block.Name} di {name}", block.Place.AffineInverse(), block.Half)))];
            var blocks = Blocks(model).Where(block => isBeard || Skeleton.GetBoneName(block.Bone).StartsWith(HairMotion.BonePrefix, StringComparison.Ordinal)).ToList();
            _blocks = [.. blocks.Select(block => (block.Bone, block.Name, Skin(block.Half).Select(point => block.Place * point).ToArray(), block.Place.Origin, block.Place.Basis, block.Half))];
            _rig = body;
            SeeOutfit();
            _all = _outfit.Length == 0 ? [] : [.. Blocks(model).Select(block => (block.Bone, block.Name, Skin(block.Half).Select(point => block.Place * point).ToArray(), block.Place.Origin, block.Place.Basis, block.Half))];
            _strands = [.. (isBeard ? Fallen(model) : strands).Select(strand =>
            {
                var (from, to) = (strand.From / Units, strand.To / Units);
                var tips = Enumerable.Range(0, Skeleton.GetBoneCount()).Where(bone => Skeleton.GetBoneName(bone).StartsWith(HairMotion.BonePrefix, StringComparison.Ordinal));
                var last = Skeleton.GetBoneParent(tips.MinBy(bone => Skeleton.GetBoneGlobalRest(bone).Origin.DistanceSquaredTo(to)));
                var first = last;
                while (Skeleton.GetBoneParent(first) is var parent && parent != _head)
                {
                    first = parent;
                }

                return (from, to, first, last, Skeleton.GetBoneGlobalRest(first).AffineInverse(), Skeleton.GetBoneGlobalRest(last).AffineInverse());
            })];
            Skeleton.SkeletonUpdated += Measure;
        }

        public string Hair { get; }

        public bool IsBeard { get; }

        public PlayerAvatar? Avatar { get; init; }

        public Skeleton3D Skeleton { get; }

        public float Inside { get; private set; }

        /// <summary>Quale blocco entra di più, e in quale.</summary>
        public string Where { get; private set; } = "";

        /// <summary>Di ogni blocco, anche della testa, quanto entra in ogni pezzo della classe, al peggio e in unità.</summary>
        public Dictionary<(bool IsStrand, string Block, string Piece), float> InOutfit { get; } = [];

        /// <summary>Lo stesso, dei pezzi di una barba fermi sulla testa.</summary>
        public (float Depth, string Where) Rigid { get; private set; }

        /// <summary>Quanto una gamba o un braccio entra in ciò che cade di una barba.</summary>
        public (float Depth, string Where) Limbs { get; private set; }

        public float Detached { get; private set; }

        public float Degrees { get; private set; }

        /// <summary>Il punto più basso di ciò che pende, in unità dal pavimento.</summary>
        public float Lowest { get; set; } = float.PositiveInfinity;

        public float MeanDegrees => _seconds / Math.Max(1, Frames);

        public int Frames { get; private set; }

        // Ciò che c'è sui socket e sulle ossa, dove sta adesso. Di ciò che è in mano si guarda solo lo scudo: il resto va dove va il colpo.
        private void SeeOutfit()
        {
            if (_rig.Outfit is not { } outfit || _drawn == outfit.IsDrawn)
            {
                return;
            }

            _drawn = outfit.IsDrawn;
            _outfit = [.. outfit.Sockets.Select(socket => (Node)_rig.Mounted(socket)!).Concat(outfit.Mounts.Where(mount => !mount.BoneName.StartsWith("hand_", StringComparison.Ordinal)))
                .SelectMany(root => root.FindChildren("*", nameof(Node3D), true, false).Prepend(root)).OfType<Node3D>().Where(node => node.SceneFilePath.EndsWith(".bbmodel", StringComparison.Ordinal)).SelectMany(Pieces)];
        }

        /// <summary>Se il pezzo della classe sta su un braccio o una gamba.</summary>
        public bool IsLimb(string piece) => _outfit.Any(part => part.Name == piece && !IsTrunk(part.Bone));

        /// <summary>I pezzi della classe che non poggiano sul corpo, e il vuoto che hanno sotto. Com'è disegnato: stanno fermi sul loro osso.</summary>
        public IEnumerable<string> Loose()
        {
            var pieces = _outfit.Select(piece => (piece.Name, piece.Bone, Place: Skeleton.GetBoneGlobalRest(piece.Bone) * piece.ToBox.AffineInverse(), piece.Half)).ToList();
            var gaps = pieces.Select(piece => _body.Where(part => part.Bone == piece.Bone || (IsTrunk(part.Bone) && IsTrunk(piece.Bone)))
                .Min(part => Gap(piece.Place, piece.Half, Skeleton.GetBoneGlobalRest(part.Bone) * part.ToBox.AffineInverse(), part.Half))).ToList();
            var resting = Enumerable.Range(0, pieces.Count).Where(index => gaps[index] <= MostGap).ToHashSet();
            for (var count = 0; count < resting.Count;)
            {
                count = resting.Count;
                resting.UnionWith(Enumerable.Range(0, pieces.Count).Where(index => resting.Any(other => pieces[other].Bone == pieces[index].Bone
                    && (pieces[other].Name == ShieldGrip || Volume(pieces[other].Half) >= Volume(pieces[index].Half) - 1e-6f)
                    && Gap(pieces[index].Place, pieces[index].Half, pieces[other].Place, pieces[other].Half) <= 0.01f)).ToList());
            }

            return Enumerable.Range(0, pieces.Count).Where(index => !resting.Contains(index)).Select(index => string.Create(CultureInfo.InvariantCulture, $"{pieces[index].Name} è staccato dal corpo di {gaps[index]:0.0} unità"));

            static float Volume(Vector3 half) => half.X * half.Y * half.Z;
        }

        /// <summary>
        /// Quanto acciaio del petto si vede di fronte, com'è adesso, con un pezzo di barba sopra, sotto e da tutti e due i lati: in unità quadre.
        /// </summary>
        public float SteelInBeard()
        {
            const float Step = 0.25f;
            const int Wide = 48;
            const int High = 64;
            var middle = Skeleton.GetBoneGlobalPose(Skeleton.FindBone("torso")) * new Vector3(0f, 6f / Units, 0f);
            var beard = Seen(_all.Select(block => ((Skeleton.GetBoneGlobalPose(block.Bone) * new Transform3D(block.Turn, block.Middle)).AffineInverse(), block.Half)));
            var steel = Seen(_outfit.Where(part => Steel.Any(part.Name.StartsWith)).Select(part => (part.ToBox * Skeleton.GetBoneGlobalPose(part.Bone).AffineInverse(), part.Half)));
            var rest = Seen(_body.Concat(Blocks("base").Where(block => block.Bone == _head).Select(block => (block.Bone, block.Name, block.Place.AffineInverse(), block.Half)))
                .Select(part => (part.Item3 * Skeleton.GetBoneGlobalPose(part.Item1).AffineInverse(), part.Item4)));
            var count = 0;
            for (var x = 0; x < Wide; x++)
            {
                for (var y = 0; y < High; y++)
                {
                    if (steel[x, y] < beard[x, y] && steel[x, y] < rest[x, y] && Range(0, x).Any(other => IsBeardAt(other, y)) && Range(x + 1, Wide).Any(other => IsBeardAt(other, y))
                        && Range(0, y).Any(other => IsBeardAt(x, other)) && Range(y + 1, High).Any(other => IsBeardAt(x, other)))
                    {
                        count++;
                    }
                }
            }

            return count * Step * Step;

            bool IsBeardAt(int x, int y) => float.IsFinite(beard[x, y]);

            static IEnumerable<int> Range(int from, int to) => Enumerable.Range(from, to - from);

            // Di ogni punto guardato di fronte, quanto è lontana la prima scatola che incontra.
            float[,] Seen(IEnumerable<(Transform3D ToBox, Vector3 Half)> boxes)
            {
                var (seen, all) = (new float[Wide, High], boxes.ToList());
                for (var x = 0; x < Wide; x++)
                {
                    for (var y = 0; y < High; y++)
                    {
                        seen[x, y] = float.PositiveInfinity;
                        var eye = middle + (new Vector3((x + 0.5f - (Wide / 2)) * Step, (y + 0.5f - (High / 2)) * Step, -32f) / Units);
                        foreach (var (toBox, half) in all)
                        {
                            var (from, along) = (toBox * eye, toBox.Basis * Vector3.Back);
                            var (near, far) = (0f, float.PositiveInfinity);
                            for (var axis = 0; axis < 3; axis++)
                            {
                                if (Mathf.Abs(along[axis]) < 1e-6f)
                                {
                                    far = Mathf.Abs(from[axis]) > half[axis] ? -1f : far;
                                    continue;
                                }

                                var (one, two) = ((-half[axis] - from[axis]) / along[axis], (half[axis] - from[axis]) / along[axis]);
                                (near, far) = (Math.Max(near, Math.Min(one, two)), Math.Min(far, Math.Max(one, two)));
                            }

                            seen[x, y] = near <= far ? Math.Min(seen[x, y], near) : seen[x, y];
                        }
                    }
                }

                return seen;
            }
        }

        // Il vuoto fra due scatole, in unità: 0 se si toccano.
        private static float Gap(Transform3D one, Vector3 half, Transform3D other, Vector3 otherHalf)
        {
            return Math.Min(Nearest(one, half, other.AffineInverse(), otherHalf), Nearest(other, otherHalf, one.AffineInverse(), half));

            static float Nearest(Transform3D place, Vector3 half, Transform3D toBox, Vector3 box) =>
                Skin(half).Min(point => ((toBox * place * point).Abs() - box).Max(Vector3.Zero).Length()) * Units;
        }

        private bool IsTrunk(int bone) => Skeleton.GetBoneName(bone) is "torso" or "pelvis";

        public void Step(float seconds)
        {
            Skeleton.ModifierCallbackModeProcess = Skeleton3D.ModifierCallbackModeProcessEnum.Manual;
            var motion = Skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName);
            motion?.SetProcess(false);
            motion?._Process(seconds);
            Skeleton.Advance(seconds);
        }

        private void Measure()
        {
            Frames++;
            var head = Skeleton.GetBoneGlobalPose(_head) * Skeleton.GetBoneGlobalRest(_head).AffineInverse();
            var most = 0f;
            foreach (var strand in _strands)
            {
                var anchor = head * strand.From;
                Detached = Math.Max(Detached, (Skeleton.GetBoneGlobalPose(strand.First) * (strand.FirstRest * strand.From)).DistanceTo(anchor) * Units);
                var tip = Skeleton.GetBoneGlobalPose(strand.Last) * (strand.LastRest * strand.To);
                most = Math.Max(most, Mathf.RadToDeg((tip - anchor).AngleTo(strand.To - strand.From)));
            }

            Degrees = Math.Max(Degrees, most);
            _seconds += most;
            foreach (var block in _blocks)
            {
                var pose = Skeleton.GetBoneGlobalPose(block.Bone);
                var isRigid = block.Bone == _head;
                foreach (var point in block.Points)
                {
                    Lowest = Math.Min(Lowest, (pose * point).Y * Units);
                }

                foreach (var part in _body)
                {
                    var depth = Depth(block, part);
                    if (isRigid)
                    {
                        Rigid = depth > Rigid.Depth ? (depth, $"{block.Name} in {part.Name}") : Rigid;
                    }
                    else if (IsBeard && !IsTrunk(part.Bone))
                    {
                        Limbs = depth > Limbs.Depth ? (depth, $"{block.Name} in {part.Name}") : Limbs;
                    }
                    else if (depth > Inside)
                    {
                        (Inside, Where) = (depth, $"{block.Name} in {part.Name}");
                    }
                }
            }

            SeeOutfit();
            foreach (var block in _all)
            {
                foreach (var part in _outfit)
                {
                    if (Depth(block, part) is var depth and > 0f)
                    {
                        var pair = (Skeleton.GetBoneName(block.Bone).StartsWith(HairMotion.BonePrefix, StringComparison.Ordinal), block.Name, part.Name);
                        InOutfit[pair] = Math.Max(depth, InOutfit.GetValueOrDefault(pair));
                    }
                }
            }
        }

        // Di una barba lunga il filo che cade va dalla prima all'ultima delle sue ossa.
        private static Strand[] Fallen(string model)
        {
            var bones = BlockModelReader.Read($"{model}.bbmodel", FileAccess.GetFileAsString($"res://asset/modelli/{model}.bbmodel")).Value.Bones.Where(bone => bone.Name.StartsWith(HairMotion.BeardPrefix, StringComparison.Ordinal)).ToList();
            return bones.Count == 0 ? [] : [new(ToGodot(bones[0].Origin), ToGodot(bones[^1].Origin))];
        }

        // Quanto il blocco entra nella scatola, in unità.
        private float Depth((int Bone, string Name, Vector3[] Points, Vector3 Middle, Basis Turn, Vector3 Half) block, (int Bone, string Name, Transform3D ToBox, Vector3 Half) part)
        {
            var inBox = part.ToBox * Skeleton.GetBoneGlobalPose(part.Bone).AffineInverse() * Skeleton.GetBoneGlobalPose(block.Bone);
            var most = 0f;
            var (away, basis) = ((inBox * block.Middle).Abs() - part.Half, inBox.Basis * block.Turn);
            var reach = (basis.X.Abs() * block.Half.X) + (basis.Y.Abs() * block.Half.Y) + (basis.Z.Abs() * block.Half.Z);
            if (away.X > reach.X || away.Y > reach.Y || away.Z > reach.Z)
            {
                return most; // troppo lontani per toccarsi
            }

            foreach (var point in block.Points)
            {
                var room = part.Half - (inBox * point).Abs();
                most = Math.Max(most, Math.Min(room.X, Math.Min(room.Y, room.Z)) * Units);
            }

            return most;
        }

        // I blocchi di un pezzo della classe, rispetto all'osso che lo porta: il suo socket, e il pezzo con l'origine lì.
        private static IEnumerable<(int Bone, string Name, Transform3D ToBox, Vector3 Half)> Pieces(Node3D piece)
        {
            var (onBone, parent) = (piece.Transform, piece.GetParent<Node3D>());
            while (parent is not BoneAttachment3D)
            {
                (onBone, parent) = (parent.Transform * onBone, parent.GetParent<Node3D>());
            }

            var bone = parent.GetParent<Skeleton3D>().FindBone(((BoneAttachment3D)parent).BoneName);
            var model = BlockModelReader.Read(piece.SceneFilePath.GetFile(), FileAccess.GetFileAsString(piece.SceneFilePath)).Value;
            return model.Cubes.Select(cube =>
            {
                // Un pezzo stretto dalla sua scena, come la corda o il fodero, si misura com'è nel gioco.
                var (place, half) = Place(cube);
                var there = onBone * place;
                return (bone, cube.Name, there.Orthonormalized().AffineInverse(), half * there.Basis.Scale);
            });
        }

        // I blocchi di un modello: l'osso, dove stanno rispetto all'osso e metà della loro misura, in metri del modello.
        private List<(int Bone, string Name, Transform3D Place, Vector3 Half)> Blocks(string name)
        {
            var model = BlockModelReader.Read($"{name}.bbmodel", FileAccess.GetFileAsString($"res://asset/modelli/{name}.bbmodel")).Value;

            // Un giunto si piega a metà: la parte in alto segue l'osso di sopra.
            var cubes = model.Cubes.SelectMany(cube => cube.Name.StartsWith("giunto_", StringComparison.Ordinal)
                ? new[] { cube with { From = cube.From with { Y = (cube.From.Y + cube.To.Y) / 2f }, Bone = model.Bones[cube.Bone].Parent }, cube with { To = cube.To with { Y = (cube.From.Y + cube.To.Y) / 2f } } }
                : [cube]);
            return [.. cubes.Select(cube =>
            {
                var bone = Skeleton.FindBone(model.Bones[cube.Bone].Name);
                var (place, half) = Place(cube);
                return (bone, cube.Name, Skeleton.GetBoneGlobalRest(bone).AffineInverse() * place, half);
            })];
        }

        private static (Transform3D Place, Vector3 Half) Place(ModelCube cube)
        {
            var turn = ModelPoses.RotationOf(cube.Rotation);
            var (origin, middle) = (ToGodot(cube.Origin), ToGodot((cube.From + cube.To) / 2f));
            var basis = new Basis(new Quaternion(turn.X, turn.Y, turn.Z, turn.W));
            return (new Transform3D(basis, (origin + (basis * (middle - origin))) / Units), ToGodot(cube.To - cube.From) / 2f / Units);
        }

        // I punti della superficie di un blocco, ogni mezza unità al più.
        private static IEnumerable<Vector3> Skin(Vector3 half)
        {
            var steps = (half * Units * 4f).Ceil();
            for (var x = 0; x <= steps.X; x++)
            {
                for (var y = 0; y <= steps.Y; y++)
                {
                    for (var z = 0; z <= steps.Z; z++)
                    {
                        if (x == 0 || y == 0 || z == 0 || x == steps.X || y == steps.Y || z == steps.Z)
                        {
                            yield return ((new Vector3(x, y, z) / steps * 2f) - Vector3.One) * half;
                        }
                    }
                }
            }
        }

        private static Vector3 ToGodot(System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);
    }
}
