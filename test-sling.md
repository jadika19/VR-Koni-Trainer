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
   (Normalen-Farben, regenbogenbunt) direkt über der Koni rendern. Damit vergleichst du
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
4. **Erwartetes Bild:** eine regenbogenbunte, flache Bogen-Form (Normalen-Farben), die exakt
   auf der Drahtschlinge des Meshes liegen sollte.
5. Vergleichen (am besten Scene View, orthographisch von vorn auf die Schlingenebene):
   - **Breite**: Deckt der Bogen die volle Öffnungsbreite der Drahtschlinge ab?
   - **Höhe**: Endet der Bogen am Scheitelpunkt des Drahts?
   - **Basislinie/Kasten**: Sitzt die Unterkante dort, wo die Schlinge in den Schaft übergeht?
   - **Dicke**: Von der Seite prüfen — das Overlay sollte etwa drahtdick sein (~1 mm bei
     `extrusionHeight` 0.0005).
6. Ergebnis pro Schlinge notieren (passt / zu breit / zu hoch / …).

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

1. `Debug Enabled` ☑ am `SDFDebugger` der **Szenen-Instanz**? (Nicht am Prefab-Asset.)
2. `Debug Drawer`-Feld zugewiesen? Ohne Referenz deaktiviert sich der `SDFDebugger` in `Awake`.
3. Schlinge nah genug an der Koni (< 3,5 cm)? Sicht auf die Koni-Region (Proxy-Mesh) frei?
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

**Nicht geändert:** die `slingParams`-Werte selbst. Es werden weiterhin exakt die Werte der
jeweiligen Instanz verwendet (Prefab-Default + Szenen-Override). Ob diese Werte pro Schlinge
korrekt sind, ist **offen** — genau das ist Gegenstand dieses Tests.
