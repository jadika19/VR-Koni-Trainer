# SDF-Debug-Fix: Geänderte Dateien

Diese fünf Dateien enthalten alle Änderungen, um die SDF-Debug-Ansicht der Drahtschlingen
zum Laufen zu bringen. Zielpfade im Projekt:

| Datei hier | Zielpfad |
|---|---|
| `RayMarcher.shader` | `Assets/VR_Koni/SDF/Raymarching/Shader/` |
| `SDFGenerator.compute` | `Assets/VR_Koni/SDF/Raymarching/Shader/` |
| `SDFDebugDrawer.cs` | `Assets/VR_Koni/SDF/Raymarching/Scripts/` |
| `SDFDebugger.cs` | `Assets/VR_Koni/SDF/Raymarching/Scripts/` |
| `RayMarchHelper.cs` | `Assets/VR_Koni/SDF/Raymarching/Scripts/` |

## Was welche Änderung macht

### `RayMarcher.shader` (die entscheidenden Fixes)
1. **Plattform-Guards entfernt** (`#if SHADER_API_D3D11`): Der Debug-Block wurde nur für
   Direct3D 11 kompiliert — der Editor rendert aber mit Vulkan (Windows) bzw. Metal (Mac),
   dort existierte der Code schlicht nicht. Das war die Hauptursache. `#pragma target 4.5`
   sichert ausreichend ab (alle Ziel-APIs können StructuredBuffer im Fragment-Shader).
2. **`_SDFDebugActive` als globale Uniform** statt Material-Property `_DebugEnabled`:
   erreicht den Shader unabhängig von Material-Instanzen und SRP-Batcher.
3. **Debug-Farbe leuchtend grün** statt roher Normale (`float4(N,1)` war aus den meisten
   Blickwinkeln schwarz geclampt = unsichtbar).
4. **Marsch-Intervall bei aktivem Debug auf volle 3 m erweitert**: sonst rendert der
   Raymarcher nur innerhalb der 3,5-cm-Bounding-Spheres um die Koni — Schlingen auf dem
   Tisch wären unsichtbar. Kostet nur bei aktivem Debug Leistung.

### `SDFDebugDrawer.cs`
1. `Awake` initialisiert sich immer (vorher Race: nur wenn schon ein Abonnent wartete).
2. **Alle 7 GPU-Buffer werden immer erzeugt und global gebunden** (`Shader.SetGlobalBuffer`);
   leere Typen bekommen 1-Element-Dummies — ungebundene Buffer lassen auf Metal/Vulkan den
   ganzen Draw-Call sterben (Koni verschwindet).
3. `OnDisable`/`OnDestroy` setzen das Debug-Flag zurück → kein hängender Zustand nach
   Skript-Neukompilierung; in Builds ist das Flag standardmäßig 0 (Debug tot).
4. `debugSlingParamsBuffer` wird jetzt freigegeben (war ein GPU-Speicherleck).
5. Log „Debug-Rendering AN" bei jeder (De-)Registrierung.

### `SDFDebugger.cs`
1. `UpdateShape` registriert die Form auch bei der **Erst**-Zuweisung — die normale
   Reihenfolge beim Szenenladen; vorher wurde nur re-registriert → nie angezeigt.
2. `OnEnable` prüft `isRegistered` → keine Duplikat-Registrierungen mehr (wuchsen vorher
   unbegrenzt und waren nicht mehr entfernbar).
3. Warnungen, wenn Registrierung nicht möglich ist (fehlende Drawer-Referenz/Shape).
4. Gedrosseltes Positions-Log (alle ~5 s) inkl. Abstand zur Koni — nur im Editor, nur im
   Play-Modus und nur solange `Debug Enabled` aktiv ist.

### `RayMarchHelper.cs`
Nur Diagnose: Referenz-Validierung in `Start` (Material/object1/object2) und gedrosseltes
Log (Koni-Position, Kamera-Abstand mit Warnung > 3 m) — nur im Editor und nur bei aktivem
Debug-Rendering.

### `SDFGenerator.compute`
Nur Hygiene: `shapeDist` initialisiert → behebt die beiden „potentially uninitialized
variable"-Warnungen beim Vulkan-Import. Kein Verhaltensunterschied.

## Bedienung der Debug-Ansicht

Play-Modus starten → in der Hierarchie das Kind **`ElectroSnareSDF`** einer Schlinge
auswählen → am `SDFDebugger` **`Debug Enabled`** ☑ setzen (geht live während des Spiels).
Die grüne Fläche erscheint sofort an der Schlinge (auch auf dem Tisch) und folgt ihr beim
Greifen. Mehrere Schlingen gleichzeitig sind möglich; zum Prüfen ist eine nach der anderen
übersichtlicher. Beim Stoppen des Play-Modus ist alles automatisch zurückgesetzt.

Die grüne Fläche ist die **gefüllte Schneidfläche** der Schlinge (Halb-Ellipse + Sockel,
1 mm dünn): frontal eine gefüllte Fläche, von der Seite eine dünne Linie. Ihr **Rand** muss
auf dem Draht liegen.

## SDF-Parameter tunen (`SDFSling → Sling Params`, Werte in Metern)

Geometrie der SDF:

- **Breite** der Öffnung = `2 × radius × xScale`
- **Höhe** der Öffnung = `radius + 2 × boxHeight` (Bogenhöhe `radius` + Sockel unter der Basislinie)
- **Dicke** = `2 × extrusionHeight` (Drahtstärke, i. d. R. 0.0005 lassen)

Vorgehen: Im **Edit-Modus** an der Szenen-Instanz die Werte ändern — das Overlay
aktualisiert sich sofort (`OnValidate`). Im Play-Modus getunte Werte gehen beim Stoppen
verloren! Nach einer Änderung, die auch die Schnitterkennung betreffen soll, den Play-Modus
neu starten (die Abtastpunkte werden nur in `Awake` gebacken).

Rechnerische Startwerte je Schlinge (Prefab-Name = Soll-Breite × Soll-Höhe in mm),
visuell verifizieren und feinjustieren:

| Schlinge | Soll B×H | radius | xScale | boxHeight |
|---|---|---|---|---|
| Snare_10w10h | 10×10 mm | 0.00625 | 0.8 | 0.0019 |
| Snare_15w12h | 15×12 mm | 0.009375 | 0.8 | 0.0013 |
| Snare_15w15h | 15×15 mm | 0.009375 | 0.8 | 0.0028 |
| Snare_20w15h | 20×15 mm | 0.01225 | 0.8 | 0.0019 |
| Snare_25w8h  | 25×8 mm  | 0.008   | 1.56 | 0.0 |

Wichtig: Verifizierte Werte per Rechtsklick auf das `Sling Params`-Feld → **„Apply to
Prefab"** ins Prefab übernehmen (nicht „Apply All" — das würde auch die Tischposition
applyen) und übrig gebliebene Szenen-Overrides für `slingParams` per Revert entfernen.
Aktuell haben alle 5 Prefabs identische (falsche) Default-Werte; individuell sind nur
unvollständige Szenen-Overrides in `VR_OperationRoom`. Ein korrigierter Parametersatz wirkt
automatisch auf Debug-Ansicht, Schnitttiefe **und** Volumenberechnung — alle drei nutzen
dieselben `SlingParams`.

## Konsolen-Ausgaben

Alle Diagnose-Logs sind `#if UNITY_EDITOR`-gekapselt und erscheinen nur, solange mindestens
eine Schlinge `Debug Enabled` hat — im normalen Betrieb und in Builds ist die Konsole still.
