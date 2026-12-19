namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// Il relay delle partite fra case diverse (<c>relay</c> in <c>parametri.json</c>, ARCHITETTURA §6.2,
/// A-27, RNF-05): l'indirizzo e le porte di default e i tempi di «Ospita» e «Unisciti»; e (SNZ-405) il tetto
/// dell'attesa dell'ospite per chi porta col gruppo. La chiave del gruppo non sta qui: sta nelle impostazioni
/// locali di chi ospita.
/// </summary>
/// <param name="Address">
/// L'IPv4 del relay, o vuoto finché il relay non c'è: allora «Ospita» non lo prova e mostra il codice di
/// formato 1. Mai 0.0.0.0.
/// </param>
/// <param name="ClientPort">La porta UDP del relay per il traffico dei client (va nel codice d'invito); da 1 a 65535.</param>
/// <param name="ControlPort">La porta UDP del canale di controllo dell'ospite; da 1 a 65535, diversa da <paramref name="ClientPort"/>.</param>
/// <param name="DirectAttemptSeconds">Il tempo del tentativo diretto in rete locale prima del relay (formato 2); maggiore di 0.</param>
/// <param name="OpenTimeoutSeconds">Entro quanto il relay deve aprire la partita, se no «Ospita» mostra il formato 1; maggiore di 0.</param>
/// <param name="PollSeconds">Ogni quanto l'ospite chiede al relay i client in arrivo; maggiore di 0.</param>
/// <param name="GatherSeconds">
/// SNZ-405: per quanto, dopo aver portato il gruppo in un luogo, l'ospite scarta le richieste di passaggio finché qualcuno dei portati non dice di
/// essere arrivato; passato il tetto le accetta lo stesso, così un client che non arriva non chiude i passaggi a tutti. Maggiore di 0.
/// </param>
public sealed record RelayParameters(
    string Address,
    int ClientPort,
    int ControlPort,
    double DirectAttemptSeconds,
    double OpenTimeoutSeconds,
    double PollSeconds,
    double GatherSeconds);
