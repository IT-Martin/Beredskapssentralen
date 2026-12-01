<h1 align="center">Beredskapssentralen</h1>

> Gruppe 2 utvikler en **ASP.NET Core MVC-applikasjon** for å registrere ressurser og vise de på et kart.

Brukeren kan skrive inn et ressursnavn, velge kategori, sette posisjon på kartet, og registrere ressursen. Navn og koordinater vises deretter på en egen resultatside. Registrerte ressurser kan også vises samlet på kartet. Ressurser kan bare ses av offentlige aktører og leverandøren som la inn ressursen.


---

## 1. Drift og oppstart

For å kjøre prosjektet trenger du:

- **Visual Studio** med støtte for **.NET 10** og **ASP.NET Core**
- **Docker Desktop**
- MariaDB som kjører i Docker
- Internettilgang for eksterne ressurser som **Leaflet** og **OpenStreetMap**


## 2. Førstegangsoppsett

### Åpne prosjektet

1. Klon GitHub-repositoriet eller last ned prosjektet.
2. Start **Docker Desktop**.
3. Åpne `Innlevering1.slnx` i **Visual Studio**.
4. Sett `Innlevering1_Gruppe2` som **oppstartsprosjekt**.

### Opprett databasen i Docker

Kjør følgende kommando i terminalen:

```powershell
docker run --name resourcedb -p 127.0.0.1:3307:3306 -v resourcedb-data:/var/lib/mysql -e MARIADB_ROOT_PASSWORD=Password -e MARIADB_DATABASE=resourcedb -d mariadb:latest
```

Kommandoen oppretter MariaDB-containeren `resourcedb` og en database med samme navn. Databasen er tilgjengelig på port `3307` på din PC.

For å koble seg til databasen inne i containeren, åpne powershell terminal i docker og skriv følgende kommando.

```powershell
docker exec -it resourcedb mariadb -u root -p
```
Skriv inn root-passordet `Password` når du blir spurt.

## Opprett bruker inni docker containern, databasen:
```
CREATE USER 'beredskap_app'@'%'
IDENTIFIED BY 'hemmeligpassord';

GRANT SELECT, INSERT, UPDATE, DELETE, CREATE
ON resourcedb.*
TO 'beredskap_app'@'%';
```
Denne brukeren har kun tilgang til resourcedb og ikke andre databaser i MariadDB containeren.

### Konfigurer tilkoblingen for migreringer

Åpne `appsettings.json` og oppdater `ConnectionStrings`.

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=127.0.0.1;Port=3307;Database=resourcedb;User=root;Password=Password;"
}
```

> Adressen `127.0.0.1` brukes når du oppdaterer databasen med migreringer fra Visual Studio.

### Opprett databasestrukturen

Åpne **Tools → NuGet Package Manager → Package Manager Console** i Visual Studio og kjør:

```powershell
Update-Database
```

Kommandoen bruker prosjektets eksisterende migreringer til å opprette eller oppdatere tabeller og relasjoner i databasen.

### Konfigurer tilkoblingen for applikasjonen

Når migreringene er fullført, endrer du det til dette:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=host.docker.internal;Port=3307;Database=resourcedb;User=beredskap_app;Password=hemmeligpassord;"
}
```

---
> macOS kan beholde server stringen '127.0.0.1'.
## 3. Opprette Konto
Brukere har mulighet til å opprette leverandørkonto. Denne konto lagres i mariadb.

### Lokal demonstrasjons konto

Logge inn som offentlig konto:

- E-post: `offentlig@test.no`
- Passord: `offentligoffentligoffentlig`

Logge inn som Administrasjons konto:

- E-post: `admin@test.no`
- Passord: `adminadminadmin`

Kontoen er i appsettings.Development.json

### Lokal testing av organisasjonssøknad og invitasjon

Flyten kan testes uten e-post ved å sette `"LocalPreview": true` i den lokale konfigurasjonen `Innlevering1_Gruppe2/appsettings.Local.json`. Behold eventuelle andre innstillinger i filen, blant annet databasetilkoblingen. Start applikasjonen på nytt etter at innstillingen er endret.

