# Testanleitung: SDF-Passgenauigkeit der Drahtschlingen

Diese Anleitung beschreibt, wie du prüfst, ob die SDF-Parameter (`slingParams`) der fünf
Drahtschlingen zur sichtbaren Schlingen-Geometrie passen, und wie du Abweichungen korrigierst.

## Hintergrund: Wozu die Sling-SDF dient

Die SDF der Schlinge wird an zwei Stellen verwendet:

1. **Schnitterkennung / Tiefenmessung** — `SDFSling.SampleDepth()` tastet die obere
   Ellipsenhälfte der Schlinge mit `numEllipsePoints` Punkten ab und misst per Ray Marching
   den Abstand zur Koni-Oberfläche. Daraus entstehen `_isInside`, `_currentDepth` und die
   aufgezeichneten `SurgeryFrames`, die der `SDFTextureGenerator` in die Schnitt-Textur bäckt.
2. **Debug-Ansicht** — der `RayMarcher.shader` kann dieselbe SDF-Form als farbiges Overlay
   (**leuchtend grün**) direkt über der Koni rendern. Damit vergleichst du
   visuell, ob die SDF-Hülle mit der Drahtschlinge des 3D-Modells deckungsgleich ist.

**Stimmen die Parameter nicht, schneidet die Simulation mit einer falschen Schlingenform** —
die Debug-Ansicht ist also das Werkzeug, um genau das zu verifizieren.

## Bedeutung der Parameter (`SDFSling` → `slingParams`)

Die SDF-Form ist eine **obere Halb-Ellipse** plus ein **flacher Kasten** darunter,
beides in Z-Richtung extrudiert (Drahtdicke). Alle Werte in **Metern**:

| Parameter | Bedeutung | Geometrie |
|---|---|---|
| `radius` | Halbachse der Ellipse in Y (Bogenhöhe über der Basislinie) | Höhe des Bogens |
| `xScale` | Verhältnis X- zu Y-Halbachse | Halbachse X = `radius · xScale` |
| `boxHeight` | halbe Tiefe des Kastens unter der Basislinie | Kasten reicht von y=0 bis y=−2·`boxHeight` |
| `extrusionHeight` | halbe Dicke in Z | Gesamtdicke = 2·`extrusionHeight` |

Daraus ergeben sich die Außenmaße der SDF:

- **Breite** = 2 · `radius` · `xScale`
- **Höhe** = `radius` + 2 · `boxHeight`
- **Dicke** = 2 · `extrusionHeight`

## Voraussetzungen

- **Windows-Editor (D3D11)**: funktionierte schon immer shaderseitig; entscheidend waren die
  Fixes an der Registrierungskette (siehe unten). **Mac-Editor (Metal)**: funktioniert erst
  seit dem Shader-Fix vom Juli 2026. In Quest-Builds (Android/Vulkan) ist die Debug-Ansicht
  bewusst deaktiviert.
- Szene **`VR_OperationRoom`** öffnen. Der globale `SDFDebugDrawer` liegt in dieser Szene
  und hält die Referenz auf `RayMarcherMat`.
- **Wichtig:** Immer an den **Szenen-Instanzen** der Schlingen testen, nie im
  Prefab-Isolationsmodus. Die `debugDrawer`-Referenz des `SDFDebugger` zeigt auf ein
  Szenen-Objekt und ist in den Prefab-Assets leer — im Prefab-Modus deaktiviert sich die
  Komponente selbst.
- Die Debug-Ansicht funktioniert im **Edit-Modus und im Play-Modus** (`ExecuteInEditMode`).

## Editor-Grundlagen: Schlinge zur Koni bewegen (Windows, 3-Tasten-Maus)

Die Koni (Zervix-Modell) findest du in der Hierarchie unter **`SnapPositionKoni → Dounut`**.
Dorthin muss die Schlinge für den Test (näher als 3,5 cm).

### Scene-View-Navigation

