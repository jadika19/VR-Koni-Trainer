# Gitlab-Nutzung

- Board aktuell halten
- In das Verzeichnis mit dem eigentlichen Programmcode (src) nur mit PRs pushen, einfache Doc-Änderungen,
  die Präsentationen, Zeitpläne etc. können direkt auf dem Master gepushed werden (bitte auch hier
  die Commit-Kommentare beachten)
- Sprache
  - gitlab-Kommentare, Programmcode komplett in Englisch
  - Issues, Kommentare in Deutsch oder Englisch

## Workflow

1. Issue nehmen und nach _doing_ verschieben

- Fortschritt über Tasks dokumentieren
- Aufwand über spent tracken, vgl. [time tracking](https://docs.gitlab.com/ee/user/project/time_tracking.html)

2. Branch erstellen
3. Feature mit Tests implementieren und dabei nach jeder Implementationseinheit pushen
4. Code aufräumen, Code inspection etc.
5. Master in die eigene Branch mergen
   - Hierfür einfach `git merge master` auf dem entsprechenden Branch ausführen
   - andernfalls wie beschrieben auch in der GitLab Webanwendung möglich
6. Issue nach _needs review_ schieben
7. Code-Review mit einer anderen Person durchführen -- dies ist eher ein Pair-Programming und eine
   Vorstufe zum Merge-Request
8. Merge-Request stellen (Template benutzen und _Draft:_ in den Titel schreiben)
9. Merge wird im ersten Sprint von eine:r Dozent:in geprüft nochmal überprüft und sobald alles in Ordnung ist gemerged (später merge durch Architekt:innen des Teams)
   - Falls etwas auffällt, wird dies am Code oder in einem Kommentar in der Merge Request vermekt
10. Nach erfolgreichem Merge-Request Issue nach _Sprint Review_ schieben -- nur die dort
    aufgelisteten Issues werden im Sprint Review gezeigt

## Naming

- Datei- und Verzeichnisnamen in Englisch und nur die Zeichen [a-zAZ0-9_-]
- Commit-Kommentar -- vgl. https://chris.beams.io/posts/git-commit/
  - Struktur [feat/fix/docs/style/refactor/learn/orga/test]{ #issue}: Summary
  - Beispiele
    - feat #7: Add search endpoint to server
    - docs: Fix naming in main readme
- Branches
  - Struktur: feat/fix/docs/style/refactor/learn/orga/test / #issue Titel
  - Beispiele
    - _feat/#49-add_new_endpoints_to_fastAPI_
    - _feat/#649-ldap_integration_
- Merge-Request
  - Struktur [feat/fix/docs/style/refactor/learn/orga/test] #Issue: Titel
  - Beispiele
    - _feat #49: Add new endpoints to FastAPI_
    - _feat #649: LDAP integration_

Sobald die Issue-Nummer mitgeführt wird, erscheint sie als Kommentar in dem jeweiligen Issue, d.h. im Issue kann man die Commits und Aktivitäten sehen.

## Hilfreiche Links

- https://docs.gitlab.com/ee/development/code_review.html
- https://www.gitkraken.com/blog/code-review
- https://blog.codacy.com/how-to-code-review-in-a-pull-request/
- https://www.pullrequest.com/blog/11-ways-to-create-pull-requests-that-are-easy-to-review/