1. Åpne **Søk om offentlig tilgang**, fyll ut organisasjonssøknaden og send den inn.
2. Logg inn som systemansvarlig. Under **Tilgangsadministrasjon** vurderer og godkjenner du søknaden.
3. Velg **Inviter første administrator**. I lokal testmodus vises en personlig testlenke øverst på siden. Åpne eller kopier lenken.
4. Fyll inn opplysningene og velg passord for den inviterte kontoen.
5. Åpne den nye testlenken som vises etter registreringen, og bekreft kontoen. Logg deretter inn med den nye kontoen.

I lokal testmodus sendes ingen e-post. Lenken vises bare rett etter at den er opprettet og kan bare brukes fra en maskin som har tilgang til den kjørende løsningen. Lokal bekreftelse viser ikke at noen har tilgang til e-postadressen. For faktisk e-postutsending må SMTP og en offentlig HTTPS-adresse konfigureres; lokal testmodus er ikke en løsning for ordinær drift.

## 4. Systemarkitektur

Applikasjonen følger Model-View-Controller-arkitekturen:

- **Model:** Inneholder entiteter som representerer dataene i databasen, blant annet kontoer, organisasjoner, ressurser, ressursbehov, ressurstyper og lokasjoner. ViewModel-klasser brukes til å motta og validere brukerinput, og til å sende nødvendige data mellom controllere og visninger.
- **View:** Består av Razor Views i `Views/`-mappen. Viewene presenterer brukergrensesnittet og viser blant annet skjemaer, navigasjon, ressursinformasjon, innloggingsstatus, kart og feilmeldinger. Bootstrap, CSS, JavaScript, Leaflet og Font Awesome brukes til utforming og interaktivitet.
- **Controller:** Mottar HTTP GET- og POST-forespørsler og styrer applikasjonens flyt. Controllerne validerer brukerinput, håndterer autentisering og autorisering, og kontrollerer hvilken informasjon brukeren har tilgang til. De samarbeider med `ApplicationDbContext`, repositories og services for å hente og lagre data, før de sender riktig ViewModel eller modell til en Razor View.



### Oppstart og webkonfigurasjon

| Komponent | Ansvar |
| --- | --- |
| `Program.cs` | Starter applikasjonen og konfigurerer konfigurasjon, MariaDB-tilkobling, Entity Framework Core, avhengighetsinjeksjon, cookie-autentisering, autorisering, rate limiting, middleware og MVC-routing. Kjører også database-migreringer og initialisering av administrator-, offentlig aktør- og demodata ved oppstart. |
| `Services/AccessFilter.cs` | Kontrollerer at innloggede kontoer fortsatt er aktive, at sikkerhetsstempelet er gyldig, og at brukerens rolle og organisasjonstilgang ikke er endret. |
| Cookie-autentisering | Lagrer innlogget bruker i en HTTP-only cookie med claims for konto-ID, e-post, navn, rolle, organisasjon og tilgangsnivå. |
| Rate limiting | Beskytter konto- og organisasjonsrelaterte endepunkter mot for mange forespørsler fra samme IP-adresse. |

### Controllere

Controllerne mottar HTTP-forespørsler, validerer input, kontrollerer tilgang og sender modeller eller ViewModels til Razor Views.

| Komponent | Ansvar |
| --- | --- |
| `Controllers/HomeController.cs` | Viser forsiden, informasjonssider og feilsider. |
| `Controllers/LoginController.cs` | Håndterer registrering, innlogging, utlogging, e-postbekreftelse og sider for manglende tilgang. |
| `Controllers/AccountController.cs` | Håndterer brukerprofil, glemt passord og opprettelse av nytt passord. |
| `Controllers/ResourcesController.cs` | Håndterer opprettelse, redigering, arkivering, gjenoppretting, detaljer og egne ressurser. Håndterer også opprettelse av forespørsler på ressurser. |
| `Controllers/NeedsController.cs` | Håndterer opprettelse, redigering, arkivering, gjenoppretting, detaljer og visning av ressursbehov. |
| `Controllers/RequestsController.cs` | Viser forespørsler og lar leverandører og offentlige aktører svare på eller avslutte forespørsler. |
| `Controllers/AvailabilityController.cs` | Viser, oppretter og fjerner tilgjengelighetsperioder for ressurser og frivilligprofiler. |
| `Controllers/VolunteersController.cs` | Viser frivilligkatalogen og lar private brukere opprette, redigere, arkivere og gjenopprette egen frivilligprofil. |
| `Controllers/IntrestsController.cs` | Filnavnet følger eksisterende skrivemåte `Intrests`, mens controller-klassen heter `InterestsController`. Håndterer visning av frivilligpåmeldinger, opprettelse av påmeldinger og svar på påmeldinger. |
| `Controllers/OrganizationsController.cs` | Håndterer organisasjonssøknader, godkjenning, avslag, sperring, invitasjoner og administrasjon av organisasjonsmedlemmer. |
| `Controllers/MapController.cs` | Henter ressurser og ressursbehov og gjør dem tilgjengelige som kartdata. Støtter også filtrering på ressurser som er tilgjengelige nå. |
| `Controllers/ExportsController.cs` | Eksporterer ressurser som CSV og viser en utskriftsvennlig ressursoversikt. |