| Aktion | Bedienung |
|---|---|
| Auf Objekt zoomen (wichtigster Griff!) | Objekt in Hierarchie anklicken, Maus über die Scene View, **F** drücken (oder Doppelklick in der Hierarchie) |
| Umkreisen (Orbit) | **Alt + linke Maustaste** ziehen |
| Verschieben (Pan) | **mittlere Maustaste** (Mausrad drücken) ziehen |
| Zoomen | **Mausrad** drehen |
| Front-/Seitenansicht | Achsen-Gizmo **oben rechts** in der Scene View: auf einen Achsenkegel klicken (z. B. Z = Frontansicht); Klick auf den Würfel in der Mitte schaltet **Iso ↔ Persp** um |

Alles an der Koni ist millimeterklein — nach dem Auswählen immer erst **F** drücken, sonst
sieht man nichts. Wird der Zoom nahe am Objekt „zäh", hilft erneutes F.

### Schlinge bewegen

1. **Das Wurzel-Objekt auswählen** (z. B. `Snare_15w15h`), **nicht** das Kind
   `ElectroSnareSDF` — dann bewegen sich Mesh und SDF-Overlay gemeinsam (das Overlay folgt
   dem Kind automatisch mit).
2. **W** drücken → Move-Tool. Am Objekt erscheinen drei farbige Pfeile:
   - **Pfeil ziehen** = Bewegung nur entlang dieser Achse (rot=X, grün=Y, blau=Z)
   - **farbiges Quadrat** zwischen zwei Pfeilen ziehen = Bewegung in dieser Ebene
   - das weiße Zentrum besser meiden (freies Ziehen in Bildschirmebene, schwer kontrollierbar)
3. **E** = Rotieren (farbige Kreise = je eine Achse), **R** = Skalieren (nicht verwenden!).
4. Oben links in der Toolbar ggf. **Local/Global** umschalten — „Local" richtet die Pfeile
   an der Schlinge aus, praktisch um sie „geradeaus" auf die Koni zuzuschieben.

**Abkürzung — per Klick zur Koni (empfohlen):** Es gibt zwei gleichwertige Wege
(beide erscheinen erst, nachdem Unity die Skripte kompiliert hat):

- **Am Skript:** Das Kind `ElectroSnareSDF` auswählen → im Inspector **Rechtsklick auf die
  Titelzeile der `SDFSling`-Komponente** (oder das ⋮-Symbol rechts oben in der Komponente)
  → **„Debug: Schlinge zur Koni bewegen"**.
- **In der Menüleiste:** Schlingen-Wurzel (z. B. `Snare_15w15h`) in der Hierarchie
  auswählen, dann ganz oben in der **Hauptmenüleiste** (neben File/Edit/Assets/…) das Menü
  **VR_Koni → SDF-Debug → Schlinge zur Koni bewegen**.

Beides verschiebt die ganze Schlinge so, dass ihre Schlingenöffnung **knapp über der
Koni-Kuppel** schwebt und leicht eintaucht — das grüne Overlay ist sofort sichtbar (sofern
`Debug Enabled` ☑) und die Koni bleibt neben dem Instrument erkennbar. Rückgängig mit **Strg+Z**.
Danach mit dem Move-Tool (W) millimeterweise ziehen, um verschiedene Eintauchtiefen zu prüfen.

**Manueller Ablauf:**

1. `Dounut` in der Hierarchie anklicken → **F** (Kamera springt zur Koni).
2. Jetzt in der Hierarchie die Schlinge (z. B. `Snare_15w15h`) anklicken — die Kamera
   bleibt bei der Koni stehen, aber das Move-Gizmo erscheint an der (weit entfernten)
   Schlinge. Einfacher: Schlinge anklicken → **F** → grob per Pfeil in Richtung Koni
   ziehen → wieder `Dounut` → F → Feinjustage.
3. Alternativ numerisch: `Dounut` auswählen, im Inspector die **Transform-Position ablesen**
   (Achtung: Weltposition siehst du unten in der Statusleiste bzw. wenn kein Parent
   verschoben ist), dann bei der Schlingen-Wurzel ähnliche Werte eintragen und von dort
   feinjustieren. Grobe Nähe reicht — das Overlay erscheint, sobald die Schlinge im
   3,5-cm-Radius ist.
