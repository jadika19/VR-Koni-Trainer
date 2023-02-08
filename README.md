# Vr Koni Trainer

Unsere Vision ist es, einen qualitativ hochwertigen, günstigen, Ressourcen schonenden und einfach zu handhabenden Simulator zum Training der grundlegenden diagnostischen und operativen Fertigkeiten einer [Dysplasie](https://de.wikipedia.org/wiki/Dysplasie)-Sprechstunde zu entwickeln. Das Projekt wurde von Anne Cathrine Quenzer und Matthias Kiesel von der Universitätsfrauenklinik in Würzburg initiiert.

**Für angehende Gynäkolog:innen, die eine [Konisation](https://www.konisation.at/) üben möchten, ist VR-Koni-Trainer eine virtuelle Trainingsmöglichkeit mit Gamification.**

Aktuell schauen angehende Fachärzt:innen bei der OP mehrfach zu und dann führen sie die OP an der Patientin unter Aufsicht durch. Sowohl das Zusehen als auch die Aufsicht sind jedoch nur eingeschränkt möglich, da das Sichtfenster einfach sehr begrenzt ist. Die Konisation ist eine an sich einfache Operation. Mögliche Risiken sind jedoch erheblich (Unfruchtbarkeit, Verletzungen am Darm, ...).

## Anforderungen

Einen guten Überblick gibt das initial erstellte [Konzept](ux/Konzept_KoniTrainerVR.pdf)
In der Simulation streben wir eine Tiefe des Konus (also des mittels elektrischer Schlinge entfernten Gewebes) von 8-10mm an. Hierfür gibt es wissenschaftliche Daten, dass dies eine gute Tiefe ist, auch für Frauen mit noch bestehendem Kinderwunsch.
Die Schlinge im [Video zur OP](https://www.youtube-nocookie.com/embed/8xSp0QuC7XU?start=128) wird insgesamt zu langsam durch das Gewebe des Muttermundes geführt. Das dürfen wir in der Simulation so nicht akzeptieren. Hintergrund ist, dass der elektrische Strom bei zu langem Kontakt zum Gewebe dieses sehr verändert, sodass die Gewebeuntersuchung in der Pathologie dann erschwert wird.

Die Tiefe des Konus sollte auf jeden Fall angezeigt werden, nachdem man die OP durchgeführt hat (dazu weiter unten mehr).

Das Training soll mehrfach durchgeführt werden können und mit Gamification und Scores soll die UX gesteigert werden.

Game-over-Kriterien:

- Berührung der aktivierten (also unter Strom stehenden) Schlinge mit Speculum oder Vagina.
- Aktivierte Schlinge verbleibt länger als 8 Sekunden im Gewebe des Muttermundes (so wollen wir vermeiden, dass die Teilnehmenden die Schlinge zu langsam führen und damit das o.g. Problem entsteht).
- Aktivierte Schlinge wird deaktiviert, solange sie sich noch im Gewebe des Muttermundes befindet.
  (Die Schlinge wird aktiviert, indem man einen gelben Knopf an Haltegriff der Schlinge drückt und gedrückt hält, lässt man diesen los, wird der Stromfluss unterbrochen. Dies könnte man mit einem der Knöpfe am Joystick/Controller der VR-Brille imitieren).
- Öffnung des Gebärmutterhalskanals befindet sich nicht im entfernten Konus. Das heißt, dass die Öffnung des Gebärmutterhalskanals (das "Loch" in der Mitte des Plastikmodells, welches ich gestern beim Zoom-Meeting gezeigt hatte) immer mit entfern werden muss.

Es wäre wünschenswert, wenn der Grund für Game over direkt in das Blickfeld eingeblendet werden könnte, damit die teilnehmende Person auch gleich weiß, wieso Game over ist.

Zudem wäre es gut, wenn nach erfolgter OP die Ergebnisse eingeblendet werden und diese auch gespeichert und später angesehen werden können. So könnte man seinen eigenen Lernerfolg visualisieren.
Angezeigt werden sollten:

- Maximale Tiefe des Konus. Hier wäre es wünschenswert, wenn die maximale Tiefe auf Höhe des Eingangs des Gebärmutterhalskanals angezeigt werden könnte.
- Volumen des Konus z.B. Kubikzentimeter o.ä..
- Falls dies erfasst bzw. dargestellt werden kann, eine 3D-Darstellung, also ein 3D-Bild des entfernten Konus.
- Die Tatsache, ob das weiße Areal komplett entfernt wurde oder nicht. Wie gestern kurz besprochen, sollte der Muttermund einen weißen "Klecks" um die Öffnung des Eingangs des Gebärmutterhalskanals herum aufweisen. In der Realität entspricht dieses weiße Areal den Krebsvorstufen, die es komplett zu entfernen gilt.

## Getting started

Lesen Sie die vorbereiteten Dokumente im Ordner projectManagement aufmerksam durch. Zur Einarbeitung in die wesentlichen Werkzeuge: [Training.md](projectManagement/training.md).

## Verzeichnisstruktur

- projectManagement: Alles, was für die Selbstorganisation des Teams relevant ist, insb. Regeln zur Nutzung von gitlab etc.
- learning: Vereinfachte Projekte zum Lernen/Ausprobieren.
- src: Code der Anwendung.
- ux: Persona, Moodboard, Blender-Modelle