### Tjenester

| Komponent | Ansvar |
| --- | --- |
| `Services/AccountService.cs` | Håndterer kontotilgang, kontroll av aktive kontoer, generering og hashing av tokens, passordlenker, e-postbekreftelse, SMTP-utsending og opprettelse av cookie-baserte claims. |
| `Services/WorkflowService.cs` | Samler forretningsregler for forespørsler, ressurskoblinger, reservasjoner, frivilligpåmeldinger og tilgjengelighetsperioder. Bruker database-transaksjoner og en radlås i `AppWriteLock` for å hindre samtidige konflikter. |
| `ResourceAvailability` | Beregner tilgjengelighetsstatus for ressurser basert på tilgjengelighetsperioder, arkivering og eksisterende reservasjoner. |
| `ResourceTypeIcon` | Velger ikon basert på ressurskategori og ressursnavn. |

### Datatilgang

| Komponent | Ansvar |
| --- | --- |
| `DataAccess/ApplicationDbContext.cs` | Entity Framework Core-kontekst for MariaDB. Definerer entiteter, primærnøkler, fremmednøkler, relasjoner, validering, indekser og standarddata. |
| `DataAccess/Repositories/IResourceRepository.cs` | Definerer operasjonene repository-laget tilbyr for å hente ressurser. |
| `DataAccess/Repositories/ResourceRepository.cs` | Implementerer databaseforespørsler for ressurser, inkludert eier, lokasjon og ressurstype. |
| `Migrations/` | Inneholder Entity Framework Core-migreringer som beskriver endringer i databasestrukturen. |
| `App_Data/` | Lagrer databeskyttelsesnøkler dersom `DataDirectory` ikke er konfigurert på en annen måte. |

### Domenemodeller og ViewModels

| Komponent | Ansvar |
| --- | --- |
| `Models/Entities/*.cs` | Representerer dataene som lagres i databasen, blant annet kontoer, organisasjoner, ressurser, ressursbehov, lokasjoner, reservasjoner, frivilligprofiler og ferdigheter |
| `Models/*ViewModel.cs` | Input- og presentasjonsmodeller for skjemaer og visninger. Modellene inneholder validering av brukerinput og begrenser hvilke data som sendes mellom Views og Controllere. |

### Visningslaget

| Komponent | Ansvar |
| --- | --- |
| `Views/**/*.cshtml` | Razor Views som rendrer HTML-sidene, skjemaene, kartvisningen, ressursinformasjon, brukerprofilen og administrasjonssidene. |
| `Views/Shared/_Layout.cshtml` | Felles layout med navigasjon, innloggingsinformasjon, rollebaserte menyer, Bootstrap, Font Awesome og Leaflet. |
| `ViewComponents` | Viser dynamisk informasjon i navigasjonen, blant annet antall forespørsler og frivilligpåmeldinger. |
| `wwwroot/` | Inneholder statiske filer som CSS, JavaScript, Bootstrap, Leaflet, bilder og andre frontend-ressurser. |

Tilgang kontrolleres med MVC-attributter som `[Authorize]`, rollebegrensninger, claims og `AccessFilter`. Offentlige kontoer kan i tillegg ha tilgangsnivået `Lesetilgang`, som begrenser opprettelse og endring av data.


### Roller og tilgang

Applikasjonen bruker følgende hovedroller:

| Rolle | Beskrivelse |
| --- | --- |
| `Private` | Leverandør som kan registrere ressurser og frivilligprofil, administrere tilgjengelighet og svare på forespørsler. |
| `Public` | Offentlig aktør som kan se ressurser, opprette behov, sende forespørsler og administrere frivilligpåmeldinger. |
| `Platform` | Systemansvarlig som kan behandle organisasjonssøknader og administrere organisasjoner og medlemmer. |

## Lagring av data