4. Für den Deckungsvergleich: Frontansicht über das Achsen-Gizmo + **Iso**-Modus — so
   siehst du Overlay und Draht unverzerrt übereinander.

### Bewegungen wieder loswerden

- **Edit-Modus:** Jede Bewegung mit **Strg+Z** rückgängig machen. Beim Speichern der Szene
  aufpassen: verschobene Schlingen nicht mit einchecken (im Overrides-Dropdown der Instanz
  die `Position`-Einträge per **Revert** zurücksetzen, oder git diff der `.unity` prüfen).
- **Play-Modus:** Alle Bewegungen werden beim Stoppen automatisch verworfen — gefahrlos zum
  Ausprobieren. Aber: beim Stoppen sind auch Parameteränderungen weg, und die Spiellogik
  (GameManager, Sounds) läuft mit. Für den reinen Sichtvergleich ist der **Edit-Modus**
  meist angenehmer.

## Test pro Schlinge (für alle 5 wiederholen)

1. In der Hierarchie die Schlingen-Instanz aufklappen und das **Kind-Objekt
   `ElectroSnareSDF`** auswählen — die Komponenten `SDFSling` und `SDFDebugger` sitzen
   **nicht auf der Wurzel**, sondern auf diesem Kind direkt darunter
   (z. B. `Snare_15w15h → ElectroSnareSDF`). Die 6 Instanzen in der Szene heißen
   `Schlinge_VR`, `Snare_10w10h`, `Snare_15w15h`, `Snare_15w12h`, `Snare_20w15h`,
   `Snare_25w8h`.

   > 💡 Am schnellsten: oben im Hierarchie-Suchfeld `ElectroSnareSDF` eintippen — das
   > listet genau diese Kind-Objekte aller Schlingen auf.
2. In der Komponente **SDFDebugger** (auf `ElectroSnareSDF`) prüfen/setzen:
   - `Debug Drawer` muss zugewiesen sein (Szenen-Override; bei den vorhandenen Instanzen bereits gesetzt).
   - **`Debug Enabled` ☑ aktivieren.** (Stand heute nur bei `Snare_25w8h` und `Snare_20w15h` an.)
   - Optional `Show AABB` ☑ — zeichnet die Bounding-Box als grünes Gizmo (nur Scene View).
3. Die Schlinge **nah vor die Koni bewegen**. Der Raymarcher rendert nur innerhalb der
   Bounding-Spheres (Radius **3,5 cm** um die beiden Koni-Positionen) und nur dort, wo das
   Proxy-Mesh des Raymarchers den Bildschirm bedeckt. Eine Schlinge weit weg von der Koni
   zeigt **kein** oder ein abgeschnittenes Overlay — das ist kein Fehler.
4. **Erwartetes Bild:** eine **leuchtend grüne**, flache Bogen-Form, die exakt auf der
   Drahtschlinge des Meshes liegen sollte. (Bis Juli 2026 wurde die rohe Normale als Farbe
   gerendert — das war aus vielen Blickwinkeln fast schwarz und damit unsichtbar; nicht mit
   der ebenfalls grünen, halbtransparenten **AABB-Gizmo-Box** verwechseln, die nur in der
   Scene View erscheint.)
5. Vergleichen (am besten Scene View, orthographisch von vorn auf die Schlingenebene):
   - **Breite**: Deckt der Bogen die volle Öffnungsbreite der Drahtschlinge ab?
   - **Höhe**: Endet der Bogen am Scheitelpunkt des Drahts?
   - **Basislinie/Kasten**: Sitzt die Unterkante dort, wo die Schlinge in den Schaft übergeht?
   - **Dicke**: Von der Seite prüfen — das Overlay sollte etwa drahtdick sein (~1 mm bei
     `extrusionHeight` 0.0005).
