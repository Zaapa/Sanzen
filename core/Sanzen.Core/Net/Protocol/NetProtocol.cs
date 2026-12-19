namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Le costanti della rete (ARCHITETTURA §6.2, §6.5, §11.5). Non sono numeri di bilanciamento: il
/// tetto di giocatori è il requisito RF-02, la porta quella di §6.2, la versione del protocollo si
/// alza a ogni cambio di un messaggio (nessuna compatibilità fra versioni: l'ingresso rifiuta).
/// </summary>
public static class NetProtocol
{
    /// <summary>
    /// La versione dei messaggi di rete: 1 è quella di T-009 (l'ingresso), 2 quella di T-010 (le RPC e le
    /// repliche della partita: stato del proprio personaggio, correzione, raccolta, presenza nel mondo), 3
    /// quella di T-011 (il personaggio del membro: <see cref="CharacterOffer"/>, <see cref="CharacterCreateRequest"/>,
    /// <see cref="CharacterReport"/>, e il rifiuto «Questo membro è già in partita»), 4 quella del rientro
    /// nell'ultimo punto (D-42: il punto e la protezione nell'offerta, e la posizione di partenza detta
    /// dall'ospite prima che il client mandi la sua), 5
    /// quella degli oggetti in rete (<see cref="ItemOffer"/>, <see cref="InventoryUpdate"/>,
    /// <see cref="PresentCharacters"/>, il rapporto coi cambi applicati, gli oggetti a terra fra le entità), 6
    /// quella del combattimento deciso dall'ospite (SNZ-92: <see cref="AbilityRequest"/>, <see cref="AbilityRefusal"/>,
    /// <see cref="HealthUpdate"/>, <see cref="ProgressUpdate"/>, <see cref="AbilityUsed"/>, la pozione chiesta all'ospite, i nemici fra le entità), 7
    /// quella della vita dei compagni (SNZ-94: <see cref="HealthUpdate.Max"/>), 8
    /// quella dell'aspetto dei personaggi (SNZ-121: nella creazione, nel personaggio offerto e fra i presenti), 9
    /// quella di chi si accovaccia (SNZ-112: <see cref="BodyState.IsLow"/>, negli stati del proprio personaggio e in quelli delle pedine), 10
    /// quella degli slanci (SNZ-119: <see cref="BodyState.Impulse"/>, negli stessi stati), 11
    /// quella del salto (SNZ-118: <see cref="BodyState.IsAirborne"/> e <see cref="BodyState.Jumps"/>, negli stessi stati), 12
    /// quella del dash (SNZ-113: <see cref="Common.ImpulseKind.Dash"/> negli stessi stati, e <see cref="HealthUpdate.Dodged"/>), 13
    /// quella dell'ora uguale per tutti (SNZ-23: <see cref="TimeUpdate"/>), 14
    /// quella che le tiene insieme: la 13 era uscita senza salto né dash; 15
    /// quella delle facce (SNZ-147: <see cref="FaceRequest"/>, <see cref="FaceShown"/> e gli occhi nell'aspetto), 16
    /// quella delle classi addosso (SNZ-5: <see cref="PresentCharacter.CharacterClass"/>), 17
    /// quella delle barbe (SNZ-151: <see cref="Data.Ids.CharacterAppearance.Beard"/>, nell'aspetto), 18
    /// quella delle armi riposte (<see cref="BodyState.IsDrawn"/>, negli stati del proprio personaggio e in quelli delle pedine), 19
    /// quella del tiro (SNZ-20: la carica in <see cref="AbilityRequest.Draw"/>, la mira e la carica in <see cref="AbilityUsed"/>), 20
    /// quella del gruppo nei luoghi di prova (SNZ-130: la RPC <c>GatherAt</c>, con cui l'ospite porta tutti in un luogo di prova), 20
    /// quella dello scudo (SNZ-190: <see cref="BodyState.IsGuarding"/> negli stati del proprio personaggio e in quelli delle pedine, e
    /// <see cref="HealthUpdate.Guard"/>), 21
    /// quella dell'inventario a griglia (SNZ-198: le pile coi loro posti in <see cref="NetCharacter.Inventory"/>, <see cref="ItemArrange"/>
    /// e il posto di arrivo in <see cref="InventoryUpdate.PutAt"/>), 22
    /// quella del KO (SNZ-203: <see cref="HealthUpdate.Down"/> e <see cref="RescueRequest"/>), 23
    /// quella dei corpi da svuotare (SNZ-43: <see cref="CorpseTake"/> e la RPC che lo porta, e ciò che il corpo porta nel testo della sua
    /// entità), 24;
    /// quella della lavorazione chiesta all'ospite (SNZ-27: <see cref="CraftRequest"/>), 25;
    /// quella della console di prova (SNZ-213: <see cref="DebugCommandRequest"/>, <see cref="DebugCommandOutcome"/> e
    /// <see cref="JoinRequest.DebugCommands"/>), 26;
    /// quella delle strutture costruite sui lotti (SNZ-26: <see cref="BuildRequest"/>, 24, e <see cref="BaseCampUpdate"/>, 25), 27;
    /// quella dei depositi delle strutture (SNZ-216: <see cref="StoreTake"/>, 26, e <see cref="StoreContents"/>, 27, e le RPC che li portano), 28;
    /// quella della pozione chiesta all'ospite, che dice quale (SNZ-220: il rombo delle scorciatoie), 29;
    /// quella dei corpi dei nemici (SNZ-214: la specie e lo stadio nel testo dell'entità <c>corpse</c>), 30;
    /// quella dell'icona dell'attenzione dei nemici (SNZ-234: il byte di <see cref="Rules.Ai.Awareness.Pack"/> nello stato replicato del nemico), 31;
    /// quella degli otto posti dell'equipaggiamento (SNZ-209: <see cref="NetCharacter.Equipment"/>, un <see cref="NetWornItem"/> per pezzo
    /// indossato, e i pezzi che si vedono in <see cref="PresentCharacter.Worn"/>), 32; le due insieme, 33;
    /// quella della mappa del dungeon (SNZ-243: <see cref="DungeonMapUpdate"/>, 28, e <see cref="BodyState.IsReadingMap"/>, la pergamena in
    /// mano, negli stati del proprio personaggio e in quelli delle pedine), 34; quella delle casse che si aprono (SNZ-241: <see cref="ChestRequest"/>,
    /// 29, e <see cref="ChestContents"/>, 30, e le RPC che li portano), 35; le due insieme, 36;
    /// quella della grande cassa del gruppo (SNZ-254: <see cref="DepositNotice"/>, 31, e la RPC che lo porta), 37;
    /// quella del grado degli oggetti (SNZ-272: <see cref="NetItem.Grade"/>, in ogni pila che viaggia), 38;
    /// quella dell'esperienza del job (SNZ-273: <see cref="NetCharacter.JobExperience"/> e <see cref="ProgressUpdate.JobExperience"/>), 39;
    /// quella del server dedicato (SNZ-292: il rifiuto <see cref="JoinRejection.ClosedToNewMembers"/>, il codice d'invito di formato 2 con
    /// <c>0.0.0.0:0</c> e la RPC con cui il server dice ai client che si ferma), 40;
    /// quella del lavoro a mano (SNZ-275: <see cref="HandworkStart"/>, 32, <see cref="HandworkPour"/>, 33, <see cref="HandworkFinish"/>, 34,
    /// <see cref="HandworkAbort"/>, 35, <see cref="HandworkAnswer"/>, 36, <see cref="HandworkBusy"/>, 37, e le RPC dei gesti che vedono gli
    /// altri, due numeri: il gesto e il suo esito), 41;
    /// quella degli stati sul combattente (SNZ-298: <see cref="StatusUpdate"/>, 38, e la RPC che lo porta, e il colpo della bruciatura in
    /// <see cref="HealthUpdate.Burn"/>), 42;
    /// quella dell'albero della classe (SNZ-345: <see cref="ClassNodeRequest"/>, 39, <see cref="ClassNodeAnswer"/>, 40, e le RPC che li portano,
    /// e le classi in <see cref="NetCharacter.Classes"/> e <see cref="ProgressUpdate.Classes"/>), 43;
    /// quella del lavoro a mano dell'alchimista (SNZ-283: la mescolata del calderone in <see cref="NetHandworkPhase.StirSeconds"/>, le boccette
    /// in più in <see cref="HandworkAnswer.ExtraProducts"/>, i gesti del mortaio e dell'alambicco e le RPC degli stadi del calderone col loro
    /// colore), 44;
    /// quella dei punti di classe a fine run (SNZ-347: <see cref="ClassRunNotice"/>, 41, e la RPC che lo porta), 45;
    /// quella della bacheca della gilda (SNZ-367: <see cref="QuestRequest"/>, 42, <see cref="QuestAnswer"/>, 43, <see cref="QuestJournalUpdate"/>,
    /// 44, e le RPC che li portano), 46;
    /// quella del bere una pozione (SNZ-383: i secondi del bere in <see cref="StatusUpdate.Drinking"/>), 47;
    /// quella senza livello né esperienza del personaggio (SNZ-348: <see cref="NetCharacter"/> e <see cref="ProgressUpdate"/> non li hanno più), 48;
    /// quella dei passaggi del dungeon chiesti da un client (SNZ-400: la RPC <c>AskPassage</c>, col numero di <see cref="Passage"/>), 49;
    /// quella dell'estrazione chiesta da un client (SNZ-404: la RPC <c>AskExtraction</c>, col nome del piano, <see cref="ExtractionAsk"/>), 50;
    /// quella della classe della run scelta all'altare (SNZ-350: <see cref="RunClassRequest"/>, 45, <see cref="RunClassAnswer"/>, 46, e le RPC che li
    /// portano; con la SNZ-409, prima che la 51 uscisse, la chiamata all'altare del gruppo: <see cref="AltarCallUpdate"/>, 47, e la RPC che lo porta), 51.
    /// </summary>
    public const int Version = 51;

    /// <summary>La porta UDP di default su cui l'ospite ascolta e che apre sul router.</summary>
    public const int DefaultPort = 27450;

    /// <summary>I giocatori in una partita, ospite compreso (RF-02).</summary>
    public const int MaxPlayers = 4;
}