Data lagres permanent i en MariaDB-database som kjører i Docker. Entity Framework Core brukes som ORM og håndterer spørringer, relasjoner og migreringer.

Sentrale tabeller og entiteter inkluderer:

- `Account`
- `ProviderAccount`
- `PublicOrganization`
- `PublicActorAccount`
- `Location`
- `Resource`
- `ResourceType`
- `ResourceNeed`
- `Availability`
- `VolunteerProfile`
- `Skill`
- `Reservation`
- `ResourceMatch`
- `VolunteerInterest`
- `OrganizationInvitation`
- `AccountToken`
- `AuditEntry`.

## 5. Testing

| ID | Testscenario | Forventet resultat | Faktisk resultat | Status |
| --- | --- | --- | --- | --- |
| T1 | Logg inn med riktig e-postadresse og passord. | Brukeren blir logget inn og sendt videre til kart- eller ressurssiden. | Brukeren ble logget inn og sendt videre til kartet. | Bestått |
| T2 | Logg inn med riktig e-postadresse, men feil passord. | Innloggingen stoppes, og meldingen «Feil e-post eller passord» vises. | Innloggingen ble stoppet, og riktig feilmelding ble vist. | Bestått |
| T3 | Registrer en konto med en e-postadresse som allerede finnes. | Kontoen opprettes ikke, og brukeren får beskjed om at e-postadressen allerede er i bruk. | Kontoen ble ikke opprettet, og feilmeldingen ble vist. | Bestått |
| T4 | Registrer en ressurs, åpne «Mine ressurser» og rediger navn og beskrivelse. | De oppdaterte verdiene lagres og vises korrekt etter redigering. | Ressursen ble oppdatert, og de nye verdiene ble vist. | Bestått |
| T5 | Registrer en ressurs og slett den fra «Mine ressurser». | Ressursen fjernes fra listen og vises ikke lenger på kartet. | Ressursen ble fjernet fra både listen og kartet. | Bestått |
| T6 | Logg inn med én konto og forsøk å åpne eller redigere en ressurs som tilhører en annen konto. | Brukeren får ikke tilgang til den andre brukerens ressurs. | Tilgang til ressursen ble nektet. | Bestått |
| T7 | Logg inn, logg ut, og prøv deretter å åpne kartet eller «Mine ressurser» direkte. | Brukeren blir sendt til innloggingssiden og får ikke tilgang til beskyttede sider. | Brukeren ble sendt til innloggingssiden, og sidene var ikke tilgjengelige. | Bestått |


## Enhetstesting:

Enhetstestene ligger i `tests/Innlevering1_Gruppe2.Tests`. Krever .NET 10 SDK. Fra rotmappen kjører du dem slik:

macOS/Linux:
```bash
./run-enhetstester
```

Windows (PowerShell eller Ledetekst):
```bat
.\run-enhetstester.bat
```

Testene dekker validering av registrerings-, innloggings- og ressursmodeller, ikonvalg for ressurstyper, innlogging med ukjent e-post eller feil passord, ressursregistrering og redigering, tilgang til egne ressurser og repository-operasjoner. Databasetestene bruker en isolert EF Core-database i minnet og krever ikke en kjørende MariaDB-instans. Skriptet bruker den vanlige oppsummeringen fra `dotnet test`.

## Sikkerhetstesting

| ID | Test | Gjennomføring | Resultat | Vurdering |
| --- | --- | --- | --- | --- |
| S1 | SQL injection | Innloggingsskjemaet ble testet med ugyldig e-postadresse. Deretter ble en gyldig e-postadresse brukt sammen med `' or 1=1 ;--` i passordfeltet. | Ugyldig e-postadresse ble avvist av valideringen. Med gyldig e-postadresse og SQL-payload i passordfeltet ble meldingen «Feil e-post eller passord» vist. | Ingen innloggingsomgåelse ble påvist med dette forsøket. |
| S2 | Cross-Site Scripting (XSS) | Payloaden `<script>alert('XSS attack')</script>` ble testet i URL-en og ved registrering av en ny ressurs. | Ingen dialogboks ble vist under forsøkene. | Ingen XSS ble påvist med denne payloaden på de testede stedene. |
| S3 | Lagring av passord | Passordverdien som var lagret i databasen, ble undersøkt. | Passordet var lagret som en hash og ikke som lesbar klartekst. | Lagring som hash er observert. Hashalgoritme og innstillinger er ikke vurdert i denne testen. |
| S4 | Kryptering under overføring | Wireshark ble brukt til å undersøke trafikken mellom applikasjonen og databasen på port 3307. | Opptaket viste TLS 1.3-forhandling og etterfølgende kryptert trafikk. Ingen passord ble observert i klartekst. | TLS-kryptering ble bekreftet for de undersøkte databaseforbindelsene. |