6. Ergebnis pro Schlinge notieren (passt / zu breit / zu hoch / …).

### Variante: Test im Play-Modus mit VR-Headset (empfohlen für den Realitätscheck)

Das Overlay funktioniert auch im laufenden Spiel — du kannst die Schlinge also **wirklich
greifen** und zur Koni führen, statt sie im Editor zu verschieben:

1. `Debug Enabled` ☑ setzen — **Achtung beim Start über die Bootstrap-Szene:** Die
   OP-Szene wird zur Laufzeit von der Festplatte nachgeladen, ungespeicherte Häkchen kommen
   nicht an. Zwei Wege:
   - **Vorher:** in `VR_OperationRoom` setzen und die Szene **speichern (Strg+S)**, dann
     `Bootstrap` starten. (Häkchen nach dem Test wieder entfernen + speichern.)
   - **Live (empfohlen):** `Bootstrap` starten, im Spiel ins OP-Zimmer navigieren; die
     nachgeladene Szene erscheint in der Hierarchie als eigener Abschnitt → dort
     `ElectroSnareSDF` suchen und das Häkchen **während des Play-Modus** setzen. Wirkt
     sofort, und beim Stoppen ist automatisch alles zurückgesetzt.
2. Play drücken (mit Headset über Quest Link o. ä. — Editor rendert über D3D11, das Overlay
   erscheint auch im Headset, da es Teil des normalen Shaders ist).
3. Schlinge greifen und vor die Koni halten — das grüne Overlay folgt der Schlinge
   **jeden Frame** (`SDFDebugger.Update()` aktualisiert die GPU-Buffer laufend) und du
   siehst direkt, ob die SDF-Hülle beim echten Führen auf dem Draht liegt.

Hinweise:

- Die **grüne AABB-Box** (`Show AABB`) ist ein Editor-Gizmo — sie erscheint nur in der
  Scene View (bzw. Game View mit aktiviertem Gizmos-Button), **nie im Headset**. Die
  Prüf-Markierung im Headset ist das leuchtend grüne Shader-Overlay.
- Im **Standalone-Quest-Build (APK)** ist das Debug-Rendering bewusst wegkompiliert
  (Shader-Guard nur D3D11/Metal) — der Test funktioniert nur im Editor-Play-Modus.
- Parameteränderungen während des Play-Modus gehen beim Stoppen verloren (siehe oben) —
  im Play-Modus nur **beobachten**, Werte im Edit-Modus eintragen.

### Funktionaler Gegencheck (Play-Modus, optional)

Im Play-Modus die Schlinge in die Koni eintauchen und in der `SDFSling`-Komponente unter
**Recording Status** beobachten: `_isInside` muss genau dann `true` werden, wenn der
Schlingen**bogen** (nicht der Schaft) die Koni-Oberfläche durchdringt; `_currentDepth`
wird dabei negativ. Zusätzlich hörbar/sichtbar: Kontakt-Sound und Rauchpartikel.

## Abweichungen korrigieren

### 1. Werte live tunen

Beim ausgewählten `ElectroSnareSDF`-Kind der Szenen-Instanz in `SDFSling → slingParams`
die Werte direkt im Inspector ändern — `OnValidate` aktualisiert das Debug-Overlay **sofort**, du siehst die Änderung live.

Faustregeln (Zielmaße der Schlinge in mm aus dem Prefab-Namen, z. B. 15w12h = 15 mm breit, 12 mm hoch):

- Breite anpassen → `radius · xScale` so wählen, dass 2·radius·xScale = Breite
- Höhe anpassen → `radius` + 2·`boxHeight` = Höhe; erst `radius` (Bogenform), dann `boxHeight` (Rest)
- Breiter als hoch (z. B. 25w8h) → `xScale` > 1 verwenden

Startwerte-Vorschläge (rechnerisch, visuell verifizieren!):

