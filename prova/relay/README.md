# prova/relay — il relay di PROVA della card R-1 (SNZ-66)

**Non è il servizio `sanzen-relay`** (quello è di R-2, in `relay/`): è il relay minimo della prova
tecnica, solo su `127.0.0.1`, senza chiave del gruppo, HMAC, limiti né log ridotti. Non va su nessun
server e non è in `Sanzen.sln`.

- `RelayProva/`: la console .NET (nessun pacchetto NuGet). Inoltra i datagrammi ENet fra l'ospite e i
  client con una porta propria per client (RELAY.md §3.1) e misura il traffico per verso.
- `prova-relay.ps1`: la prova ripetibile (parametri e porte nell'intestazione). Fa la prova di
  sincronizzazione di T-010 diretta e via relay, con i processi headless del gioco e il trasporto di
  prova `gioco/test/rete/ProbeTransport.cs`.

L'esito, coi numeri, è in `docs/prove/relay-prova.md`.
