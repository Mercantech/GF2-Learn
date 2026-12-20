# GF2 Learn

Central læringsplatform til **Grundforløb 2 programmering** med C#, Git, opgaver og projekter.

Læringsplatformen er tilgængelig på [learn.gf2.dk](https://learn.gf2.dk). Se [undervisningsvejledningen](https://learn.gf2.dk/undervisningsvejledning) for forslag til planlægning og brug med et hold.

Se [deployment og `.env`](DEPLOYMENT.md) for lokal Docker, Dokploy og valg af login.

## Stack

- **Blazor Web App** (.NET 10) med Static SSR
- **Markdown + YAML frontmatter** i `content/` (versioneret i Git)
- **Markdig** til rendering med custom directives (`:::git-step`, `:::exercise`, osv.)
- **PostgreSQL** til konti, progression og hold
- **Lokale konti** eller **Mercantec Auth** med OAuth 2.0 og PKCE
- **Docker** + Cloudflare Tunnel til deploy

## Tre sektioner

| Sektion | Indhold |
|---------|---------|
| **Pensum** | C#-teori og Git |
| **Opgaver** | Øvelser i grundlæggende programmering |
| **Projekter** | 7 forløb i tre niveauer (begynder → mellem → avanceret/AD) |

Pensum, opgaver og projekter er **offentligt tilgængelige**. `/profile` kræver login.

Tryk **Ctrl+K** eller **⌘+K** for at søge på tværs af de tre sektioner. Brug piletasterne til at vælge et resultat, Enter til at åbne det og Escape til at lukke søgningen. I kodeeditoren har editorens egne genveje forrang.

Filtre og søgeord på oversigtssider følger med, når du deler adressen. Forsidens **Senest åbnet** husker den seneste indholdsside i den aktuelle fane. Det er en genvej til siden og siger intet om, hvor meget du har gennemført.

På en opgaveside åbner **Kapitler** sidemenuen. Luk den med Escape, krydset eller et klik udenfor. Brug pilene eller opgavevælgeren til at skifte opgave. **Fokus** skjuler topmenuen og sidefoden. Under **•••** kan du nulstille, kopiere og formatere koden.

Efter en kørsel kan du trække i skillelinjen mellem editor og konsol eller markere den med Tab og bruge piletasterne. Dobbeltklik gendanner standardstørrelsen. **Konsol** skjuler eller viser resultatet uden en ny kørsel. Browseren husker fokusvisningen og størrelsen på tværs af opgaver og kapitler. Visning ved siden af hinanden og visning over hinanden har hver sin indstilling.

## Mine data

Efter login kan du åbne [Mine data](https://learn.gf2.dk/profile/data) fra profilmenuen. Vælg et nøgletal for at se de tilhørende opgaver, quizsvar eller læste kapitler.

- **Opgaver** gemmer automatisk en kladde pr. delopgave. Brug **Gem** eller **Ctrl+S** til at gemme en version. Du kan se og kopiere de seneste ti versioner. Kode over 16.000 tegn afvises uden at ændre den gemte kode.
- **Quiz** viser, når svaret er gemt. Brug **Prøv igen**, hvis forbindelsen svigter. Hold fanen åben, indtil gemningen er bekræftet.
- **Pensum** registrerer kun kapitler, du selv markerer som læst. Du kan fortryde i kapitlet.

**Eksportér** henter en læsbar JSON-fil med dine kodeversioner, kladder, godkendelser, quizsvar og læsemarkeringer. Opbevar filen privat. **Importér** viser, hvad der kan gendannes, før du bekræfter. Dubletter og ændringer, der ville overskrive eksisterende arbejde, springes over.

Import kræver samme konto og adgang til installationens oprindelige Data Protection-nøgler. Bevar derfor både PostgreSQL og Docker-volumenet `dataprotection` ved flytning eller gendannelse. Forhåndsvisningen gælder i ti minutter og skal fornyes, hvis dine data ændrer sig i mellemtiden.

## Lokal udvikling

Den dokumenterede Docker-opsætning starter både appen og PostgreSQL. Ved direkte udvikling med .NET 10 SDK kan du starte webprojektet fra projektroden.

```sh
dotnet run --project src/GF2Learn.Web --launch-profile http
```

Åbn [webprojektet](http://localhost:5083). Angiv `ConnectionStrings__DefaultConnection` til din udviklingsdatabase, hvis du bruger lokale konti eller gemmer progression. Et centralt login på denne port kræver callbacken `http://localhost:5083/signin-mercantec`.

## Underviser-dashboard

Adminområdet giver undervisere et samlet elevgitter, individuel progression og
aktiv tid på pensum- og opgavesider. Superadmins kan desuden oprette hold,
tildele registrerede elever manuelt og generere invitationslinks eller holdkoder.

| Sti | Adgang | Formål |
|-----|--------|--------|
| `/admin` | Underviser/admin | Elevoversigt, filtre og aktivitetsnøgletal |
| `/admin/students/{id}` | Underviser/admin | Progression og indholdsbrug for én elev |
| `/admin/groups` | Superadmin | Hold, medlemmer, invitationer og koder |
| `/join` | Logget ind elev | Tilmelding med holdkode |
| `/join/{token}` | Logget ind elev | Bekræft invitation |

Adgangen styres af `role`-claims og kan suppleres med en eksplicit subject-
allowlist. Rolle- og subjectværdier matches case-insensitivt:

```env
AdminAccess__EducatorRoles=teacher,underviser,admin,superadmin,super_admin
AdminAccess__SuperAdminRoles=superadmin,super_admin
AdminAccess__EducatorSubjects=
AdminAccess__SuperAdminSubjects=
```

Bruger-ID'et fra `/profile` kan indsættes i de relevante `Subjects`-felter.
Lokale konti tildeles adgang via disse felter. Brugerens visningsnavn gør det
muligt for underviseren at identificere eleven. Underviserens interne kaldenavn
gemmes separat.

Aktiv tid registreres kun for loggede elever og kun mens en pensum- eller
opgaveside er synlig, browseren har fokus, og eleven ikke har været inaktiv i
mere end ét minut. Browseren sender kumulativ tid, som aggregeres pr. dag; tallet
skal derfor læses som estimeret aktiv tid og ikke som præcis arbejdstid. Tekniske
sessions-id'er bruges kortvarigt til deduplikering og slettes senest efter ét døgn.

## Indholdsstruktur

```
content/
  pensum/           # *.md — teori
  opgaver/          # begynder/
  projekter/        # projekt-*/overview.md (ét dokument per projekt)
```

Reference-løsninger og afleveringskrav: `/projects/{slug}/solution` (Blazor). Konsol-demo-kode i `src/GF2Learn.Web/ProjectReferences/`.

### Frontmatter

```yaml
title: "Emnetitel"
order: 1
topics: [csharp, git]
kompetencemaal: ["Kan ..."]
timer: 2
difficulty: begynder    # kun opgaver
related_pensum: [02-variabler-og-datatyper]
youtube_id: "..."       # valgfri
```

### Custom directives

| Directive | Formål |
|-----------|--------|
| `:::callout type="info"` | Info/advarsel-boks |
| `:::git-step` | Git commit/branch instruktion |
| `:::exercise` | Opgavebeskrivelse |
| `:::solution` | Fold-ud løsning |
| `:::code-playground` | Interaktiv C#-playground (kører i browser via WASM). Valgfri `refs:` og `expected:` |
| `:::related-pensum` | Links til pensum |

### C# playground (browser)

På `/exercises/*` loades en WebAssembly-runtime (~15–25 MB, caches i browseren). Elever kan redigere og køre top-level C# med `Console.WriteLine` direkte på egen maskine.

Editoren er **Monaco** (samme motor som VS Code) med C#-syntax og snippets — fx skriv `cw` + **Tab** for `Console.WriteLine()`. **Ctrl+Space** viser flere snippets (`for`, `foreach`, `if`, …).

Ekstra NuGet-assemblies whitelistes i [`wwwroot/playground/playground.json`](src/GF2Learn.Web/wwwroot/playground/playground.json) — se [`wwwroot/playground/refs/README.md`](src/GF2Learn.Web/wwwroot/playground/refs/README.md).

````markdown
:::code-playground
refs: System.Text.Json
```csharp
var json = JsonSerializer.Serialize(new { navn = "Ada" });
Console.WriteLine(json);
```
expected: {"navn":"Ada"}
:::
````

Manuel test (efter `dotnet run`):

1. Åbn `/exercises/01-variabler` — gennemgå kapitel 1 og løs opgaverne i jeres konsolprojekt.
2. Indsæt syntaksfejl — compile-fejl vises i output-panelet.
3. Uendelig løkke — timeout efter 3 sekunder.
4. JSON med `System.Text.Json` uden ekstra refs — skal virke via BCL.