## Sikkerhet ved registrering av offentlige organisasjoner
Når en organisasjon søker om å bli registrert som offentlig aktør, må den oppgi organisasjonsnummeret sitt. Navnet på søknaden må samsvare med navnet som er registrert fra Brønnøysundregistrene. En administrator vurderer den innsendte dokumentasjon før søknaden eventuelt godkjennes.

## Funksjonalitet

Leverandører kan:

- Opprette konto og logge inn
- Registrere ressurser med navn, kategori, beskrivelse og bilde
- Angi ressursens posisjon på et kart
- Registrere når ressursen er tilgjengelig
- Redigere og arkivere egne ressurser
- Se forespørsler og administrere reservasjoner

Offentlige aktører kan:

- Søke etter tilgjengelige ressurser
- Se ressurser i kartvisning
- Opprette behov og sende forespørsler om ressurser
- Følge statusen på forespørsler og reservasjoner
- Registrere seg gjennom invitasjon fra en organisasjon

Organisasjoner og plattformadministratorer kan:

- Administrere organisasjonstilgang
- Invitere offentlige aktører
- Behandle og godkjenne organisasjoner
- Administrere brukere og tilganger


## Tilgangskontroll

Applikasjonen bruker rollebasert tilgangskontroll. Tilgjengelige roller er blant annet:

- `Private` – leverandører som registrerer ressurser
- `Public` – offentlige aktører som søker etter og forespør ressurser
- `Platform` – administratorer for plattformen

Brukere får bare tilgang til funksjoner og data som de har tillatelse til å se. 
Leverandører kan administrere egne ressurser, mens offentlige aktører får tilgang 
til ressurser som er tilgjengelige for dem.


## Teknologi

- .NET 10
- ASP.NET Core MVC
- Entity Framework Core
- SQL-database
- Razor Views
- Bootstrap
- Kartvisning
- Rollebasert autentisering og autorisering


## Sikkerhet

Applikasjonen bruker blant annet:

- Passordhashing
- Anti-CSRF-tokens
- Rollebasert autorisering
- Parameteriserte databasekall gjennom Entity Framework Core
- Validering av brukerinput
- Rate limiting på konto-relaterte funksjoner
- Utløpende og engangsbrukte invitasjons- og bekreftelsestoken

## Brukervennlighetstesting

Begge testpersonene fikk samme oppgave i Beredskapssentralen: «Tenk deg at du har et aggregat du kan låne ut. Registrer det slik at andre kan se hvor det er tilgjengelig.» Vi ba dem starte på forsiden og observerte hvordan de fant registreringsskjemaet, fylte ut ressursinformasjonen og valgte en plassering på kartet. 

### Bruker test 1
Personen fikk til å legge inn ressurs. Det tok litt tid å finne hvor på siden man kan legge til ressursen. Inne på registrer ressurs, fant brukeren greit ut hvordan man legger inn informasjon for å registrere aggregat.

Hva vi forbedret: Vi la til en rød knapp med teksten «Registrer ressurs» for å gjøre funksjonen lettere å finne. Vi gjorde også kartet større, slik at menyen med ressursinformasjon og knappen tar opp en mindre del av kartvisningen.

### Bruker test 2
Personen reagerte litt på det å finne knappen for å legge til ressurs, og brukte dermed litt ekstra tid. Nevnte blant annet at å bruke sin nåværende GPS-posisjon for å legge til en ressurs hadde vært veldig fint.

Hva vi forbedret: Vi la til en knapp som henter brukerens nåværende GPS-posisjon. Knappen er tilgjengelig både når brukeren registrerer en ressurs og når brukeren melder et behov. Vi la også til knappen «Legg til ressurs» direkte på kartet, slik at brukeren kan starte registreringen derfra.

## Vår bruk av AI:
Dokumentasjon på vårres bruk a KI i prosjektet fra ide til koding i Github (bruksområder, verktøy og prompt-eksempler)

