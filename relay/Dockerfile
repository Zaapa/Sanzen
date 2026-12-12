# sanzen-relay (A-27): immagine del relay delle partite. Si costruisce dalla radice del repository:
#   docker build -f relay/Dockerfile -t sanzen-relay:<tag> .
# Runbook (avvio, interruttore, chiave, log, aggiornamento, ritorno indietro): relay/README.md.
# La costruisce e la mette sul server il devops (R-6), con il permesso della persona per ogni rilascio.

# --- Costruzione: binario self-contained per linux-x64 (nessun runtime .NET nell'immagine finale) ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY core/Sanzen.Core/ core/Sanzen.Core/
COPY relay/Sanzen.Relay/ relay/Sanzen.Relay/
RUN dotnet publish relay/Sanzen.Relay/Sanzen.Relay.csproj \
        --configuration Release \
        --runtime linux-x64 \
        --self-contained true \
        -p:PublishSingleFile=true \
        -p:DebugType=none \
        --output /out

# --- Esecuzione: runtime-deps (solo le librerie di sistema), utente senza privilegi ---
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0
WORKDIR /app
COPY --from=build --chown=root:root --chmod=0555 /out/Sanzen.Relay /app/Sanzen.Relay
# L'utente «app» (UID 1654) delle immagini .NET: non root, nessuna capacità.
USER $APP_UID
# Nessun canale di diagnostica di .NET (né socket né file in /tmp): il filesystem resta in sola lettura.
ENV DOTNET_EnableDiagnostics=0
# Solo le porte UDP del relay: client, controllo, legami. Nessuna porta TCP.
EXPOSE 27450/udp 27451/udp 27460-27475/udp
# La configurazione e il file della chiave si montano in sola lettura in /etc/sanzen-relay/.
ENTRYPOINT ["/app/Sanzen.Relay", "--config", "/etc/sanzen-relay/relay.json"]
