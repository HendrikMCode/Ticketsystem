# Schreibtisch

Eine lokale Rahmen-App für den Arbeitsalltag, gebaut mit **C# / .NET 10, Blazor (Razor-Komponenten) und SQLite**.
Die Oberfläche nutzt **Material Design 3** über [Material Web](https://material-web.dev) (`@material/web` 2.5.0), dazu die Schrift Google Sans Flex und Material Symbols von Google Fonts.
Es läuft komplett lokal auf deinem Rechner, ohne Server und ohne Datenbank-Installation.

| Modul | Adresse | Datei | Inhalt |
|---|---|---|---|
| Tickets | `/tickets` | `Daten/tickets.db` | Ticketsystem für die Entwicklung |
| Arbeitszeit | `/arbeitszeit` | `Daten/arbeitszeit.db` | Kommen/Gehen, Abwesenheiten, Auswertung, Überstundenkonto |
| Snippets | `/snippets` | `Daten/snippets.db` | Code- und Textbausteine zum Kopieren |

Die Startseite (`/`) zeigt je Modul eine Kachel. Alte Ticket-Adressen (`/board`, `/ticket/5` …) leiten auf die neuen um.

## Starten

1. **Einmalig:** das [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) installieren
   (oder in der Eingabeaufforderung: `winget install Microsoft.DotNet.SDK.10`).
2. **`start.bat` doppelklicken** (Windows), bzw. `./start.sh` (macOS/Linux).
3. Der Browser öffnet sich automatisch auf **http://localhost:5080**.

Beim allerersten Start lädt .NET einmalig die benötigten Pakete aus dem Internet.
Die Material-Komponenten, Schriften und Symbole lädt der Browser von jsDelivr und Google Fonts. Dafür braucht er Internet, sonst fehlen Buttons und Icons.
Zum Beenden das Konsolenfenster schließen.

Alternativ kannst du `Schreibtisch.csproj` in **Visual Studio** oder **Rider** öffnen und mit F5 starten.

## Daten

Jedes Modul hat seine eigene SQLite-Datei im Ordner **`Daten/`**. Die Dateien werden beim ersten Start automatisch angelegt.
**Backup** = den Ordner `Daten/` bei beendeter App kopieren. Anschauen kannst du die Dateien z. B. mit dem [DB Browser for SQLite](https://sqlitebrowser.org/).

## Tickets

| Bereich | Felder |
|---|---|
| Kopf | Ticketnummer (automatisch `DEV-0001`, `DEV-0002` …, frei änderbar), Betreff |
| Folgetickets | Knopf **Folgeticket**: neues Ticket mit derselben Nummer und Zusatz (`DEV-0001` + „Folgeticket: 2“), z. B. für spätere Rückmeldungen – das alte Ticket bleibt unverändert. Nummer im Folgeticket nicht änderbar; alle zugehörigen Tickets sind unter dem Betreff verlinkt |
| Allgemein | Ansprechpartner, Mandant, Umfeld (ein oder mehrere Einträge aus den Auswahllisten unter **Einstellungen**), Feature-Branch |
| Zeitangaben | Aufgabe erhalten, Erinnerung (mit Schnellwahl), Fälligkeitsdatum, Erledigt am |
| Status | Status, Wartet auf, Wartegrund, Wartet seit |
| Tests | Lokal-Test, Consultant-Test |
| PR-Verwaltung | PR gestellt, Keine Task mehr |
| Erledigt | Erledigt |
| Beschreibung | Freitext |
| Schritte | Datierte Notizen als Zeitleiste (Strg+Enter zum Hinzufügen) |

**Board & Tasks (wie in Azure DevOps):**
- **Board:** Kanban mit einer Spalte pro Status – Tickets per Drag & Drop verschieben (legt automatisch einen Status-Schritt an). „Erledigt“ zeigt standardmäßig die letzten 14 Tage.
- **Taskboard:** pro Ticket eine Zeile, Tasks in den Spalten Zu erledigen / In Arbeit / Erledigt. Ziehen oder auf das Symbol klicken, Doppelklick zum Bearbeiten, „+ Task“ zum Anlegen.
- **Tasks im Ticket:** Titel, Status, Restaufwand (Stunden), per Ziehen sortierbar. „Keine Task mehr“ geht automatisch an, wenn alle Tasks erledigt sind.

**Formatierung & Statistik:**
- Beschreibung und Schritte unterstützen **Markdown**: `# Überschrift`, `**fett**`, `*kursiv*`, `~~durch~~`, `` `Code` ``, Codeblöcke mit Sprache (```` ```sql ````), Listen, Checklisten (`- [ ]`), Zitate (`>`), Tabellen und Links. Codeblöcke werden eingefärbt (highlight.js) und haben einen Kopier-Knopf. Werkzeugleiste und Strg+B/I/E/K im Bearbeiten-Modus.
- **Statistik:** Kennzahlen (offen, erledigt, neu, Durchlaufzeit, Tasks), Neu/Erledigt pro Woche bzw. Monat, offene Tickets nach Status, Ø Tage je Status (aus den Status-Schritten), Verteilung der Durchlaufzeit, Tickets je Mandant und die am längsten wartenden Tickets – wählbar für 30 Tage, 90 Tage, 12 Monate oder gesamt.

**Bilder & Bearbeiten-Modus:**
- Bilder (z. B. Screenshots) in Beschreibung und Schritten: **Strg+V**, Drag & Drop oder „Bild einfügen“. Sie werden in der Datenbank gespeichert (Tabelle „Bilder“) und im Text als `![Name](bilder/ID)` referenziert. Links im Text sind klickbar.
- Bei bestehenden Tickets sind Titel, Nummer, Ansprechpartner, Mandant, Umfeld, Feature-Branch, Beschreibung und alle Datumsangaben **geschützt** – erst „Bearbeiten“ (oben) bzw. das Stift-Symbol am Abschnitt macht sie änderbar. Neue Tickets sind komplett offen.
- Feature-Branch lässt sich per Klick kopieren.

**Automatiken:**
- **Auto-Speichern:** Jede Änderung wird nach 1 Sekunde gespeichert (Anzeige oben rechts wie in Google Docs). Neue Tickets werden angelegt, sobald ein Betreff eingetragen ist. Beim Verlassen der Seite wird vorher gespeichert.
- **Datumsfilter** in der Übersicht: Erhalten, Fällig, Erinnerung, Erledigt am, Geändert – Schnellauswahl (Heute, Diese Woche, Letzte 7 Tage …) oder eigener Zeitraum. Filter stehen in der Adresse und lassen sich als Lesezeichen speichern.
- **Statusfilter** in der Übersicht: mehrere Status gleichzeitig wählbar (z. B. In Arbeit + Im Review).
- Status-, Datumsfilter und Sortierung werden **je Ansicht** (Offen, Überfällig, Erinnerungen, Alle Tickets, einzelne Status) **gespeichert** (Tabelle „Einstellungen“) und beim nächsten Öffnen dieser Ansicht automatisch wieder gesetzt; „Filter löschen“ setzt sie zurück.
- Eigene Schritte lassen sich nachträglich bearbeiten (Text und Datum), automatisch erzeugte Status-Schritte nicht.
- Status „Wartend“ setzt „Wartet seit“ automatisch auf jetzt.
- „Erledigt“ setzt den Status auf *Erledigt* und füllt „Erledigt am“.
- Überfällige Tickets und fällige Erinnerungen werden in der Übersicht hervorgehoben und oben einsortiert.
  In der Seitenleiste zählt ein Badge die fälligen Erinnerungen (wird jede Minute aktualisiert).
- Hell- und Dunkelmodus (Mond/Sonne oben rechts).
- Suche oben in der Leiste: durchsucht alle Felder und Schritte.

## Arbeitszeit

- **Stempeln:** Kommen, Pause, Gehen und Ortwechsel (Büro/Homeoffice) auf der Heute-Seite oder in der Startkachel; Einträge lassen sich nachtragen und ändern.
- **Woche und Auswertung:** Zeitbalken, Saldo, Büro-/Homeoffice-Quote, Stunden je Woche, CSV-Export.
- **Abwesenheiten:** Urlaub, Krank, Feiertage je Bundesland, eigene freie Tage, Resturlaub.
- **Überstundenkonto:** Startsaldo plus Zeiten plus Korrekturen.
- **Einstellungen:** Soll (mit „Gültig ab“), Orte, Abwesenheitsarten, Pausenabzug, Hinweise, Urlaubsanspruch. Beim ersten Mal **Bundesland, Startdatum, Startsaldo und Urlaubsanspruch** eintragen.

Die Hinweise zu Pausen und Ruhezeit sind Richtwerte, keine Rechtsberatung.

## Snippets

- Suche über Titel, Beschreibung, Tags und Inhalt; Filter nach Sammlung, Sprache, Tag und Favorit (stehen in der Adresse).
- Ein Klick kopiert. Mit dem Haken „Mit Platzhaltern“ werden `{{Name}}` bzw. `{{Name:Vorgabe}}` vorher abgefragt.
- Editor mit Auto-Speichern, Vorschau mit Farbgebung.
- Export und Import als JSON; vor jedem Import wird die Datenbank gesichert.
- Snippets liegen im Klartext: keine Passwörter oder Tokens ablegen.

## Projektstruktur

```
Kern/              Rahmen: Layout, Startseite, Einstellungen, Modul-Vertrag, UI-Bausteine, Datenbank-Hilfe
Module/<Name>/     <Name>Modul.cs, Models, Data, Services, Seiten, Komponenten
Tests/             Prüfungen der Rechenlogik (eigenes Projekt)
wwwroot/           app.css, code.js (Kopieren, Farbgebung), editor.js, bilder.js
Program.cs         Module anmelden, Datenbanken anlegen, Browser öffnen
```

Prüfungen ausführen: `dotnet run --project Tests`

### Neues Modul anlegen

1. Ordner `Module/<Name>/` anlegen und `<Name>Modul : IModul` schreiben (`Kern/Modul/IModul.cs`). Pflicht sind Id, Name, Symbol, Basisroute, Reihenfolge, `RegistriereDienste` und `InitialisiereAsync`.
2. In `Program.cs` mit `builder.Services.AddModul<<Name>Modul>(builder.Configuration);` anmelden.
3. In `appsettings.json` unter `Module` eintragen (`"Aktiv": false` blendet das Modul aus).

Module verwenden nur den Kern, nie einander.

## Einstellungen (`appsettings.json`)

- `"Urls": "http://localhost:5080"` → Port ändern, falls 5080 belegt ist.
- `"BrowserOeffnen": false` → Browser nicht automatisch öffnen.
- `"App": { "Name": … }` → Name der App.
- `"Module": { "<Name>": { "Aktiv": false } }` → Modul abschalten.
- `"Snippets": { "MaxInhaltKb": 200 }` → Größte Länge eines Snippets.

## Datenbank-Aktualisierung und Sicherungen

Beim Start prüft die App, ob neue Tabellen fehlen (`Kern/Daten/DatenbankHilfe.cs`), und ergänzt sie – vorhandene Daten bleiben erhalten.
Vor jeder solchen Änderung wird automatisch eine Kopie nach `Daten/Backups/` geschrieben.

## Hinweis zu späteren Änderungen am Datenmodell

Die Datenbank wird per `EnsureCreated()` angelegt. Wenn du später **neue Felder** hinzufügst, gibt es zwei Wege:
- **Einfach:** die Datei des Moduls in `Daten/` löschen, dann wird sie neu erzeugt. Achtung: Dabei gehen alle Daten des Moduls verloren.
- **Sauber:** auf EF-Core-Migrationen umstellen (`dotnet tool install -g dotnet-ef`, dann `dotnet ef migrations add Initial`
  und in `Program.cs` `EnsureCreated()` durch `Migrate()` ersetzen).

## Betrieb mit Docker / Rancher Desktop

Im Projektordner (neben der `.csproj`):

| Aktion | Befehl |
|---|---|
| Erststart / nach Code-Änderungen | `docker compose up -d --build` |
| Backup aller Daten | `docker compose cp schreibtisch:/app/Daten ./backup-daten` |
| Logs ansehen | `docker compose logs -f` |
| Anhalten | `docker compose stop` |

Der Container läuft mit `restart: unless-stopped`. Er startet also automatisch mit Rancher Desktop (Engine: dockerd/moby, Autostart beim Login aktiv).
Lief vorher der Container `ticketsystem`, beim ersten Start einmal `docker compose up -d --build --remove-orphans` verwenden.
Die Datenbanken liegen im Docker-Volume `ticket-daten`, die Zeitzone ist auf `Europe/Berlin` gesetzt, und die App ist nur lokal unter http://localhost:5080 erreichbar.
