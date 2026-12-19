using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Guild;
using Sanzen.Gameplay;
using Sanzen.Net;

namespace Sanzen.UI;

/// <summary>
/// Il diario piccolo delle quest nell'HUD (SNZ-368, docs/BACHECA_QUEST.md §1): in alto a sinistra, una riga per quest presa, col nome e il conto
/// («Larve nelle fondamenta 3/8»), nell'ordine in cui si sono prese; una quest pronta lo dice nella riga («alla gilda») e, quando lo diventa, con
/// un avviso. Senza quest prese non si vede. Si legge anche nel dungeon; il conto lo dice chi decide (<see cref="MatchQuests"/>), quello delle
/// raccolte lo zaino. Nessuna regola qui (<see cref="QuestSheet"/>), e niente a ogni fotogramma: si rifà a ogni cambio.
/// </summary>
public partial class QuestDiary : CanvasLayer
{
    /// <summary>La scena del diario.</summary>
    public const string Scene = "res://scenes/ui/quest_diary.tscn";

    private readonly List<Label> _lines = [];
    private readonly List<bool> _ready = [];
    private readonly HashSet<QuestId> _wasReady = [];
    private ContentDb? _content;
    private MatchQuests? _quests;
    private Func<ItemId, int>? _held;
    private Action<string>? _notify;
    private bool _told;
    private bool _covered;

    /// <summary>Se una schermata copre il diario (la bacheca aperta, che mostra le stesse quest): coperto non si vede.</summary>
    public bool Covered
    {
        get => _covered;
        set
        {
            _covered = value;
            Visible = !value && _lines.Count > 0;
        }
    }

    /// <summary>Le righe, una per quest presa, nell'ordine a schermo.</summary>
    public IReadOnlyList<Label> Lines => _lines;

    public PanelContainer Frame => GetNode<PanelContainer>("Frame");

    public VBoxContainer Rows => GetNode<VBoxContainer>("Frame/Rows");

    /// <summary>Se la quest della riga <paramref name="index"/> è pronta da consegnare.</summary>
    public bool IsReady(int index) => index >= 0 && index < _ready.Count && _ready[index];

    /// <summary>I dati, la bacheca in partita, gli oggetti dello zaino e chi dà l'avviso di una quest pronta.</summary>
    public void Setup(ContentDb content, MatchQuests quests, Func<ItemId, int> held, Action<string> notify)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _quests = quests ?? throw new ArgumentNullException(nameof(quests));
        _held = held ?? throw new ArgumentNullException(nameof(held));
        _notify = notify ?? throw new ArgumentNullException(nameof(notify));
        quests.JournalChanged += OnJournal;
        Refresh();
    }

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= Refresh;
        if (_quests is { } quests)
        {
            quests.JournalChanged -= OnJournal;
        }
    }

    public override void _Ready() => Visible = false;

    /// <summary>Lo zaino è cambiato: il conto delle raccolte si rilegge.</summary>
    public void OnInventoryChanged() => Refresh();

    private void OnJournal(QuestJournalUpdate update) => Refresh();

    private void Refresh()
    {
        if (!IsInsideTree() || _content is null || _quests is null || _held is null)
        {
            return;
        }

        var active = _quests.Journal is { } update ? QuestSheet.Active(QuestDiaries.FromNet(update), _content, _quests.Difficulty, _held) : [];
        while (_lines.Count > active.Count)
        {
            var last = _lines[^1];
            _lines.RemoveAt(_lines.Count - 1);
            Rows.RemoveChild(last);
            last.QueueFree();
        }

        while (_lines.Count < active.Count)
        {
            var line = new Label { AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "HudLabel", MouseFilter = Control.MouseFilterEnum.Ignore };
            Rows.AddChild(line);
            _lines.Add(line);
        }

        _ready.Clear();
        var nowReady = new HashSet<QuestId>();
        for (var index = 0; index < active.Count; index++)
        {
            var notice = active[index];
            var ready = notice.Standing == QuestStanding.Ready;
            _ready.Add(ready);
            _lines[index].Text = TextTemplate.Fill(Tr(ready ? "quest.diary.ready" : "quest.diary.line"), new Dictionary<string, string>
            {
                ["name"] = Tr(ContentTextKeys.NameKey(ContentTextKeys.QuestType, notice.Quest.Id.Value)),
                ["count"] = notice.Count.ToString(CultureInfo.InvariantCulture),
                ["goal"] = notice.Goal.ToString(CultureInfo.InvariantCulture),
            });
            if (ready)
            {
                nowReady.Add(notice.Quest.Id);
                // La prima lettura dice com'era già: l'avviso è per ciò che diventa pronto dopo.
                if (_told && !_wasReady.Contains(notice.Quest.Id))
                {
                    _notify?.Invoke(Tr("quest.diary.ready_notice"));
                }
            }
        }

        _wasReady.Clear();
        _wasReady.UnionWith(nowReady);
        _told |= _quests.Journal is not null;
        Visible = !_covered && active.Count > 0;
        // Il riquadro si stringe con le righe, che sono sempre meno di prima o di più.
        Frame.ResetSize();
    }
}
