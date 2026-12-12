# Campioni dei modelli (T-063)

Lo stesso modello come lo scrivono i due programmi che salvano i `.bbmodel`. **Sono costruiti a mano**, non
salvati davvero: nel repository non c'era un salvataggio vero della stessa forma. Le differenze sono quelle
osservate nella prova e descritte in `docs/proposte/BLOCKBENCH.md` §9.

- `salvato_server.bbmodel`, il server headless: tabulazioni, una voce per riga, `ai_used` e `ai_agents`,
  `rescale`, `light_emission`, `animations` vuoto, `path` vuoto.
- `salvato_desktop.bbmodel`, Blockbench desktop: tutto su una riga, un altro ordine delle chiavi, `source`, lo
  stato dell'editor nei gruppi, `export`, `scope`, `multi_file_ruleset`. Il contenuto di `_static` è un'ipotesi:
  i documenti ne danno solo il nome.

Quando ci sarà un salvataggio vero della stessa forma, prende il posto del file costruito.
