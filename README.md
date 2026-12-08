<h1 align="center">Beredskapssentralen</h1>

> Gruppe 2 utvikler en **ASP.NET Core MVC-applikasjon** for å registrere ressurser og vise dem på et kart.

## Kom i gang med Docker Compose

Du trenger Docker Desktop (Windows/macOS) eller Docker Engine med Docker Compose (Linux), samt internettilgang for eksterne kartressurser. Du trenger ikke installere .NET eller MariaDB lokalt for å kjøre appen.

1. Klon repositoryet og gå til prosjektets rotmappe, der `compose.yaml` ligger.
2. Start Docker.
3. Kjør:

   ```bash
   docker compose up --build
   ```

   Compose bygger appen og testkjøreren, starter databasen og kjører enhetstestene før appen startes. Hvis testene feiler, stopper oppstarten av appen. Første oppstart kan ta litt tid mens Docker laster ned avhengigheter og MariaDB initialiseres.
4. Når appen starter, åpne [http://localhost:5205](http://localhost:5205). La terminalen kjøre mens du bruker appen. `Ctrl+C` stopper tjenestene.

Compose lagrer database og Data Protection-nøkler i navngitte volumer, slik at data beholdes når du stopper og starter tjenestene på nytt. Vanlig stopp uten å slette data:

```bash
docker compose down
```

### Nullstill lokal testdatabase

Hvis du vil teste en helt fersk installasjon, eller feilsøke en lokal database som er blitt feil konfigurert, kjør:

```bash
docker compose down -v
docker compose up --build
```

**Advarsel:** `docker compose down -v` sletter Compose-volumene, inkludert alle lokale databaseopplysninger og Data Protection-nøkler. Bruk bare når du er sikker på at du ikke trenger å beholde dataene.

### Nyttige kommandoer

```bash
# Se logger
docker compose logs -f app

# Start tjenestene i bakgrunnen
docker compose up --build -d

# Stopp tjenestene, men behold data
docker compose down
```

### Lokale demokontoer

- Offentlig konto: `offentlig@test.no` / `offentligoffentligoffentlig`
- Administratorkonto: `admin@test.no` / `adminadminadmin`

Dette Compose-oppsettet er ment for lokal utvikling og demonstrasjon, ikke produksjonsdrift. Standardpassordene i `compose.yaml` er kun lokale utviklingspassord.

## Enhetstesting uten Docker

Enhetstestene kan også kjøres separat med .NET 10 SDK fra repository-roten:

- macOS/Linux: `./run-enhetstester`
- Windows: `.\run-enhetstester.bat`

## Teknologi

- .NET 10 / ASP.NET Core MVC
- Entity Framework Core og MariaDB
- Razor Views, Bootstrap, CSS, JavaScript
- Leaflet og OpenStreetMap