### Martin
Jeg har brukt KI som støtte til å forstå programmering i praksis. Leser først koden som KI svarer og prøver å forstå hva den går ut på. Hender det at jeg møter noe nye koder, funksjoner eller logikk, så ber jeg KI om å forklare hva den aktuelle kodelinjen sin funksjon er, eventuelt hvordan det henger sammen med applikasjonen. Som MVC. Samtidig gjør jeg litt research og spør LA om hjelp når det skjer.

Min læringsstrategi er mer at jeg bruker KI som hjelpe middel. Min ønske er å bearbeide det jeg lærer og huske det bedre over tid. Samtidig ha det i muskel minne. Jeg synes per i dag det er alt for lett å kopiere forslag fra KI uten å forstå dem. Målet mitt er å lære effektivt og på god måte. Samtidig å møte utfordringer og forsøke å forstå feil er viktig del av læringen min. Samtidig takle utfordringer som stopper meg opp, bruke stoppen til å søke etter feilen selv. Lese error. Å få vinne følelsen fordi jeg rette problemet. Ikke KI. Dette gir meg langsiktig motivasjon og glede i prosjektet.

Jeg bruker ChatGPT Plus, og opplever det som en nyttig læringsverktøy for meg. Det gir meg mulighet å zippe prosjektmappen, sende inn til KI. Å få den til vurdere hele prosjektet uten den endrer repo fra Git. 

Jeg har prøvd ut Copilot, men det har ikke fungert helt for meg siden det blir litt mye tull fra min side. Men det er vel smak og behag går jeg ut ifra.

### Eksempel på en prompt fra meg:

(Min prosjektmappe som ZIP.)

Ok her er prosjektmappa min. Se gjennom alt og få med deg logikken. Så få med deg hva jeg burde kommen der inne for Controller, view og model inne der.

## Ellen
Jeg har brukt ChatGPT Plus som et støtteverkøty gjennom prosjektet, hovedsakelig for å forstå teknologien vi bruker, utvikle ideer og få hjelp underveis når jeg står fast. Jeg har blant annet brukt KI til å forstå ASP.NET Core MVC, HTML/SS og hvordan Views, Controllers og ViewModels henger sammen. ChatGPT har også blitt brukt som veiledning i Git/GitHub, blant annet med branches, git status, git add, git commit og git push. 

I tillegg har jeg brukt KI til feilsøking ved å sende inn skjermbilder fra Visual Studio, terminalen og nettsiden, og til å diskutre hvordan nettsiden kan utformes. Jeg har hovedsakelig brukt KI for å forstå hva jeg gjør, ikke bare for å få en ferdig kode. Noe som har vært veldig nyttig i en slik oppgave. 

Eksempler på prompts jeg har brukt:
- "Hva er forskjellen på git commit og git push?"
- "Kan du forklare forskjellen på "a" og "li"?
- "Kan du hjelpe meg å forstå denne Git-statusen?"
- "Kan du forklare denne HTML/CSS-koden?"
 
  osv.


## Sander

Jeg har brukt ChatGPT litt underveis i prosjektet, hovedsakelig når jeg har stått fast eller trengt en forklaring på noe. Jeg har blant annet brukt det til å forstå enkelte deler av ASP.NET Core MVC og til å feilsøke når jeg har fått problemer.

Jeg har også brukt KI til å få hjelp med enkelte deler av HTML, CSS og JavaScript. Forslagene har først og fremst vært brukt som veiledning, og jeg har selv testet og tilpasset det i prosjektet.

Eksempler på prompts som eg har brukt er:

* «Kan du forklare meg denne feilmeldingen?
* «Hva gjør denne delen av koden?»
* «Hvordan fungerer Controller og View sammen i MVC?»
* «Hvorfor fungerer ikke dette?»

## Kornelius
Har brukt ChatGPT og Github Copilot. 
Bruket har hovedsakelig vært til feilsøking i kode og drøfting rundt koden. 
Til feilsøking er prompts jeg bruker hovedsakelig å lime inn konsollens feilmelding og output eller screenshots av relevant info, så skriver jeg hva jeg sliter med, hva jeg prøver å oppnå, og hva jeg tror feilen er.

## Lennart
Jeg har brukt Copilot som støtte i arbeidet for å få bedre oversikt, struktur og forståelse av hvordan prosjektet skulle bygges opp. Verktøyet hjalp med å organisere filer, forklare sammenhenger i MVC modellen og gi veiledning når jeg sto fast.