| Schlinge | Soll B×H (mm) | radius | xScale | boxHeight | extrusionHeight |
|---|---|---|---|---|---|
| Snare_10w10h | 10×10 | 0.00625 | 0.8 | 0.0019 | 0.0005 |
| Snare_15w12h | 15×12 | 0.009375 | 0.8 | 0.0013 | 0.0005 |
| Snare_15w15h | 15×15 | 0.009375 | 0.8 | 0.0028 | 0.0005 |
| Snare_20w15h | 20×15 | 0.01225 | 0.8 | 0.0019 | 0.0005 |
| Snare_25w8h | 25×8 | 0.008 | 1.56 | 0.0 | 0.0005 |

> ⚠️ **Achtung — zwei Stolperfallen:**
>
> 1. **`_bakedEllipsePoints` wird nur in `Awake()` berechnet.** Änderst du `slingParams` im
>    laufenden Play-Modus, stimmt zwar das Debug-Overlay sofort, aber die Tiefenmessung
>    (`SampleDepth`) rechnet noch mit den alten Abtastpunkten. Für den funktionalen
>    Gegencheck nach einer Parameteränderung den Play-Modus **neu starten**.
> 2. Der Play-Modus **verwirft** Inspector-Änderungen beim Beenden. Endgültige Werte im
>    Edit-Modus eintragen (oder im Play-Modus per Zahnrad → „Copy Component" sichern und
>    danach im Edit-Modus „Paste Component Values").

### 2. Werte dauerhaft übernehmen (Schritt für Schritt)

Verifizierte Werte gehören ins **Prefab**, nicht nur in die Szene. Pro Schlinge:

1. Sicherstellen, dass du im **Edit-Modus** bist (nicht Play) und die Szenen-Instanz
   ausgewählt hast.
2. In der `SDFSling`-Komponente **Rechtsklick auf das Feld `Sling Params`** →
   **„Apply to Prefab 'Snare_…'"**. Damit wandern genau diese vier Werte ins Prefab-Asset
   und der Szenen-Override verschwindet in einem Schritt.

   > ⚠️ **Nicht** „Overrides → Apply All" verwenden! Die Instanzen haben weitere Overrides
   > (Position auf dem Tisch, `debugDrawer`-Referenz, `debugEnabled`, …) — „Apply All" würde
   > z. B. die Tischposition ins Prefab schreiben. Immer nur das `slingParams`-Feld gezielt
   > applyen.
3. Kontrolle: Inspector-Kopfzeile → **Overrides**-Dropdown öffnen. Dort darf **kein**
   `slingParams`-Eintrag mehr auftauchen. Falls doch einer übrig ist (z. B. nur
   `slingParams.radius`): Rechtsklick auf das Feld → **Revert** (dann gilt der neue
   Prefab-Wert) — nicht einfach stehen lassen, sonst gewinnt weiterhin die Szene.
4. Gegenprobe: Das Prefab-Asset im Project-Fenster anklicken (nur anklicken, Inspector
   reicht) und prüfen, dass die neuen Werte drinstehen.
5. Speichern: `Ctrl+S` (Szene) — Unity speichert applyde Prefabs automatisch mit.
6. Committen: die geänderten `Assets/VR_Koni/ElectroSnare/Prefabs/Snare_*.prefab` und
   `Assets/VR_Koni/Scenes/VR_OperationRoom.unity`. **Nicht** committen: `RayMarcherMat.mat`,
   falls es nur wegen `_DebugEnabled` als geändert markiert ist.
7. Für `Schlinge_VR.prefab` (die ursprüngliche 20w15h-Variante?) genauso verfahren, falls
   sie weiter verwendet wird.

Hintergrund: Aktuell haben **alle 5 Prefabs identische Default-Werte** (radius 0.01225,
xScale 0.8, boxHeight 0.0019 — entspricht ca. der 20w15h-Schlinge). Individuell sind bisher
nur unvollständige, handjustierte **Szenen-Overrides** (teils nur radius/boxHeight). Nach
diesem Workflow sind Prefab und Szene konsistent und jede künftige Verwendung des Prefabs
bekommt automatisch die richtigen Werte.

### 3. Nach dem Test aufräumen

`Debug Enabled` an allen Schlingen wieder **deaktivieren** — sonst rendert das Overlay auch
im normalen Betrieb im Editor mit (im Quest-Build ist es shaderseitig aus, kostet aber im
Editor Raymarching-Schritte). Falls Unity das `RayMarcherMat`-Material als geändert markiert
(`_DebugEnabled`), diese Materialänderung nicht committen.

## Troubleshooting: „Ich sehe kein Overlay"

Checkliste in dieser Reihenfolge:

0. **Sind die Code-Fixes auf diesem Rechner vorhanden?** Auf dem Testrechner (z. B. dem
   Windows-System) muss der Branch mit den Juli-2026-Fixes ausgecheckt sein — ohne sie
   schlägt die Registrierung beim Szenenladen fehl (betraf auch Windows!) und die
   Debug-Farbe war fast schwarz. Schnellcheck: In `RayMarcher.shader` muss bei `MAT_DEBUG`
   „Bright green" stehen, nicht `float4(N, 1.0)`.
1. `Debug Enabled` ☑ am `SDFDebugger` der **Szenen-Instanz**? (Nicht am Prefab-Asset.)
   Im Play-Modus: am Objekt der **tatsächlich gegriffenen** Schlinge prüfen — in der
   Hierarchie während des Spiels `ElectroSnareSDF` suchen und das Häkchen live setzen.
2. `Debug Drawer`-Feld zugewiesen? Ohne Referenz deaktiviert sich der `SDFDebugger` in `Awake`.
3. Schlinge nah genug an der Koni (< 3,5 cm)? Sicht auf die Koni-Region frei?
   **Und: Kamera nah genug?** Der Raymarcher rendert nur bis **3 m Abstand** zur
   (Scene-)Kamera — aus der Raumübersicht ist die Koni grundsätzlich unsichtbar.
   `Dounut` auswählen und **F** drücken, dann stimmt der Abstand.
4. **Koni komplett verschwunden (auch ohne Schlinge in der Nähe)?** Dann hängt vermutlich
   `_DebugEnabled=1` mit toten GPU-Buffern im Material fest (passiert nach Skript-Neukompilierung;
   auf Metal/Mac stirbt dann der ganze Draw-Call). Abhilfe: Menü
   **VR_Koni → SDF-Debug → Debug-Overlay zurücksetzen (Material-Reset)** — danach `Debug
   Enabled` an der gewünschten Schlinge aus- und wieder anhaken. (Seit dem Fix setzt der
   `SDFDebugDrawer` das Flag bei Disable/Destroy selbst zurück; der Menüpunkt ist die
   manuelle Rettung für hängengebliebene Zustände.)
4. Grafik-API prüfen: Editor unter *Project Settings → Player → Graphics APIs* — Windows: D3D11,
   Mac: Metal. (Vulkan/GLES im Editor → Overlay bleibt aus.)
5. Nach Skript-/Shader-Änderungen: Domain Reload abwarten bzw. Szene neu laden — die
   ComputeBuffer werden bei `Awake/Start` des `SDFDebugDrawer` neu aufgebaut.
6. Konsole auf Warnungen `No debug shape found with ID` prüfen → Registrierung
   fehlgeschlagen, Szene neu laden.

## Deckt die SDF den relevanten Drahtteil ab? (Kein weiterer Code nötig)

Die Schlingen liegen alle fest auf dem Tisch; fürs Schneiden relevant ist nur der **vordere
Drahtbogen**. Genau der ist modelliert — und zwar überall mit **denselben Daten**:

```
SDFSling.slingParams  (eine Quelle pro Schlinge)
   ├─► RayMarcher.shader  → sdSling()          Debug-Overlay (dieser Test)
   ├─► SDFSling.SampleDepth()                  Schnitttiefe: tastet den oberen
   │      (nutzt radius + xScale)              Ellipsenbogen = vorderen Draht ab
   └─► SDFTextureGenerator → SDFGenerator.compute → sdSling()
          Schnittvolumen + 3D-Schnitt-Textur: schleift dieselbe Form
          entlang der aufgezeichneten Bewegung durch die Koni
```

Wichtig zum Verständnis: Die SDF ist nicht der Draht selbst, sondern die **gefüllte
Öffnungsfläche** der Schlinge (Halb-Ellipsen-Scheibe + Kastenstreifen, drahtdünn in Z) —
das ist korrekt so, denn beim Schneiden überstreicht die Öffnungsfläche das Gewebe.
Der Schaft/Griff ist bewusst **nicht** Teil der SDF und kann nicht „mitschneiden".

**Folgerung: Es sind keine weiteren Code-Anpassungen nötig.** `sdSling()` ist in
`RayMarcher.shader` und `SDFGenerator.compute` identisch implementiert, und alle drei
Verbraucher lesen dieselbe `SlingParams`-Struktur. Ein korrigierter Parametersatz wirkt
also automatisch auf Darstellung, Schnitttiefe **und** Volumenberechnung. Zwei Randnotizen:

- Die Tiefenmessung tastet nur den **Bogen** ab (`SampleUpperEllipseInX`), nicht den
  Kastenteil unter der Basislinie — konsistent mit „nur der vordere Draht zählt".
  `boxHeight` fließt dagegen ins **Schnittvolumen** ein; er sollte nur den kleinen Bereich
  bis zum Schaftansatz abdecken und nicht größer gewählt werden als nötig.
- Im Compute-Shader sind die Sphere-/Box-Zweige auskommentiert (toter Code) — für die
  Schlingen irrelevant.

## Was die Code-Fixes vom Juli 2026 bewirken

| Datei | Änderung | Wozu |
|---|---|---|
| `RayMarcher.shader` (2 Stellen) | `#if SHADER_API_D3D11` → zusätzlich `SHADER_API_METAL` | Debug-Overlay war nur für Direct3D 11 (Windows) kompiliert; jetzt auch im Mac-Editor sichtbar. Android/Vulkan bleibt bewusst aus, damit Quest-Builds nie auf ungebundene Debug-Buffer zugreifen. |
| `SDFDebugDrawer.cs` → `Awake()` | initialisiert sich immer, statt nur wenn schon ein Abonnent wartet | Vorher Henne-Ei-Race je nach Ladereihenfolge: Drawer wurde nie „initialized", Debugger warteten ewig → Debug-Ansicht blieb auch unter Windows zufällig leer. |
| `SDFDebugger.cs` → `UpdateShape()` | registriert die Form auch bei **Erst**-Zuweisung, nicht nur bei Re-Registrierung | Beim Szenenladen kommt die Shape von `SDFSling.Awake` erst *nach* der Debugger-Initialisierung an — vorher wurde sie dann nie beim Drawer angemeldet. |
| `SDFDebugDrawer.cs` → `CleanupDebugBuffers()` | gibt `debugSlingParamsBuffer` frei | Der Sling-Buffer wurde als einziger nie released → GPU-Speicherleck und GC-Warnungen bei jedem Neuaufbau. |
| `RayMarcher.shader` → `MAT_DEBUG`-Farbe | leuchtendes Grün statt roher Normale (`float4(N,1)`) | Negative Normalenkomponenten wurden schwarz geclampt — das Overlay war aus den meisten Blickwinkeln fast unsichtbar, obwohl es korrekt gerendert wurde. |
| `Editor/SlingDebugTools.cs` (neu) | Menü **VR_Koni → SDF-Debug → Schlinge zur Koni bewegen** | Positioniert die ausgewählte Schlinge per Klick an der Koni (Undo-fähig) — erspart das manuelle Millimeter-Geschiebe im Edit-Modus. |

**Nicht geändert:** die `slingParams`-Werte selbst. Es werden weiterhin exakt die Werte der
jeweiligen Instanz verwendet (Prefab-Default + Szenen-Override). Ob diese Werte pro Schlinge
korrekt sind, ist **offen** — genau das ist Gegenstand dieses Tests.
