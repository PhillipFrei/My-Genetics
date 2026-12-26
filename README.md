# MH Pawn Genetics

Eigenständiger Prototyp für RimWorld 1.7 mit Biotech und Harmony. In den Mod-Optionen aktivieren. Der aktive Genpool verteilt zusätzliche Endogene an neu generierte menschliche Pawns. Bestehende Spielstände vor Tests sichern. Den alten MH Random Pawn Genetics deaktivieren.

## Entwicklung

Mit .NET 10 über `dotnet run --project Tests` die Auswahl testen. Für den vollständigen Build `bash build.sh` auf dem Mac ausführen. RW verweist auf den Ordner mit Assembly-CSharp.dll und UnityStubs.dll, HARMONY auf den Ordner mit 0Harmony.dll. Standardpfade für Steam auf macOS sind voreingestellt. Nur den Ordner MH_Pawn_Genetics mit kompilierter DLL installieren.

Spielbibliotheken sind nicht enthalten. Ein Spieltest steht aus.

## Genpools

Unter Mod-Optionen → MH Pawn Genetics → Genpools einen Pool anlegen, benennen und Gene markieren. Fest markierte Gene werden separat mit ihrer jeweiligen Chance geprüft. Für garantierte Gene 100 % einstellen. Das Gewicht steuert die relative Ziehung im Zufallspool. Die Chance gilt nach der Ziehung. Fehlgeschlagene Ziehungen können durch andere Gene ersetzt werden.

Unter Regeln globale Verteilung einschalten und pro Regel den Pool auswählen. Die erste Regel übernimmt beim Update die bisherige Auswahl. Neue Regeln sind deaktiviert. Alle gesetzten Filter müssen passen. Reihenfolge von oben nach unten, feste Gene zuerst je Regel. Ersatz betrifft nur konkurrierende ursprüngliche Endogene. Er ist standardmäßig aus. Regeln mit Poolzuordnung vor dem Löschen des Pools ändern.

## Import und Export

Genpools → Import / Export. MH 59 fügt den ursprünglichen Pool als Kopie hinzu. JSON per Zwischenablage oder über Config/MH_Pawn_Genetics/*.json austauschen. Fehlende defNames bleiben gespeichert. Zum Anzeigen mit dem Mauszeiger über die Statuszeile fahren. Import aktiviert keine Regel. Der Export enthält nur den Pool.

Checks/TransferCheck.cs ist ein separater Test mit Mod- und Spielreferenzen. 

## Pawns und Historie

Im geladenen Spiel unter Mod-Optionen → MH Pawn Genetics → Pawns eine aktive Regel, alle aktiven Regeln oder über Gensuche und Einzelgen ein Endogen wählen. Die automatische Verteilung muss dafür nicht eingeschaltet sein. Einzelgene ersetzen keine Gene und haben keine metabolische Grenze. Der Textfilter durchsucht Name, Xenotyp, Fraktion und PawnKind. Filterwechsel hebt die Auswahl auf. Welt-Pawns bei Bedarf zuschalten.

Vorschau prüfen, dann anwenden. Die Vorschau würfelt einmal, Zurück verwirft den Entwurf. Auch Versuche ohne Treffer werden bei Bestätigung verbucht. Erneut anwenden erlaubt einen weiteren Versuch. Automatik und manuelle Regeln teilen sich die Kennung pro Pawn und Regel. Die Historie zeigt die letzten 1000 Versuche mit Spieltick, A/M, Regel und Genänderungen. Die Sperre bleibt auch für ältere Einträge erhalten. Frühere Versionen haben keine Historie. Vor allem bei Mod-Genen und Ersetzung erst an einer Spielstandkopie testen.

Checks/HistoryCheck.cs separat mit Mod- und Spielreferenzen ausführen.

## 0.4.1

Bei gleichzeitig aktivem mh.randompawngenetics pausiert die Automatik. Das Framework allein löst diese Sperre nicht aus. Feste Gene im selben Pool werden nach ihren Voraussetzungen sortiert. Der Zufallspool verwendet einen Summenbaum. Der Test mit 20.000 abgelehnten Kandidaten prüft die Auswahl ohne Zurücklegen.

Spieltest auf einer Kopie durchführen. Im Genpool MH 59 fehlende Einträge prüfen. Einen Pawn auswählen, Vorschau abbrechen und unveränderte Gene prüfen. Danach anwenden, speichern und neu laden. Dieselbe Regel ohne Wiederholung darf keine weitere Zuweisung auslösen. Auch mit deaktivierter Automatik muss die manuelle Auswahl funktionieren.

## 0.4.2 – AP 12.2

Vorhandene Gene werden als Endogene über RimWorld hinzugefügt. Der Mod liefert keine eigenen Gene, Xenotypdefinitionen oder Pawn-Komponenten. Das temporäre MH_RandomPawnGenes_3to5 und Gendefinitionen der Verteilungsmods sind gesperrt. Ebenso werden Gene mit deren Gene-Klassen, abgeleiteten Klassen oder Mod-Erweiterungen ausgeschlossen. Bei importierten Pools bleiben gesperrte Einträge sichtbar und können entfernt werden. Die Verteilungslogik prüft alle Zugriffswege. Konflikt-Ersatz verändert keine gesperrten Platzhalter. Bereits bestehende Pawns werden dabei nicht bereinigt.

Biotech und die Mods, die tatsächlich die zugewiesenen Gene bereitstellen, müssen installiert bleiben. Die distributoreigene Historie ist weiterhin eine GameComponent. Deren Migration und ein realer Deinstallationstest gehören zu den noch offenen Arbeitspaketen AP 12.1 und AP 12.5.

Tests/GenePolicyCheck.cs prüft die reine Filterlogik. Checks/GeneIndependenceCheck.cs prüft zusätzlich GeneDef-Objekte, importierte Pools und Assembly-Referenzen mit Spielreferenzen.

## 0.4.3 – AP 12.1

Die Historie wird nun als JSON-Text im XML-Feld `game/mhPawnGeneticsHistoryV1` des jeweiligen Spielstands gespeichert. Die eigene GameComponent wurde durch einen Laufzeitspeicher je Game-Instanz ersetzt. Die geprüfte RimWorld-1.7.5041-Methode Game.ExposeSmallComponents wird bei Save und Load benutzt. Beim Lesen wird ein vorhandener Historieneintrag aus 0.4.x vor dem normalen Komponenten-Ladevorgang aus dem bereits geladenen XML übernommen. Ausschließlich dieser Eintrag wird aus dem XML-DOM im Speicher entfernt.

Bei Fehlern im Historienformat bleiben die Daten als Text zur Wiederherstellung erhalten. Für den betroffenen Spielstand wird die Verteilung pausiert. Automatische Verteilung findet nicht während eines Scribe-Ladevorgangs statt.

### Update und Entfernung

Wenn Version 0.4.0–0.4.2 verwendet wurde, zuerst mit 0.4.3 laden und erneut speichern. Eine Spielstandkopie ist für den Deinstallationstest empfohlen. Danach muss kein Klassenverweis auf MHGenetics.GeneticHistory mehr im Spielstand stehen. Die Genes bleiben von ihren jeweiligen Ursprungsmods abhängig. RimWorld kann wegen des veränderten Mod-Sets weiterhin eine allgemeine Warnung anzeigen. Wird ohne diesen Mod gespeichert, kann die Historie entfallen. Sie wird beim Reinstallieren nicht aus dem alten verwendeten Spielstand rekonstruiert.

Tests/HistoryCodecCheck.cs prüft die reine Historienlogik. Checks/HistoryStorageCheck.cs prüft mit Spielreferenzen native Scribe-Schreibvorgänge, Lesen im LoadingVars-Modus, die Migration historischer Scribe-Listen und getrennte Spielstände. Der vollständige RimWorld-Ladevorgang einschließlich CrossRef- und PostLoadInit-Phasen sowie der tatsächliche Deinstallationstest müssen im Spiel geprüft werden (AP 12.5).

## 0.4.4 – AP 12.3

Unter Mod-Optionen → MH Pawn Genetics → Allgemein sind der Status von MH Random Pawn Genetics und Random Genetics Framework sowie eine manuelle Prüfung vorhandener Pawns verfügbar. Bei aktivem altem MH-Mod pausiert die Automatik. Random Genetics Framework darf unabhängig für andere Mods aktiv bleiben.

Beim Laden prüft der Mod das bereits im Speicher befindliche XML auf das alte Platzhaltergen MH_RandomPawnGenes_3to5 und Framework-Klassen in Endogen- und Xenogen-Listen. Das Ergebnis des Lesetests und mögliche Warnungen erscheinen in den Mod-Optionen und im Player.log. Keine automatische Entfernung oder Veränderung von Platzhaltern erfolgt. Pawns mit solchen noch vorhandenen Verteilungsgenen werden bei automatischer und manueller Verteilung übersprungen; dabei wird kein Historienversuch verbucht. Die Prüfung live erfasster Pawns umfasst die vom Vanilla-PawnsFinder gelieferten Karten-, Welt-, temporären und toten Pawns. Eine Liste von bis zu 12 betroffenen Pawns steht in der Ergebnisanzeige.

Der vollständige Game.LoadGame-Aufruf und jeder aktive Scribe-Vorgang blockieren die Automatik. Der GenerateGenes-Hook verlangt zusätzlich PawnGenerator.IsBeingGenerated. Wiederverwendete und bereits erzeugte Pawns werden nicht automatisch behandelt. Eine neue Regel oder manuelle Genverteilung kann weiterhin ausdrücklich angewendet werden.

### Wechsel

Den alten MH-Mod deaktivieren, die eigentlichen Gen-Mods beibehalten, den neuen MH Pawn Genetics aktivieren. Wenn im Spielstand noch alte Platzhalter-Referenzen festgestellt werden, eine unveränderte Sicherungskopie behalten und den Wechsel zunächst mit dem alten Mod und Framework prüfen. Das Framework selbst muss für diesen Mod nicht installiert sein. Bei normalen, bereits zugewiesenen Genen wird keine Migration oder Entfernung durchgeführt. Eine Warnung kann nicht garantieren, dass Vanilla fehlende Defs folgenlos lädt.

Tests/CompatibilityPolicyCheck.cs prüft die Auswahlbedingungen und den reinen XML-Lesetest. Checks/CompatibilityRuntimeCheck.cs prüft tatsächliche Gene-Objekte, den Lade-Guard und die API-Verfügbarkeit, optional auch lokale Spielstanddateien, lesend. Der vollständige Spieltest bleibt offen.


## 0.4.5 – AP 12.4

Mod-Optionen → MH Pawn Genetics → Allgemein → Deinstallation vorbereiten. Nach Bestätigung werden automatische und manuelle Verteilung gesperrt. Der Modus wird in den ModSettings gespeichert. Solange er aktiv ist, lassen sämtliche neu geschriebenen Spielstanddateien das MH-Historienfeld aus. Die bisherige Laufzeithistorie wird dadurch nicht gelöscht. Beim Aufheben bleibt die Automatik ausgeschaltet; zuvor gespeicherte Dateien werden nicht geändert. Die Historie des laufenden Spiels kann alternativ ausdrücklich zurückgesetzt werden; dies schaltet die Automatik ebenfalls aus.

1. Unveränderten Sicherungsstand behalten. Deinstallation vorbereiten.
2. Spiel selbst unter neuem Namen speichern.
3. Unter Allgemein → Gespeicherte Spielstanddatei prüfen die neue Datei auswählen. Die Prüfung ist lesend. Eigene MH-Klassenverweise und Historienfelder müssen beide null sein. Ein Eintrag in der normalen Modliste des Saves darf noch vorhanden sein. Hinweise auf alte Verteilermods sind unabhängig zu prüfen.
4. MH Pawn Genetics deaktivieren, neu starten und den neu gespeicherten Stand laden. Biotech und alle Mods, welche die verteilten Gene definieren, installiert lassen.

Die Prüfung bearbeitet keine Spielstanddateien, Pawns oder Gene. Sie gilt nur für die gewählte Dateiversion, nicht für das gesamte Ladeverhalten aller Mods. Nicht nach dem Speichern die alte Datei prüfen. Nach erneuter Speicherung erneut prüfen. Kein automatischer Save oder Mod-Deaktivierung; beides erfolgt bewusst durch den Spieler.

Tests/UninstallAuditCheck.cs prüft die reine XML-Leseprüfung einschließlich Abweisung von DTDs. Checks/UninstallRuntimeCheck.cs prüft native Scribe-Schreibvorgänge (normal, vorbereitet, aufgehoben, zurückgesetzt), LoadingVars ohne Historie, die Trennung von Spielinstanzen und das Schreiben des Modus in den Einstellungen. Der vollständige Ingame-Test des Neustarts ohne Mod bleibt AP 12.5.


## 0.4.6 – AP 12.6 (ein Mod mit später integriertem Genkatalog)

MH Pawn Genetics bleibt das einzige Paket. Der geplante eigene Genkatalog wird später über die Mod-Optionen für zukünftige Verteilungen ein- oder ausgeschaltet; bestehende eigene Gene und ihre Definitionen dürfen dadurch nicht verschwinden. Version 0.4.6 liefert noch keine eigenen Gene und noch keinen Katalogschalter.

### Definitionsregister

Nach Abschluss der Ladeereignisse ermittelt `OwnDefinitionCatalog` eigene Defs aus dem ContentPack und den RimWorld-Def-Datenbanken. Besitz wird anhand der tatsächlichen `Def.modContentPack`-Instanz festgestellt, nicht anhand eines Namenpräfixes. `DefinitionRegistry` indexiert den tatsächlichen vollqualifizierten Definitionstyp und stabilen defName. Jede neue, auch versteckte Begleitdefinition (GeneDef, AbilityDef, HediffDef, ThingDef, Jobs, weitere Def-Typen) erhält einen expliziten Eintrag im Manifest in Source/OwnDefinitionCatalog.cs. Die CleanupRoute bezeichnet die erforderliche Bereinigung (GeneTracker, AbilityTracker, HealthTracker, ThingOrPawn, JobOrActivity, WorldOrMapState, NonPersistent). NonPersistent erst nach Prüfung; die Route ist kein implementierter Handler. Unklassifizierte Definitionen werden gemeldet. Auch registrierte, aber nicht mehr vorhandene IDs bleiben für die Prüfung bekannt. Doppelte Deklarationen und ungültige Einträge werden abgewiesen.

Aktuell ist das Manifest leer, da das reine Verteilungssystem keine eigenen Spiel-Defs liefert. Die bisherigen Sperren für Gene der Verteilermods bleiben unverändert. Spätere Freigabe eigener katalogisierter Gene muss gezielt erfolgen; keine allgemeine Freigabe des Verteilermods oder seiner Laufzeitklassen.

Allgemein > Deinstallation zeigt Registerstatus und Anzahl eigener, unklassifizierter und deklarierter, aber abwesender Definitionen. Die bisherige lesende Dateiprüfung zählt zusätzlich exakte Treffer bekannter defNames in XML-Blattwerten und Attributen im game-Bereich; normales Modlisten-Metadatum ist weiterhin gesondert. Ein defName kann auch in einem anderen Kontext vorkommen, daher ist dies eine konservative Vorprüfung, keine vollständige Abhängigkeitsanalyse. Bei fehlendem Register wird kein sauberer Prüfstatus ausgegeben. Kein Spielstand wird bearbeitet. AP12.7 erweitert die kontextbezogene Analyse; AP12.8–12.11 betreffen Bereinigen, aktive Effekte, Menü und vollständigen Spieltest. Die bisherigen AP12.4-Funktionen zur Historie bleiben bestehen; AP12.5 ist noch nicht im laufenden Spiel abgenommen.

Tests/DefinitionRegistryCheck.cs prüft unveränderliches Register, typed IDs, Duplikate, explizite Routen, bekannte Alt-IDs, exakte XML-Treffer und fehlendes Register. Checks/DefinitionRegistryRuntimeCheck.cs prüft Besitz und Klassifikation mit echten RimWorld-Def-Typen ohne initialisierte Spielwelt. Checks/UninstallRuntimeCheck.cs prüft weiterhin native Scribe-Schreibvorgänge. Der tatsächliche Start des Registers und vollständige Spielablauf sind im Spiel zu testen.


## 0.4.7 – AP 12.7

Mod-Optionen > MH Pawn Genetics > Allgemein > Gespeicherte Spielstanddatei prüfen. Der Audit arbeitet weiterhin ausschließlich lesend auf der bewusst ausgewählten gespeicherten Dateiversion. Bekannte eigene Definitionen werden zusätzlich nach nativem XML-Kontext und erwartetem Definitionstyp klassifiziert: Endogene, Xenogene, Genpaket, Xenogerm, Schwangerschaft/Embryo, benutzerdefinierte Xenotyp- und Xenokeimvorlagen, andere GeneSets, Fähigkeiten, Hediffs, Dinge, PawnKinds, Jobs, Weltobjekte und Gegenstandsfilter. Erfasst werden auch Karten, lebende, tote und mothballed Welt-Pawns, Leichen samt enthaltenen Pawns, Weltobjekte, Quests und andere Spielstanddaten. Klassenverweise (einschließlich generischer Typ-Argumente im eigenen Namespace) bleiben separat erkennbar. Eigene Laufzeittypen müssen im Namespace MHGenetics bleiben, den das native Scribe nicht kürzt.

Nach Prüfung der tatsächlichen RimWorld-1.7-Schnittstellen für GetUniqueLoadID() werden bei bekannten serialisierten eigenen Objektdefinitionen (oder zugehörigem eigenem Klassentyp) die nativen Objektidentitäten für Gene, Ability, Hediff, Thing/PawnKind, Job und WorldObject ermittelt. Ein zweiter XML-Durchgang erkennt exakte Verweise auf diese IDs, auch vor ihrer Definition. Die Kategorie solcher Querverweise zeigt den Objekttyp des Ziels an, der Speicherort den Ort des Verweises. Keine Referenz wird automatisch entfernt. Ein Class-Attribut ist kein DefName-Feld. Treffer ohne eindeutig belegten nativen Kontext (einschließlich Drittmod-Spezialfelder, inkompatibler Typen, generischer Typ-Argumente) werden als unklar angezeigt. Auch die XML-Pfade dienen nur der Diagnose, nicht direkter XML-Manipulation.

Die Mod-Optionen zeigen Anzahl der Funde je Kategorie/Speicherort und unbekannte Treffer, sowie den Button "Alle erkannten Abhängigkeiten ansehen". Der Detaildialog enthält alle erkannten Gruppen, Zahl der Treffer, Typ, Ort, Beispielpfad und Suche. Der Report enthält nur bekannte exakte Referenzen. Kompakt kodierte Daten, unbekannte modfremde Serializer und ausgelagerte Dateien können zusätzliche Abhängigkeiten enthalten. Keine Entwarnung bei fehlendem Register; keine vollumfängliche Deinstallationsgarantie ohne Spieltest. Die vorhandene Historien-Vorbereitung bleibt unverändert. AP12.8 wird die sichere Bereinigung erst über native Spiel-APIs umsetzen.

Tests/SaveDependenciesCheck.cs deckt die bestätigten XML-Formen, unklare Treffer, Typabgleich, native ID-Verweise in beiden Reihenfolgen, generische Klassennamen, Leichen und unveränderte XML-Daten ab. Checks/SaveDependencyProbe.cs kann mit optionalen ausdrücklich als Test-Manifest eingesetzten Definitionen (vollständiger Typname:defName) vorhandene Spielstände rein lesend prüfen. Für 0.4.7 wurden zwei reale lokale Save-Dateien mit rund 21 MB und 90 MB exemplarisch geprüften Fremd- und Originalnamen als Test-Fixtures analysiert, ohne diese Definitionen im ausgelieferten Mod als eigene zu markieren. Die fremden Namen sind nicht Teil des produktiven Registers. Kompiliert gegen lokale 1.7-Assemblies; vollständiger Ingame-UI- und Deinstallationstest bleibt ausstehend.


## 0.4.8 – AP 12.8

Statische Genbereinigung im laufenden Spiel. Unter Mod-Optionen > MH Pawn Genetics > Allgemein zuerst eine unveränderte Spielstandsicherung behalten und die Deinstallation vorbereiten. Anschließend "Bereinigung analysieren (nur Vorschau)" und "Vorschau und Blockaden ansehen". Die Vorschau enthält Gruppen, genaue Gennamen, Zahl der Einträge und Blockaden. Erst nach bewusster Bestätigung kann die Bereinigung erfolgen. Ohne eigene Definitionsinhalte (Stand 0.4.8 noch keine) bleibt sie eine Nulloperation.

`NativeCleanup` benutzt tatsächliche ContentPack-Identität und eine explizit deklarierte GeneTracker-Route für jede GeneDef. Native Pawn-GeneTracker.RemoveGene wird nur für einfache native Gene/GeneDef ohne Spezialklasse, ModExtensions, eigene Fähigkeiten, erzwungene/unterdrückte Traits oder Passion-Modifikation eingesetzt. Andere aktive Gene/Effekte sind bewusst blockiert und benötigen AP12.9. GeneSet.Debug_RemoveGene ist in der aktuellen RimWorld-1.7-Assembly die öffentliche Einzelentfernung: sie entfernt das Listenelement und ruft DirtyCache für Name und Override-Cache auf. Diese API wird für erreichbare native Genpakete, Xenokeime, Embryonen/Schwangerschaften und Xenokeimvorlagen verwendet; die public-gene-Liste von CustomXenotype wird für Vorlagen einzeln bearbeitet. Es werden keine Gegenstände, Pawns, Xenotyp-Definitionen oder Dateien gelöscht. Unbekannte Holder und durch das Entfernen komplett entleerte Gensets/Vorlagen werden blockiert. Ein Pawn darf dagegen seine letzten eigenen Gene verlieren. Fremde Gene und ihre Voraussetzungen werden geschützt; externe DefDatabase-Gene mit Voraussetzung auf eine eigene Definition blockieren die Bereinigung. Abhängige eigene Gene werden vor ihren Voraussetzungen entfernt; Zyklen blockieren.

Die Live-Suche nutzt PawnsFinder einschließlich Welt-/temporärer/toter Pawns sowie native Map- und IThingHolder-Enumeration (auch Weltobjekte, Pawn-Inventare und erreichbare Quest-Holder). Erreichbare eigene Nicht-Gen-Defs an Dingen, PawnKinds, Xenotypen, Weltobjekten, Jobs, Hediffs und Fähigkeiten werden als noch nicht unterstützte Blockaden behandelt. Nicht alle Sonderbehälter, eigene Komponenten oder Mod-Serializer sind garantiert erreichbar; darum ist die anschließende lesende Prüfung einer neuen Spielstanddatei zwingend. Lose Vorlagendateien außerhalb des geladenen Spiels werden nicht bearbeitet.

`CleanupPolicy` erstellt eine unveränderliche Vorschau, die beim Bestätigen durch eine neue Live-Suche erneut verglichen wird. Bei Blockade, geänderten Mengen, doppelten Zielen oder veralteter Vorschau erfolgt keine Aktion. Unmittelbar vor den Änderungen werden die vorhandenen Objektidentitäten erneut geprüft; nach jeder Gruppe werden die erwarteten verbleibenden Objektidentitäten kontrolliert. Native Entfernung ist keine atomare Transaktion; falls callbacks eine Ausnahme oder unerwarteten Zustand verursachen, stoppt die Bereinigung und fordert auf, die unveränderte Sicherung ohne Speichern zu laden. Keine automatische Speicherung, kein automatisches Wiederherstellen. Metabolismus und passive Effekte können sich naturgemäß durch Entfernen der eigenen Gene ändern. Die bisherige Historienbereinigung und Dateiprüfung bleiben erhalten.

Tests/CleanupPolicyCheck.cs prüft Besitz- und Abhängigkeitsselektion, leere Holder, Zyklen, Duplikate, veraltete Vorschau, keine Änderung bei Blockaden, genaue verbleibende Referenzen sowie Abbruch nach simulierter Ausnahme. Checks/CleanupRuntimeCheck.cs verwendet echte Verse.GeneDef/Gene und RimWorld.GeneSet-Objekte, testet native GeneSet-Einzelentfernung und dass Fremdgene erhalten bleiben. Die vollständige Live-Enumeration, Pawn_GeneTracker.RemoveGene mit initialisierter Spielwelt, das Menü und der Neustart ohne Mod sind weiterhin im Spiel zu testen. AP12.9 behandelt laufende Fähigkeiten und temporäre Effekte; AP12.10 führt den vollständigen Deinstallationsablauf weiter zusammen.


## 0.4.9 – AP 12.9 (in 0.4.10 übernommen)

Die Bereinigung erhält feste Phasen: vorgemerkte eigene Fähigkeitsaufträge, laufende eigene Fähigkeitsaufträge, eindeutig eigene Fähigkeiten, freigegebene temporäre Gesundheitszustände, danach statische Gene/Gensets. Die Vorschau wird erneut geprüft und bei unbekannter Klasse, fremder Quelle, unklarer Zuordnung oder nicht passender nativer Struktur vollständig blockiert. Ein nativer Fehler stoppt den Vorgang; unveränderte Spielstandsicherung laden, nicht speichern.

Die ersten Handler erlauben ausschließlich explizit deklarierte eigene native AbilityDef/Ability ohne spezielle Komponenten, ModExtensions, zusätzliche Cast-Callbacks oder fremde temporäre Fähigkeitsquelle. Nur die geprüften nativen Cast-Verb- und JobDriver-Klassen sind Kandidaten. Queued jobs werden mit JobQueue.RemoveAll und laufende Jobs mit EndCurrentJob(InterruptForced, false, false) beendet. Die nativen Warmup-Stances/Verbs werden unterbrochen bzw. zurückgesetzt; die zur Ability gehörenden nativen Effecter, Warmup-Motes und Sustainer werden bereinigt, bevor der native AbilityTracker.RemoveAbility aufgerufen wird. Die aus Assembly-CSharp 1.7 bekannten privaten Felder werden ausschließlich für die konkret zugeordneten Runtime-Ressourcen verwendet; bei abweichenden Feld-/Objektformen wird abgebrochen. Keine Suche und pauschale Löschung fremder visueller Effekte. Eine Gen-Entfernung mit Fähigkeit ist nur zulässig, wenn jede gewährte AbilityDef eindeutig zur Mod gehört und einen unterstützten Handler besitzt; fremde Gene/Hediffs, die dieselbe eigene Fähigkeit gewähren, blockieren. 

Für Hediffs ist nur der explizit registrierte native Countdown HediffWithComps mit genau einem passenden HediffComp_Disappears und sicherer leaveFreshWounds-Einstellung vorgesehen. Implantate, Schwangerschaften, Verletzungen, lebensnotwendige Zustände, chemische Bedürfnisse, Fähigkeitsgeber, eigene Komponenten und unbekannte Callbacks werden nicht automatisch entfernt. Auf toten Pawns werden eigene Fähigkeiten/aktive Health-Effekte ebenfalls blockiert. Weltfähigkeiten, Sprünge, bereits ausgelöste eigenständige Projektile/Objekte, externe befristete Ability-Quellen und individuelle Spezialeffekte benötigen konkrete Handler beim späteren Genkatalog; keine Deinstallationsfreigabe. Eigene Definitionen gibt es im ausgelieferten Stand noch nicht.

Tests/CleanupPolicyCheck.cs enthält zusätzlich die Reihenfolge aller Phasen und den Abbruch bei geänderter Phase. Checks/EffectRuntimeCheck.cs ist ein nativer Layout-/Handler-Gate-Test für die nächste Kompilierung gegen die lokalen RimWorld-1.7-Assemblies. Die lokale Entwicklungsumgebung fiel zunächst während dieses Arbeitspakets aus. Nach Wiederverbindung wurde AP12.9 erfolgreich mit Roslyn gegen die lokalen RimWorld-1.7-Assemblies und Harmony kompiliert. Der native Layout-/Handler-Gate-Test und alle bisherigen Regressionstests bestanden. Der Live-Spieltest aktiver Casts und Effekte steht weiterhin aus.

## 0.4.10 – AP 12.10

Unter Mod-Optionen > MH Pawn Genetics > Allgemein > Deinstallation gibt es jetzt einen geführten Ablauf. Deinstallation vorbereiten (stoppt Verteilung und lässt MH-Historie bei neuem Speichern weg), getrennte unveränderte Sicherung ausdrücklich bestätigen, eigene Inhalte analysieren und gegebenenfalls bereinigen. Der nächste Schritt wird nur bei einer blockierungsfreien Vorschau ohne verbleibende bereinigbare Einträge angeboten. Vor dem Aktivieren der Speicherverfolgung wird die Live-Suche wiederholt.

Nach „Neuen Sicherungsstand vorbereiten“ muss der Nutzer die Mod-Optionen schließen, das aktuelle Spiel unter einem **neuen Dateinamen** speichern und danach im selben Spiel „Erkannten Spielstand prüfen“ auswählen. Die SaveGame(string)-Beobachtung ist rein lesend; sie speichert und überschreibt nichts. Die native HistoryStore-Scribe-Stelle bezeugt zur Laufzeit, dass die Historie während des konkreten Speichervorgangs ausgelassen wurde. Nur neue Nicht-Autosave-Dateien des aktuell vorbereiteten Spiels werden akzeptiert. Der Dateipfad, Größe, Änderungszeit und SHA-256 werden nach dem Speichern erfasst; vor und nach der Dateiprüfung werden diese Werte verglichen. Überschreiben des erkannten Spielstands, Laden eines Spiels, neue Bereinigung und Aufheben der Vorbereitung verwerfen die bisherige geführte Prüfgrundlage. Commitment-Modus und fehlende Speicherverfolgung erlauben nur die eigenständige Dateidiagnose. Ein Prüfbericht einer beliebigen Datei ist keine geführte Prüfung. Das Modul erstellt oder verifiziert keine Sicherung selbst; es deaktiviert keine Mods, schreibt keine bestehenden Save-Dateien um und fügt dem Save keine Ablaufdaten hinzu.

Wenn die Live-Bereinigung fehlschlägt, wird der Ablauf für diese geladene Spielinstanz gesperrt. Nicht speichern, sondern die unveränderte Sicherung laden. Erst eine erfolgreiche Prüfung der neu erkannten Datei ermöglicht die Anzeige des abschließenden Testschritts. Die Dateiprüfung bestätigt lediglich, dass die bekannten überprüften Verweise fehlen; sie ist keine Garantie für das Laden ohne die Mod. RimWorld neu starten, MH Pawn Genetics deaktivieren, ausschließlich die geprüfte neue Datei laden und Player.log prüfen. Andere Mods, welche die verteilten Gene definieren, installiert lassen. Der finale Live-Spieltest AP12.11 ist offen; ein erweiterter eigener Genkatalog ist in diesem Stand noch nicht enthalten.

Tests/UninstallFlowCheck.cs prüft neue Dateien, Spielidentität, Historienmarker, Abbruch, falsche Pfade, geänderte Bytes/Fingerprints, Überschreiben und Session-Reset. Checks/UninstallRuntimeCheck.cs prüft die tatsächliche native Scribe-Speicherung, Historienmarker und SHA-256 unabhängig von Dateigröße beziehungsweise Änderungszeit. Alle reinen und nativen Checks bestanden gegen die aktuell lokal vorhandenen RimWorld-1.7-Assemblies. Der vollständige Build wurde mit Roslyn ausgeführt (das lokal bereitgestellte .NET-SDK enthält nicht alle MSBuild-SDK-Dateien); ein Spielstart ohne Mod sowie die Laufzeit-Ausführung des Harmony-SaveGame-Hooks in einer vollständig laufenden Spielwelt wurden nicht durchgeführt.

## AP 12.11 – technischer Abschlussbericht (0.4.10 unverändert)

Prüfstand: RimWorld 1.7.5041 rev1065, macOS ARM64, lokale Assembly-CSharp.dll und Harmony 1.7; installierbares ZIP aus AP12.10 (SHA-256 `cc4495b6025fef49792be725748fd4d82f6d9eb4b948ec6a99fdd1d9098516fc`). Keine produktive Codeänderung und kein neues ZIP erforderlich.

- Alle bisherigen Auswahl-, Registry-, Kompatibilitäts-, Cleanup-, Historien- und Save-Audit-Tests bestanden. Neuer Regressionstest für alte Platzhalter in NPC-Händlerstock und gelagerten Genpaketen.
- Native Harmony-Registrierung der tatsächlichen Methoden erfolgreich: PawnGenerator.GenerateGenes (Postfix), Game.ExposeSmallComponents (Historie), Game.LoadGame (Ladeschutz) und GameDataSaveLoader.SaveGame (Speicherverfolgung).
- Native Scribe-Test: Ein isolierter Writer schreibt über Pawn_GeneTracker.ExposeData zwei Endogene und ein vorhandenes Xenogen mit repräsentativen nativen GeneDef-Fixtures; die Vorbereitung ändert die Genes-XML nicht und entfernt die MH-Historie. Ein zweiter Prozess ohne MH-DLL registriert ausschließlich die drei nativen GeneDef-Fixtures in der nativen DefDatabase und liest die Gene über LoadingVars wieder ein. Gene, Kategorien und IDs sind identisch. Dies ist ein nativer Serialisierungstest, keine vollständige Spielweltinitialisierung oder PostLoadInit-Prüfung.
- Lesende Prüfung aller 28 zum Testzeitpunkt zugänglichen Spielstände: 139301 Endogen- und 27009 Xenogen-Einträge (Summen über Spielstanddateien, keine eindeutigen Pawns). Keine MH-Pawn-Genetics-Header, Klassen, Historienfelder oder bekannten eigenen Definitionen/Objektverweise; diese Dateien waren noch nicht mit dem neuen Mod gespeichert worden. Keine alten Platzhalter in den Pawn-Genlisten, keine Framework-Klassen in Geneinträgen. In drei Dateien zusammen sieben alte Platzhalter-Referenzen in Genpaketen, sowohl in Händlerbeständen von Siedlungen als auch in gelagerten Items. Diese Dateien sind **nicht** für das Entfernen des Vorgängermods freigegeben. Keine automatisierte Änderung fremder Definitionen. Alle 28 Dateien waren vor/nach der Prüfung bytegleich (SHA-256, Größe und Änderungszeit).
- Der Mod-Katalog ist noch leer; sämtliche zusätzlichen Gen-/Effekt-Definitionen müssen später einzeln klassifiziert und ihre speziellen Handler im laufenden Spiel geprüft werden. Keine generelle Deinstallationsfreigabe für einen noch nicht implementierten Genkatalog.

Reproduzieren: `bash Checks/run-ap1211-native.sh [optionale lesend zu prüfende Spielstandpfade ...]`. Verwendet vollständigen .NET-10-SDK/Runtime, die lokalen Game-/Harmony-Assemblies und die gebaute MH-DLL. Optional `DOTNET`, `RW`, `HARMONY`, `MOD_DLL`, `SDK_DIR`, `RUNTIME_DIR` setzen. Der Test schreibt nur in ein temporäres Verzeichnis. Der optionale RealSaveCompatibilityCheck ist bewusst auf 0.4.10 mit leerem eigenen Definitionsmanifest bezogen; bei späterem Katalog keine Freigabe mit einem leeren Testregister.

### Noch ausstehende Ingame-Abnahme

Ein vollständig isolierter macOS-Spielstart konnte wegen fehlender Berechtigung zum zusätzlichen Prozess-Schreibschutz nicht garantiert werden; das produktive Spiel, die ModsConfig.xml, die Original-Saves und Player.log wurden nicht verändert. Darum muss der tatsächliche Spielstart mit und ohne Mod noch ausgeführt werden:

1. Vor dem Installieren eine unveränderte Spielstandsicherung behalten. Den Vorgängermod nicht für Dateien mit alten Platzhalterreferenzen entfernen; andere Mods mit tatsächlichen GeneDefs installiert lassen.
2. Version 0.4.10 installieren, mit einer separaten Testkolonie starten. Bei gleichzeitig aktivem alten MH-Mod muss die neue Automatik pausieren. Bei einem separaten Test ohne alten Mod (nur geeignete Spielstände verwenden) automatische Verteilung aktivieren und einen neu erzeugten Pawn prüfen; vorhandene Pawns dürfen beim Laden nicht verändert werden.
3. In Mod-Optionen > MH Pawn Genetics > Pawns ein Einzelgen auswählen, genau einen Test-Pawn markieren, Vorschau und Anwenden. Originalgene, hinzugefügtes Endogen und ggf. vorhandene Xenogene dokumentieren.
4. Eine neue Spielstandsdatei mit normaler Historie speichern, dann im Menü Allgemein Deinstallation vorbereiten, unveränderte Sicherung bestätigen, Bereinigung analysieren. In 0.4.10 werden keine modeigenen Gene angezeigt. Neuen Sicherungsstand vorbereiten, unter anderem Namen speichern, erneut im Menü die erkannte Datei prüfen.
5. RimWorld neu starten, ausschließlich MH Pawn Genetics deaktivieren und den neuen geprüften Testspielstand laden. Test-Pawn, Endogene, Xenogene, andere Gene, Welt und Map vergleichen; Player.log auf fehlende Klassen, Definitionen und Cross-References prüfen. Nach erfolgreichem Laden erneut unter separatem Testnamen speichern und laden. Originaldatei nicht überschreiben.
6. Erst wenn die Live-Tests und Logkontrolle erfolgreich sind, ist AP12.11 einschließlich Spieltest für den gegenwärtigen reinen Verteiler abgeschlossen. Beim Genkatalog-Ausbau erneute vollständige Abnahme mit eigenem Inhalt durchführen.

## 0.5.0 – AP 13: integrierter optionaler Genkatalog

- Mod-Optionen > MH Pawn Genetics > Allgemein > Eigenen Genkatalog aktivieren. Standard: aus. Gespeicherte Änderung wird erst beim vollständigen Neustart von RimWorld wirksam. Die UI zeigt den aktuellen Sitzungsstatus unabhängig vom gewünschten Zustand.
- Aktiv: ausdrücklich mit `CleanupRoute.GeneTracker` registrierte und tatsächlich geladene eigene native `GeneDef`-Definitionen sind in Genpools, Import und manueller/automatischer MH-Verteilung zulässig. Keine Freigabe über Namen/Präfix allein; alte Verteiler, fehlende oder unklassifizierte Definitionen, eigene benutzerdefinierte Genklassen und eigene ModExtensions bleiben gesperrt. Externe normale Gene bleiben unverändert verfügbar.
- Inaktiv: bestehende oder gespeicherte Gene (inklusive Fremd-Pawns, Genpakete und Xenotypen) bleiben gültig; Definitionen werden absichtlich nicht entfernt. Neue Verteilung eigener Gene durch MH Pawn Genetics wird gesperrt, bestehende Pool-Einträge bleiben gespeichert. Keine Änderung der Wirkung vorhandener Gene und keine dynamische Änderung der DefDatabase. Dies ist ein Schalter für die MH-Verteilung, kein Filter für sämtliche Biotech-/Drittmod-Editoren bzw. Generatoren. Im späteren Katalog müssen zusätzliche Gene die native Zufallsauswahl separat steuern und für jede konkrete Mechanik geprüft werden.
- Noch keine eigenen produktiven Gene; dies ist die Infrastruktur für AP 14. Der Schalter ist bereits vorhanden. Die in AP 12 erstellte Registry und die Deinstallationsprüfung bleiben aktiv, unabhängig vom Schalter. Neue Gene müssen vor Veröffentlichung klassifiziert und ihre Persistenz/Bereinigung geprüft werden; der finale Spieltest AP 12.11 bleibt offen.
- `Tests/CatalogPolicyCheck.cs` prüft die Startaktivierung und exakte Registrierungsregeln; `Checks/CatalogRuntimeCheck.cs` prüft die Auswahl mit echten RimWorld-Typen und synthetischen Testdefinitionen. Keine Testdefinitionen werden mit dem Mod ausgeliefert.

## 0.6.0 – AP 14: sechs Kampfgenfamilien

18 neue, native Endogen-kompatible Gene, ohne fremde Genmod-Abhängigkeit. Aktivieren: Mod-Optionen > MH Pawn Genetics > Allgemein > Eigenen Genkatalog aktivieren, danach RimWorld neu starten. Anschließend unter Genpools oder Pawns wählen. Stufen haben exklusive eigene Tags; unterschiedliche Familien dürfen kombiniert werden. Keine implizite Überschreibung von DG-, UIG- oder Super-Gendefinitionen. Fremdmod-Statboni können weiterhin zusätzlich wirken.

| Familie | I | II | III | Metabolismus (I/II/III) |
|---|---:|---:|---:|---|
| Nahkampfschaden | ×2 | ×3 | ×5 | −4/−6/−8 |
| Nahkampftempo | ×0,75 | ×0,50 | ×0,20 | −2/−3/−5 |
| Nahkampfpräzision | +4 | +8 | +20 | −2/−4/−6 |
| Fernkampfpräzision | +5 | +10 | +25 | −2/−4/−6 |
| Fernkampftempo | ×0,75 | ×0,50 | ×0,20 | −2/−4/−6 |
| Zieltempo | ×0,75 | ×0,50 | ×0,20 | −2/−4/−6 |

Tempo-Faktoren betreffen die jeweilige Abkling- bzw. Zielzeit, nicht einen garantierten Multiplikator des gesamten Schadens pro Sekunde. Präzisionswerte sind additive interne Statwerte; native Trefferformeln und Grenzwerte gelten weiterhin. Neue Kosten sind vorläufige Arbeitswerte: bisherige Metabolismuswerte der elf Referenzstufen aus Distraction’s Genes beibehalten, neue Stufen extrapoliert; Komplexität 1/2/3 und Archite 0 als provisorische Testbalance. Das optionale metabolische Limit im MH-Verteiler bleibt unverändert.

Der native Zufallsgenerator darf diese Gene nicht auswählen (`selectionWeight=0`, `canGenerateInGeneSet=false`), auch bei aktiviertem Katalog; zufällige/gezielte MH-Verteilung steuert der Nutzer über Regeln. Bereits vorhandene Gene werden weder entfernt noch deaktiviert, auch wenn der Katalog aus ist. Native manuelle Biotech-Editoren sind nicht global gefiltert. Keine zusätzlichen benutzerdefinierten Genklassen, DefModExtensions, aktiven Fähigkeiten oder Gesundheitszustände. Die 18 stabilen IDs sind ausdrücklich als GeneTracker deklariert und werden beim Deinstallations-Audit berücksichtigt. Genpakete, Fremdmod-Abhängigkeiten und Live-Spielbereinigung benötigen weiterhin die bestehenden Schutzprüfungen.

Enthält englische und deutsche Texte sowie eigenständige provisorische Symbolgrafiken; finale Icons gehören zu AP18. Tests/CombatCatalogCheck.cs validiert DefNames, Werte, Tags, Generationseinstellungen, Übersetzungen, Texturen sowie die Erkennung aller 18 DefNames in einem synthetischen Spielstand durch den Deinstallations-Audit. Checks/CombatCatalogRuntimeCheck.cs prüft die tatsächliche native Konfliktmethode, Katalogfreigabe und Cleanup-Klassifizierung. Der native 1.7-Build, die portable Testsuite und die native Konflikt-/Cleanup-Prüfung wurden nach Wiederherstellung der Mac-Verbindung erfolgreich abgeschlossen. Die Live-Abnahme bleibt offen. Quellen: Genkatalog-Spezifikation 0.4, lokal eingesehene Distraction’s Genes/FightingGeneDefs.xml (3545870587), native GeneDef-Felder aus Assembly-CSharp.dll von RimWorld 1.7.

## 0.7.0 – AP 15: Huge Body und Slender Body

Zwei native eigene Gene, Komplexität/Metabolismus/Archite jeweils 0; native `BodyType`-Ausschlussgruppe (auch gegenüber Vanilla- und kompatiblen Fremd-Körpergenen). Keine externen Grafiken, keine eigenen Genklassen oder Spielstandkomponenten. Anzeige in der Kategorie `Cosmetic_Body`. Eigenen Genkatalog unter Mod-Optionen > MH Pawn Genetics > Allgemein einschalten und RimWorld neu starten. Für den gezielten Wechsel eines vorhandenen konkurrierenden Endogens die Ersetzung in der jeweiligen Regel/manuellen Vorschau ausdrücklich erlauben. Ein früher ersetztes fremdes Gen wird durch spätere Deinstallation nicht automatisch rekonstruiert.

| Eigenschaft | Huge Body | Slender Body |
|---|---:|---:|
| Körperform | Hulk | Thin |
| kosmetische Größe | +0,6 (VEF) bzw. ×1,6 im nativen Kartenrenderer | ebenso |
| Masse | ×3 | unverändert |
| Nahkampfschaden | ×1,25 | unverändert |
| Nahkampfausweichen | ×0,75 | unverändert |
| erhaltener Schaden | ×0,5 | unverändert |
| maximale Nahrung | ×2 | unverändert |
| Kartentragkraft | +30 | unverändert |
| Karawanentragkraft | +30 kg | unverändert |
| Fernkampfausweichen | −0,25 (VEF) bzw. ×1,25 Abfangwahrscheinlichkeit für unbeabsichtigte Projektile ohne VEF | unverändert |

Die kosmetische Größe ändert **nicht** den nativen `Pawn.BodySize`-Wert. Native Körperform-/Altersregeln gelten weiterhin; native Kleidungsgrafiken werden mit der Körperform neu gewählt. Wenn VEF aktiv ist, prüft MH die drei VEF-StatDefs und fügt ausschließlich in den beiden eigenen GeneDefs die benötigten Offsets beim Start hinzu; keine zusätzliche MH-Skalierung, keine MH-Karawanen- oder Projektilpatches in diesem Modus. Die Integration überschreibt keine fremden Werte und addiert nie denselben Stat zweimal. VEF bleibt optional, keine Assembly-Referenz und keine Pflichtabhängigkeit. Bei aktiver, aber unvollständiger VEF-Version wird die neue MH-Körpergenverteilung sicher gesperrt.

Ohne VEF werden die beiden Körpergene über native Fallback-Hooks unterstützt: Kartenrenderer-Rootmatrix X/Z mit ×1,6 bei aktiven eigenen Körpergenen, Atlas-Cache für diese Pawns umgehen; Renderbaum-Kinder (Körper-, Kopf-, Haar- und Bekleidungsebenen) erben dieselbe Matrix. Portrait-/Cache-/Statuenansichten bleiben in der nativen Körperform ohne zusätzliche Skalierung. HUD/Brackets, separat gerenderte Waffen und Sonderrenderpfade anderer Mods sind nicht zugesichert. Karawanenbonus +30 nur bei positiver nativer Kapazität und aktivem Huge. Die negative VEF-Fernkampfausweichwirkung ist keine direkte Trefferchanceerhöhung; nativ wird in beiden tatsächlichen Interzeptionspfaden der BodySize-basierte Abfangwert mit ×1,25 multipliziert, ohne Änderungen an Freundfeuer-, Distanz- oder Haltungsregeln. Strikte IL-Erkennung; bei nicht unterstützter Patch-Kombination keine neue Körpergenverteilung. Bereits verteilte Gene/Definitionen werden bei Katalogabschaltung nicht gelöscht und die Körpereffekte bleiben aktiv. Kein persistenter mod-eigener Zustand; die zwei Gene sind als GeneTracker deklariert und im Deinstallations-Audit erkennbar.

Quellen: lokal gelesene UIG `3476058206/1.7/Defs/GeneDefs/GeneDefs_Misc.xml` und `GeneDefs_Cosmetic.xml`; VEF `2023507013/1.7/Defs/StatDefs/Stats_Pawns.xml` sowie native Stat-/Render-/Projektil-APIs der tatsächlich installierten RimWorld-1.7-Assembly; `RimWorld.app/Data/Biotech/Defs/GeneDefs/GeneDefs_Endogenes.xml` (`BodyType`) und native Core-StatDefs. Mechaniken eigenständig implementiert, provisorische eigene Icons.

Prüfstand: Kompilierung gegen lokale macOS-RimWorld-1.7-Assemblies und Harmony; vollständige portable Testsuite, native 18-Kampfgen-Konflikttests, AP15 NativeCleanup-Klassifizierung, tatsächlich registrierbare fünf native Harmony-Hooks (einschließlich der zwei exakt gefundenen Interzeptionsstellen), VEF-Stat-Bridge ohne Dopplung anhand nativer Def-Objekte, lokale XML-Referenzprüfung aller 20 Gendefinitionen bestanden. Kein Start des produktiven Spiels oder Schreibzugriff auf Spielstände/Installationsordner. Die visuelle Prüfung bekleideter Pawns mit und ohne VEF, Sonderrenderpfade, tatsächliche Stat-/Kampfsimulation und vollständige Spielstand-/Deinstallationsabnahme im laufenden Spiel sind noch ausstehend; dies ist eine installierbare Testversion. AP16: drei kombinierte Traglastgene; AP17: Spezialgene; AP18: Integration und Spieltest.

## 0.7.1 – AP 15.1: angepasste Körpergene (Nutzerfestlegung)

Die folgenden Werte ersetzen die entsprechenden AP15-Werte; die stabilen DefNames und das native BodyType-Verhalten bleiben gleich. Bereits vorhandene Gene werden beim nächsten Neustart automatisch mit den neuen Werten geladen.

| Eigenschaft | Huge Body | Slender Body |
|---|---:|---:|
| Körperform | Hulk | Thin |
| kosmetische Größe | +0,6 (VEF) bzw. ×1,6 nativ | ebenso |
| Masse | ×3 | unverändert |
| Nahkampfschaden | ×1,5 | unverändert |
| Nahkampfausweichen | ×0,75 | ×1,5 |
| Fernkampfausweichen (VEF) | −0,25 | +0,25 |
| erhaltener Schaden | ×0,5 | unverändert |
| maximale Nahrung | ×2 | unverändert |
| Nahrungsabnahme (Hunger-Rate) | unverändert | ×0,20 (−80 %) |
| Kartentragkraft | +60 | +30 |
| Karawanentragkraft | +60 kg | +30 kg |
| Komplexität / Metabolismus / Archite | 0 / 0 / 0 | 0 / 0 / 0 |

VEF: Beide Gene erhalten die entsprechenden VEF-Karawanen- und Fernkampfausweich-Offsets. Die VEF-Statintegration bleibt idempotent und die native Ersatzberechnung wird dabei nicht installiert. Ohne VEF: nativer Karawanenbonus +60/+30, unbeabsichtigte Projektile ×1,25/×0,75 Abfangwahrscheinlichkeit; Slender weicht zusätzlich mit 25 % Wahrscheinlichkeit einem sonst direkt treffenden Projektil aus. Der native Aufruf `Impact(null,false)` erhält beim Ausweichen die gewöhnliche Projektilbeendigung und gegebenenfalls Explosionswirkung. Kein pauschaler Schutz gegen Explosionen oder alle fremden Angriffsarten. Strenge Native-IL-Musterprüfung für direkte Treffer und beide Abfangpfade; unveränderte native Distanz-, Haltungs- und Freundfeuerregeln. In beiden Modi wird der tatsächliche native Nahrungsabfall durch `Need_Food.FoodFallPerTickAssumingCategory` mit ×0,2 multipliziert, ausschließlich bei aktivem Slender. Metabolismuskosten und maximale Nahrungsmenge bleiben unverändert. Kein eigener persistenter Zustand.

Prüfstand: lokale RimWorld-1.7-Assembly und Harmony; vollständiger Build sowie alle portablen und nativen Tests erfolgreich. Die native direkte Trefferstelle, beide Interzeptionspfade und der gemeinsame Hunger-Hook sind gegen die tatsächlichen Spielmethoden registrierbar. Der neue VEF-Bridge-Test prüft beide Gene und alle Werte ohne Dopplung. Eine vollständige Live-Abnahme im Spiel ist weiterhin offen. Quellen: Nutzerfestlegung, lokale Biotech-/Core-Defs, Assembly-CSharp.dll (`Need_Food`, `Projectile`, `MassUtility`), VEF `Stats_Pawns.xml`.

## 0.8.0 – AP 16: kombinierte Tragkraftgene

Drei positive, eigene native Gene, je eines pro Leistungsstufe. Neue stabile DefNames `MH_Carry_Capacity_1` – `_3`, gemeinsame exklusive Genfamilie `MH_Carry_Capacity`, keine negativen Gegenstücke. Aktivierung wie bisher: Mod-Optionen > MH Pawn Genetics > Allgemein > Eigenen Genkatalog aktivieren, RimWorld vollständig neu starten. Anschließend unter Genpools bzw. Pawns auswählen. Die drei Gene werden als Endogene verteilt und sind kombinierbar mit genau einem der Körpergene und den Kampffamilien. Keine neue eigene Genklasse, persistente Komponente oder Pflichtabhängigkeit. Explizite GeneTracker-Cleanup-Klassifikation für sämtliche 23 eigenen Gene. Vorhandene Gene bleiben bei Abschaltung des Katalogs aktiv.

| Stufe | Karten-Tragkraft (Stat-Offset) | Karawanenlast | Metabolismus (vorläufig) | Komplexität (vorläufig) |
|---|---:|---:|---:|---:|
| I | +125 | +125 kg | −2 | 1 |
| II | +250 | +250 kg | −4 | 2 |
| III | +375 | +375 kg | −6 | 3 |

Archite 0; die neuen Genkosten sind vorläufige Arbeitswerte, nicht bestätigt. Kartentragkraft ist der native `CarryingCapacity`-Offset vor den Spielmodifikatoren Körpergröße und Manipulation. Keine Änderung der nativen Manipulationsanforderung, tatsächliche Tragemenge hängt weiterhin von den Statmodifikatoren ab. Die bestehende Option, die Metabolikgrenze zu ignorieren, bleibt erhalten.

Karawanenberechnung: `CaravanEffects` ist alleiniger Anbieter des Bonus für die drei Tragkraft- und zwei Körpergene. Mit VEF werden die Gene beim Start ausschließlich um den jeweiligen Offset `VEF_MassCarryCapacity` erweitert. VEFs StatWorker holt den Basiswert aus `MassUtility.Capacity`; daher kein zusätzlicher MH-Harmony-Hook in diesem Modus. Ohne VEF genau ein nativer MH-Postfix auf `MassUtility.Capacity(Pawn,StringBuilder)` für den aktiven Körper- und Traglastbonus. Bei nicht positiver nativer Kapazität kein Zusatzbonus. Die höchste aktive Traglaststufe wird defensiv verwendet, falls ein Fremdmod die native Ausschlussgruppe missachtet; normal kann nur eine aktiv sein. Die native Karte und VEF verwenden die native Genausschlusslogik. Körpergene bleiben Huge +60 kg und Slender +30 kg. Bsp. Traglast III allein +375 kg, mit Huge +435 kg, mit Slender +405 kg. Der VEF-Statbridge validiert vor sämtlichen Änderungen und überschreibt keine fremden Werte. Der neue gemeinsame Hook ersetzt den bisherigen Body-Karawanenhook; die anderen Körperwirkungen, Gene und IDs bleiben unverändert. Bei nicht verfügbarem Karawanenmechanismus wird neue MH-Verteilung der Körper- und Traglastgene gesperrt.

Prüfstand: lokale RimWorld-1.7-Assembly und Harmony; vollständiger Build, portable Testsuite, native Ausschluss-/Cleanup-Tests (Traglast untereinander exklusiv und mit Body kombinierbar), 23 explizite stabile IDs, VEF-Bridge für fünf Gene ohne doppelte Offsets, tatsächlich registrierbarer einzelner gemeinsamer MassUtility-Hook und vorhandene Body-/Hunger-Hooks bestanden. XML-Referenzen aller 23 Gene gegen tatsächlich vorhandene Core-/Biotech-Stats und Kategorien geprüft. Provisorische eigene Icons. Der vollständige Live-Spieltest (tatsächliche Werte, VEF- und Nicht-VEF-Spielstart, Speicherung und Deinstallation) ist noch ausstehend. Quellen: lokale `Stats_Pawns_General.xml` (CarryingCapacity samt Körpergröße und Manipulation), `Assembly-CSharp.dll` (MassUtility.Capacity), VEF `Stats_Pawns.xml` und tatsächliche VEF-Assembly (StatWorker_MassCarryCapacity.GetBaseValueFor/SetCarryCapacity), Genkatalog 0.4 und Nutzerfestlegung.

## 0.9.0 – AP 17.1: Super, Unsuper und metabolische Reserven

45 eigene Gene insgesamt (23 unverändert aus AP 14–16, 22 neu). Auswahl in den bestehenden Genpools/Pawn-Optionen nach Aktivierung des Katalogs und RimWorld-Neustart. Kein erzwungenes Verteilen beim Laden. Alle neuen Gene sind native GeneDefs, mit eigenen IDs, eigenen Beschreibungen/Übersetzungen und provisorischen Originalsymbolen; keine Superhero-Genes-, EBSG- oder VEF-Pflichtabhängigkeit. AP17.1 führt keinen neuen persistenten Spezialzustand ein.

| Familie | Super Met. | Unsuper Met. | Hauptwirkungen (native Statwerte aus 1.7-Vorbild) |
|---|---:|---:|---|
| Strength | −6 | +6 | Nahkampfschaden ×7 / ×0,667; Kartentragkraft ×20 / −25; Super-Blutpumpen +2, Unsuper-Mentalbruchgrenze +0,15 |
| Speed | −5 | +6 | Nahkampf-Cooldown ×0,5, Stagger ×0,01, Zielzeit-Offset −5 und Kapazitätsboni; Unsuper Bewegung −3, Arbeit ×0,833, Stagger ×1,333, Zielzeit +0,1 |
| Perception | −2 | +6 | Super Nahkampfausweichen ×2,5, Treffergenauigkeit ×2, Hören/Sehen +1; Unsuper Genauigkeits-/Ausweich-Offsets −1,5, Zähmen/Trainieren −0,1 |
| Persuasion | −4 | +6 | Schönheit ×5, soziale Wirkung/Verhandeln ×3, Hören +1, Sprechen +2; Unsuper Schönheit −3, soziale Wirkung/Verhandeln −0,5 |
| Precision | −4 | +6 | Schussgenauigkeit/Ausweichen ×5, Nahkampftreffer ×3, Fallen ×0,01, erhaltener Schaden ×0,9, Manipulation/Atmung +1; Unsuper Genauigkeits-/Ausweich-Offsets −1,5, Fallen ×10 |
| Intelligence | −4 | +6 | Forschung/Lernen ×3, Manipulation/Sehen +1; Unsuper Forschung ×0,833, Lernen ×0,667 |
| Healing | −5 | +6 | Lebensdauer ×3, Heilung/Immunität ×10 **und** +10 entsprechend der Referenzdefinition, Blutfilterung/-pumpen +1, Alterskrankheits- und Narbenschutz; Unsuper Heilung/Lebensdauer ×0,5, Immunität ×0,667, Giftresistenz −0,1 |
| Durability | −4 | +6 | Erhaltener Schaden ×0,5, Scharf/Stumpf/Hitze-Rüstung +1, Temperaturgrenzen ±20; Unsuper Schaden ×1,333, Schmerzschockgrenze −0,5, Rüstung −0,1, Temperaturgrenzen je 10 schlechter |

Die acht Super-Gene haben wie die Referenz Komplexität 0, ebenso ihre Unsuper-Gegenstücke. Jeweils dieselbe eigene Familie ist exklusiv; verschiedene Familien und bisherige MH-Kampfgene sind kombinierbar. Der originale Immunity-Ausschluss von Super Healing bleibt. Kein fremdes SuperHeroBase-Voraussetzungsgen. Die in der Referenz optionalen Ideology-/Odyssey-Statwerte bleiben DLC-abhängig; tatsächliche Stat-Ober-/Untergrenzen und interne Berechnung des Spiels gelten weiterhin (nicht als garantierte reale Prozentwerte missverstehen). Acht Super-Gene zusammen −34. Alle Unsuper +6 pro Nutzerfestlegung.

Metabolische Reserve I–VI: +5/+10/+15/+20/+25/+50, Komplexität 5/10/15/20/25/25, Archite 0/0/0/0/0/5 wie lokales Kapazitor-Vorbild. Unterschiedliche Stufen sind stapelbar. Fest aus einem Pool gewählte Reserven werden vor anderen Fixgenen verarbeitet, damit sie bei eingeschalteter Metabolikgrenze bereits zählen. Beispiel: +25 und +10 gleichen −34 auf +1 aus. Automatische Auswahl zusätzlicher, nicht im Pool ausgewählter Reserven ist noch nicht implementiert; das bestehende Ignorieren der Grenze bleibt möglich.

Eigene Laufzeiteffekte ohne fremde DLLs:
- Super Strength: nativer gemeinsamer Karawanen-Provider ×20 nach den Körper-/Traglast-Offsets; Unsuper Strength −25 kg (nicht negativ). Mit VEF direkt passende StatFactors/Offsets in den eigenen GeneDefs; kein zweiter Kapazitäts-Patch. Nicht tragfähige Pawns bleiben nicht tragfähig im nativen Pfad.
- Super Healing: der native GeneTracker-Intervall-Hook versorgt alle aktuell blutenden, versorgbaren Verletzungen im 60-Tick-Intervall mit 0,80–0,99 Tend-Qualität; keine fremden Hediffs werden entfernt. Native Fertilitäts-Alterskomponente für aktive Träger: Rampe 14–20, danach 1, wie die optionale Referenzkurve. Kein erzwungenes Überschreiben anderer Fertilitätsfaktoren.
- Durability und Intelligence: beide halbieren die native Betäubungsdauer; gemeinsam 25 %. Eigenständiger Ersatz für SHG_StunSusceptibility, nicht zusätzlich in diese Fremdmod-Stat eingetragen (vermeidet doppelte native Kürzung). Spezifische Fremdmod-Zwangsbewegung, die keine native Betäubung auslöst, ist nicht eingeschlossen. Durability: Beam ×0,1 als native Entsprechung und optional SHG_Beam ×0,1. AP17.2 erweitert die gemeinsame Stun-Berechnung um die drei eigenen Stufen.
- Hooks bleiben trotz ausgeschalteter Katalogverteilung für alte aktive Gene wirksam. Alle 45 eigenen IDs sind als GeneTracker-Cleanup klassifiziert. Bei fehlgeschlagenen Hook-Initialisierungen wird die Neuverteilung der betroffenen Gene gesperrt. Bereits gespeicherte Wundversorgung und gewöhnliche native Stat-/Kampffolgen werden nicht rückgängig gemacht.

### Planänderung vom 26. Dezember 2026
- AP17.1: 16 Super-/Unsuper-Einzelgene, sechs metabolische Reserven.
- AP17.2: 24 Schadensgene, drei Stun-Schutzstufen.
- AP17.3: Sunbound/Moonbound, Schmerz-, Ausrüstungs- und Gruppengene.
- AP17.4: aktive Einzelgene, Stunner, Porter und Flug.
- AP17.5: psionische Einzelgene und Voraussetzungen.
- AP17.6: Sanguophagen-Einzelgene. Hämogenverbrauch I/II: unveränderte zusätzliche 4/12 Hämogen pro Spieltag, Metabolismus **+6/+16** statt +3/+8. Blood Drain muss auch niederliegende Gegner, Verbündete und frische, noch nicht verwesende Leichen zulassen (auch Fernkampfvariante); Leichenentnahme begrenzen, damit kein unendlicher Hämogen-Ertrag entsteht. Neue Blutangriffe/Heilung/Schilde/Hediffs noch nicht implementiert.
- AP17.7: alle übrigen Einzelgene und Einzelmechaniken vervollständigen und testen.
- AP17.8: erst danach die drei Archetypen festlegen und implementieren; keine vorsorglichen Archetyp-Defs oder automatischen Sammelgene in AP17.1.
- AP17.9: Gesamtintegration, Laufzeit- und Deinstallationstests.

Quellen: lokal gelesene Superhero Genes – Base 1.7, Workshop 2980061828, NonPowerGeneStuff/SuperGenes.xml und UnsuperGenes.xml sowie SuperHeroGenesBase.xml (Elternwerte); Biotech Capacitor Genes – OP, 2882220355, GeneDefs_Complexity.xml; native RimWorld 1.7 Assembly-CSharp.dll und Core-/Biotech-Defs; Nutzerfestlegungen. VRE – Sanguophage 2963116383, 1.6/Defs/GeneDefs/GeneDefs_Hemogen.xml (LoadFolders v1.7) für die späteren Verbrauchsgene. Vollständige Spieltests mit/ohne VEF, tatsächliche Verletzungsversorgung, native Stun-Effekte, Speichern/Laden und Deinstallation bleiben offen.

## 0.10.0 – AP 17.2: Schadensresistenzen, Immunitäten, Schwächen und Betäubungsschutz

72 eigene Gene insgesamt (45 bisherige, 27 neu). Die bisherigen IDs und Effekte bleiben erhalten; alle neuen Gene sind normale native GeneDefs, ohne persistente Zusatzdaten. Eigene IDs `MH_Damage_<Familie>_<Variante>` und `MH_Stun_Resistance_1`–`_3`. Pro Familie und für die Stun-Stufen jeweils genau eine aktive Variante; unterschiedliche Familien und frühere MH-Gene sind kombinierbar. Der Katalogschalter beeinflusst weiterhin nur die Verteilung, nicht die vorhandenen aktiven Gene.

| Schadensfamilie | Native DamageDefs bzw. Wirkung |
|---|---|
| Feuer | Flame, Burn; zusätzlich Flammability (native Stat-Grenzen gelten). |
| Kälte | Frostbite. Unterkühlung bleibt ein eigener Gesundheitszustand. |
| Explosion | Bomb, BombSuper. |
| Gift | Native toxische Belastung aus Giftgas, Umweltgiften, ToxicBite, ScratchToxic, BulletToxic über ToxicResistance. Keine Änderung des physischen Treffers allein. |
| Säure | AcidBurn. |
| EMP | EMP (native Schadensmenge vor der Stun-Berechnung). |
| Strahl | Beam. Super Durability wirkt unabhängig weiter. |
| Physisch | Cut, Blunt, Crush, Stab, Scratch, Bite, Bullet, Arrow, ArrowHighVelocity, RangedStab sowie physische Treffer von ToxicBite, ScratchToxic, BulletToxic. |

Resistenz ×0,5 / Metabolismus −1; Immunität ×0 / −2 (Strahlimmunität −1 entsprechend zuvor lokal geprüfter Originalreferenz); Schwäche ×4 / +2. Komplexität je 1, Archite 0. Keine Schall- oder Blitzfamilie und keine Phobien. Keine Änderung medizinischer, Bergbau- oder anderer technischer Schadenstypen. Hitzschlag und Unterkühlung sind keine direkten Flame/Burn/Frostbite-Treffer und werden nicht als allgemeine Temperaturimmunität behandelt.

Gift: `DamageEffects` patcht den nativen, finalen `StatExtension.GetStatValue(Thing,StatDef,bool,int)` für den konkreten ToxicResistance-Stat. Native Restbelastung = max(0, 1 − ursprünglicher Widerstand); daraus neuer Widerstand = 1 − Restbelastung × Genfaktor. Die native 1−Stat-Berechnung nutzt diesen Wert bei Gas/Umwelt und vergifteten Waffen. Vollständig vorhandene Immunität durch andere Gene/Ausrüstung bleibt erhalten. Giftimmunität unterbindet auch die native akute Gasexposition über `GasUtility.IsAffectedByExposure`; bei Resistenz und Schwäche bleibt die separate akute Gasdichte-bedingte Seh-/Atemschwächung unverändert. Kein Eingriff in beliebige fremde Hediffs, die den nativen ToxicResistance-Stat umgehen. Der Genbeschreibung ist die operative Wirkung zu entnehmen; reine Stat-UI-Abfragen, die StatExtension umgehen, können weiterhin den ursprünglichen Wert zeigen. Beide Hooks lesen ausschließlich aktive eigene Gene, es werden keine fremden Defs verändert.

EMP: anhand der bereitgestellten 1.7-Assembly überprüft: `Pawn.PreApplyDamage` multipliziert die DamageInfo-Menge mit dem nativen Gene-Faktor, bevor `Pawn_HealthTracker.PreApplyDamage` den StunHandler benachrichtigt. Der StunHandler verwendet für native EMP die Menge ×30, berücksichtigt danach gewöhnliche EMP-Anfälligkeit und Adaption. Kein zweiter EMP-Multiplikator. Eine von Natur aus EMP-unempfindliche Figur bleibt unempfindlich. Stun-Schutz greift anschließend auf die native Dauer.

| Gen | Abbau | Verbleibende Betäubungsdauer | Metabolismus (Arbeitswert) | Komplexität (Arbeitswert) |
|---|---:|---:|---:|---:|
| Stun Resistance I | 2× | 50 % | −1 | 1 |
| Stun Resistance II | 5× | 20 % | −2 | 2 |
| Stun Resistance III | 10× | 10 % | −3 | 3 |

Nur ein gemeinsamer Prefix auf `StunHandler.StunFor` (bestehende AP17.1-Implementierung erweitert). Aktive Super Durability und Super Intelligence halbieren weiterhin je die Dauer; Stufenfaktor wird zusätzlich einmal multipliziert, danach auf volle Ticks aufgerundet. Beispiel: 600 Ticks → 60 mit Stufe III bzw. 15 mit Stufe III und beiden Super-Genen. Positive Dauer bleibt mindestens 1 Tick; negative/0 unverändert. Kein Schutz gegen Stagger oder fremde Bewegungs-/Hediff-Zustände, die keinen nativen Stun auslösen. Keine Änderung bereits laufender Stuns beim Genwechsel.

Vorhandene Spielstände: ausschließlich native Gene-Instanzen, 72 GeneTracker-IDs im Manifest. Neuverteilung von Toxin- bzw. Stun-Genen bei nicht verfügbaren zugehörigen Hooks gesperrt. Normale native Schaden-/Verletzungsfolgen werden bei der Deinstallation nicht rückgängig gemacht. Vorübergehende Stun-Folgen laufen nativ aus. Vollständige Spieltests mit/ohne anderen Gen-Mods und tatsächliche Spielstandentfernung bleiben offen. Icons sind eigene provisorische Symbole.

Quellen: bereitgestellte RimWorld-1.7-Projektdateien Core.zip, Biotech.zip, Royalty.zip (DamageDefs, ToxicResistance, Flammability und Gas-Hediffs); Assembly-CSharp.dll (Pawn.PreApplyDamage, Pawn_GeneTracker.FactorForDamage, Pawn_HealthTracker.PreApplyDamage/PostApplyDamage, StunHandler.Notify_DamageApplied/StunFor, ToxicUtility.DoPawnToxicDamage, GasUtility.PawnGasEffectsTickInterval/IsAffectedByExposure, StatExtension.GetStatValue); Genkatalog 0.4 und frühere lokale Prüfung von Superhero Genes – Base 1.7; Nutzerfestlegungen. Die Referenzwerte der früheren lokalen Workshop-Prüfung können in der aktuellen Cloud-Umgebung nicht erneut direkt abgeglichen werden.

Abnahme AP17.2 (Cloud, bereitgestellte 1.7-Referenzen): .NET-10-Build ohne Fehler/Warnungen, portable Testsuite vollständig bestanden, exakte DamageDef/StatDef/Kategorie-Auflösung gegen die drei Projektarchive, native Konflikte/Registrierung/Cleanup-Prüfungen und Methodensignaturen einschließlich EMP-Aufrufreihenfolge bestanden. Der vollständige native Harmony-Detour-Test konnte in dieser Cloud-Sandbox nicht ausgeführt werden (MonoMod-Linux-Hilfsbibliothek benötigt einen dort fehlenden temporären Systempfad). Deshalb sind tatsächliche Laufzeit-Installation und Live-Spieltests weiterhin offene Abnahmepunkte. Die ZIP enthält die gegen die bereitgestellten 1.7-Assemblies kompilierte universelle .NET-Assembly, keine Linux-spezifische native Bibliothek.

## 0.11.0 – AP 17.3a: Tageszeit, Schmerzen und Ausrüstung

77 eigene Gene (72 bisherige + fünf neue). Die fünf nativen GeneDefs sind unabhängig von SHG, EBSG und VEF, brauchen keine Archetypen und keine eigenen Gene-Klassen oder Hediffs. Genkatalogschalter, Endogenverteiler und Save-Bereinigung unverändert; alle IDs im expliziten GeneTracker-Manifest.

| Gene | Mechanik (Arbeitswerte) | Metabolismus | Komplexität |
|---|---|---:|---:|
| Sunbound | Lokale Kartenzeit 06:00–18:00 ×1,5, übrige Zeit ×0,75 | −2 | 2 |
| Moonbound | Lokale Kartenzeit 18:00–06:00 ×1,5, übrige Zeit ×0,75 | −2 | 2 |
| Painbound | Leistungsfaktor 1 + tatsächlicher Schmerzanteil (0–100 %), also ×1 bis ×2 | −2 | 2 |
| Apparelless | Keine tragbare Kleidung, Rüstung oder Schilde. Körperrüstung scharf/stumpf/Hitze jeweils +100 Prozentpunkte vor weiteren nativen Modifikatoren | +6 | 2 |
| Weaponless | Keine ausgerüsteten Waffen. Nahkampfschaden ×3, Nahkampf-Abklingzeit ×0,2 (80 % kürzer); native Waffen im Inventar sind nur Transport | +4 | 2 |

Sunbound und Moonbound teilen einen Ausschluss-Tag wie das Original; mit Painbound, den Ausrüstungsgenen und anderen MH-Genfamilien kombinierbar. Der Mond ist im Spiel keine separat modellierte Aktivitätsquelle: die Nachtphase dient als Ersatz. Dächer, Fackeln, Lampen und Wetter verändern den Zeitfaktor nicht; außerhalb geladenen Karten ist er neutral. Die tatsächliche Schmerzsumme stammt aus dem nativen HediffSet; Schmerzunterdrückung reduziert auch den Bonus. Keine Unterdrückung des Schmerzes oder der nativen Kampfunfähigkeit.

Der jeweilige Leistungsfaktor multipliziert sich mit anderen aktiven Faktoren aus diesem Paket. Er verändert beim nativen StatExtension-Aufruf MeleeDamageFactor, MoveSpeed, InjuryHealingFactor und WorkSpeedGlobal. AimingDelayFactor, MeleeCooldownFactor und RangedCooldownFactor werden durch den Faktor geteilt. Native Projektilschäden über Projectile.DamageAmount werden am Zeitpunkt der Schadensabfrage anhand des Schützen skaliert (einschließlich nativer Explosivprojektile, nicht beliebiger Mod-Sonderangriffe). Qualitätswürfe mit Pawn-Bezug über QualityUtility.GenerateQualityCreatedByPawn erhalten ab Faktor 1,5 eine Stufe, ab 2,5 zwei Stufen dazu und bei Faktor unter 1 eine Stufe weniger, innerhalb der nativen sieben Qualitätsstufen. Native Qualitätserzeugung und Inspiration laufen vorher. Keine Garantie für abweichende Qualitäts- oder Schadenserzeugung fremder Mods. Reine native Stat-UI-Aufrufe, die StatExtension umgehen, können die unmodifizierte Basis anzeigen. Die drei zeit-/schmerzabhängigen Gene haben keine statischen Bonus-Hediffs, keine periodischen eigenen Statusobjekte und keinen gespeicherten Zustand.

Ausrüstungsverbote: EquipmentUtility.CanEquip und ApparelProperties.PawnCanWear verhindern reguläre Ausrüstung. Direkte native Wear/AddEquipment-Aufrufe werden ebenfalls abgefangen; am Boden oder in einem Container vorhandene Gegenstände bleiben dort, bereits aus einer Quelle entnommene Gegenstände werden ins Inventar bzw. sicher auf die Karte umgeleitet. Bereits ausgerüstete Gegenstände werden bei neu hinzugefügten Genen und im 120-Tick-Intervall über die native Ausrüstungsschnittstelle abgelegt oder ins Inventar transferiert, auch bei maplosen Pawns, soweit ein Inventar verfügbar ist. Keine absichtliche Vernichtung, kein Eingriff in fremde Gene oder Defs, keine Änderung der Daten während Scribe. Wenn keine sichere Ablage möglich ist, bleibt der Gegenstand erhalten; eine spätere Prüfung versucht es erneut. Zwangsausrüstung und Sperren fremder Mods können eigene Umgehungspfade besitzen. Entfernte Ausrüstung wird nach dem Entfernen des Gens nicht automatisch wieder angelegt. Bei fehlgeschlagener Hook-Installation sind alle fünf Gene für neue MH-Verteilung gesperrt; ihre nativen statischen XML-Boni können für bereits vorhandene Gene bestehen bleiben. Vollständige Spieltests mit NPC-Erzeugung, Ausrüstungswechseln, Karawanen, Spielstandwechsel und der Deinstallationsfunktion stehen aus.

Gruppengene (Eviscator/Eviscerator und Groupworker): AP17.3b bleibt ausdrücklich offen. Im aktuellen öffentlichen SHG-1.7-Quellstand und EBSG Lite nicht unter diesen Bezeichnungen auffindbar; keine unbekannten Originalwerte angenommen und keine Platzhalter-Gene verteilt. Die ursprüngliche Mod-Datei bzw. der ursprüngliche Genkatalog ist für die genaue Umsetzung erforderlich. Archetypen wie vereinbart erst nach Fertigstellung der Einzelgene.

Quellen: native RimWorld-1.7-Projektdateien Core.zip, Biotech.zip, Royalty.zip und Assembly-CSharp.dll; öffentlicher Originalquellstand [Superhero Genes Base, Revision 7af20dcc](https://github.com/KonradHeinser/SuperheroGenesBase/tree/7af20dcc6c07265ef0c18c3afc38880a31a5daab), 1.7/Defs/NonPowerGeneStuff/Superflaws.xml (Original Sunbound/Moonbound: Lichtgrenze und Psy-Sensitivität), 1.7/Mods/EBSG/Defs/Flaws.xml (Original Weaponless +4 / Appareless +6 und Einschränkungen), [EBSG Lite, Revision 9d724bb5](https://github.com/KonradHeinser/EBSGLite/tree/9d724bb58a8ddb05292f2c1deaf60befd51d2ed8); Nutzerfestlegungen. Originaldateien wurden lediglich gelesen; eigener Code, eigene IDs, eigene provisorische Symbole. Der lokale Workshop-Ordner auf dem Mac war nicht verfügbar.

Abnahme: Build gegen die bereitgestellten 1.7-Assemblies, portable Testsuite, Signatur- und Manifestprüfung der neun nativen Hooks und Regressionstest AP17.2; vollständige Harmony-Detours und Live-Spieltest weiterhin offen, da der erforderliche temporäre Linux-Systempfad für MonoMod in dieser Cloud-Sandbox nicht verfügbar ist.

## 0.11.1 – AP 17.3b: Gruppengene

79 eigene Gene (77 bisherige + zwei neue). **AP17.3 ist damit vollständig implementiert.** Beide Gene werden mit eigenen stabilen IDs als native Gene gespeichert; keine zusätzliche Hediff-, Framework- oder Mod-Abhängigkeit, keine gespeicherten Zähler. Die bisherigen 77 IDs bleiben unverändert.

| Gen | Originalwert | Metabolismus | Komplexität | Archite |
|---|---|---:|---:|---:|
| Group Worker | 0 Verbündete ×0,8 Arbeitsgeschwindigkeit; 1/2/3+ ×1,10/×1,20/×1,30. Radius strikt unter 15 Feldern. | 0 | 1 | 0 |
| Eviscerator | Je lebendem Feind unter 4,9 Feldern (max. 5): Nahkampftreff- und Nahkampfausweichstat +10 %; Nahkampf-Abklingzeit und Zielzeit −10 %. Bei 5 Gegnern ×1,5 bzw. ×0,5. | 0 | 4 | 2 |

Die installierte UIG-1.7-Genbeschreibung rundet die Eviscerator-Reichweite auf 4 Felder ab, die operative HediffComp-Konfiguration enthält jedoch 4,9. Verwendet wurde der tatsächliche XML-Wert. Beim Group Worker zählt ein anderer lebender humanlike Pawn derselben Fraktion (genau die Faktionsidentität; nicht einfach diplomatisch freundliche Besucher). Eviscerator zählt jedes lebende feindliche Pawn-Wesen, unabhängig von seiner Spezies, auch kampfunfähige Gegner; die Richtung der Feindseligkeitsprüfung entspricht dem Original (Kandidat ist feindlich zum Träger). Keine Sichtlinienbedingung. Die originalen Faktoren betreffen die zugrunde liegenden Stats, keine direkten Prozentpunkte der endgültigen Wahrscheinlichkeit. Beide Gene funktionieren unabhängig voneinander und kombinierbar mit den übrigen MH-Genen.

Umsetzung: ein neuer, geprüfter Harmony-Postfix auf `StatWorker.GetValueUnfinalized(StatRequest,bool)`. Die fünf zugrunde liegenden Stats sind im lokalen Core-Archiv vorhanden und verwenden den nativen StatWorker. Faktor vor der normalen Finalisierung (native Mindestwerte und Stat-Postprocessing bleiben intakt), nicht erneut im bestehenden ConditionalEffects-Hook. Ein nur im Arbeitsspeicher vorhandener Weak-Key-Cache speichert pro Pawn maximal eine Stichprobe aus Tick, Map-ID, Genaktivität und beiden Zählwerten, wird auf Nachfrage höchstens alle 60 Spielticks aktualisiert und bei Map-Wechsel, Zeitrücksprung oder veränderter Genaktivität ungültig. Nur Hauptthread enumeriert die Spawnliste; Hintergrundabfragen nutzen falls vorhanden eine noch gültige Stichprobe. Abweichung vom EBSG-Original bewusst: nur tatsächlich gespawnte Nachbarn werden gezählt, nicht in Behältern oder an anderen ungespawnten Positionen befindliche Figuren, die in der ursprünglichen AllPawns-Liste vorkommen können. Außerhalb einer geladenen Karte keine Gruppenboni oder -abzüge; dadurch keine fortgetragenen alten Konditionseffekte. Bei gleichzeitig aktivem gleichnamigem Originalgen aus exakt dem UIG-Paket wird ausschließlich dessen Wirkung verwendet (kein versehentlicher Doppelbonus). Andere aktive Super-, Schmerz- oder Tageszeit-Gene bleiben kombinierbar. Fehlende Hook-Installation sperrt die beiden eigenen Gene für neue Verteilung. Das vorhandene Deinstallationsmanifest enthält beide als einfache native Gene.

Quellen (lokal, ausschließlich gelesen): Steam Workshop 3476058206 **Unholy Intervention Genes**, Paket `DombieTheZombie.Xenotypes.UIG`, `1.7/Defs/GeneDefs/GeneDefs_Misc.xml` (UI_Group_Worker), `GeneDefs_Archite.xml` (UI_Eviscerator), `1.7/Defs/HediffDefs/Hediffs.xml` (jeweilige operative Stufen und Filter). Steam Workshop 3112549163 **EBSG Framework**, `1.7/Assemblies/EBSGFramework.dll` (HediffComp_SeverityByNearbyPawns.SetSeverity und CheckPawn: 60 Ticks, lebend, Faktion/HostileTo, Distanz strikt kleiner Radius). Lokale RimWorld-1.7-Assembly und Core/Defs.zip (native StatWorker-Methoden und StatDefs). Neue Symbole sind eigene vorläufige Platzhalter; keine Assets der anderen Mods kopiert.

Abnahme auf dem lokalen Apple-Silicon-Mac: vollständiger .NET-10-Build ohne Warnungen/Fehler; portable Testsuite bestanden, einschließlich neuer Gruppen-Stufen, strikter Radien, Kandidatenfilter, Cache-Grenzen, Genkonflikt- und Save-Audit-Prüfungen. Gesamte native Testreihe `Checks/run-ap1211-native.sh` bestanden, inklusive tatsächlicher Harmony-Registrierung AP17.2, AP17.3a und AP17.3b gegen installierte Assemblies sowie NativeGenePersistenceWrite/Read in getrennten Prozessen. Tests sind keine Live-Map-Ausführung; tatsächliche Gruppenveränderungen bei Gameplay, Mod-Konflikte, vollständige Deinstallation inklusive eigenem Genkatalog und Save/Load im gestarteten Spiel bleiben als Ingame-Abnahme offen. Keine Spiel-, Workshop-, Konfigurations- oder Save-Dateien verändert.

Nächster Arbeitsschritt: AP17.4 – Stunner, Porter, Flug sowie deren aktive Fähigkeiten. Die drei Archetypen bleiben bis zur Fertigstellung der Einzelgene zurückgestellt.

## 0.12.0 – AP 17.4a: lokale Stunner-, Porter- und Schwebefähigkeiten

Eigenständige native Gene (85 insgesamt), fünf lokale AbilityDefs und ein entfernbarer zeitlich begrenzter Hediff; insgesamt 91 explizit registrierte eigene Definitionen. Kein SuperHeroGenes-, EBSG- oder UIG-Framework erforderlich. Quelle für die Vergleichswerte: lokal installierte Superhero Genes 1.7, Workshop 2980061828, MiscellaneousPowers-Gene/Ability/Hediff-Defs und SHGPowersBases. Neue IDs, Beschreibungen und vorläufige eigene Symbole. Archetypen werden erst später bearbeitet; lediglich Teleport benötigt Blink.

| Gen | Metabolismus | Funktion |
|---|---:|---|
| Betäubung | −1 | 10 Sekunden Grunddauer (600 Ticks), Resistenzgene wirken; 50 Felder, Sichtlinie, 2500 Ticks Abklingzeit (eine RimWorld-Stunde). |
| Anziehung | −2 | 10-Felder-Radius, 15 Sekunden Grunddauer, 2500 Ticks Abklingzeit. Native GotoMindControlled-Jobs für bewegungsfähige Pawns (auch Verbündete); Stun-Resistenz reduziert Laufdauer. |
| Ausweichaura | −1 | Native temporäre Ausweichsteigerung (Basis ×2, gewichtet mit PawnBeauty); 42 Sekunden bzw. etwa eine Spielstunde und 2500 Ticks Abklingzeit. |
| Blink | −1 | Zufälliges gültiges Ziel 20–30 Felder entfernt, 60 Ticks Abklingzeit. |
| Teleport | −3 | Zielpawn innerhalb eines Feldes, ausgewähltes Ziel innerhalb 50 Feldern ohne Sichtlinie; Tiere nur aus eigener Fraktion, keine Mechs; 625 Ticks Abklingzeit. |
| Schwebeflug | −3 | Bewegung ×1,5, Geländegrundkosten 0 auf der Karte. Keine zusätzliche dauerhafte Fluggesundheitsbedingung. Keine Wanddurchquerung oder Weltreise. |

Automatische Benutzung durch NPC-KI vorläufig deaktiviert; die Gene sind über Genpool-Editor/manuelle Bearbeitung bei aktiviertem Katalog wählbar. Native Definitionen bleiben bei ausgeschaltetem Katalog für bestehende Spielstände vorhanden. Der aktive Schwebeflug ist wie die ursprüngliche lokale Bewegungseigenschaft ein Bewegungseffekt, keine dauerhaft animierte Flugform.

Sicherheitsgrenze: Die native Bereinigung akzeptiert nur die ausdrücklich registrierten, exakt typgeprüften lokalen Komponenten; fremde oder veränderte Komponenten, tote Träger mit Fähigkeiten und laufende native Pre-Cast-Callbacks blockieren die Bereinigung wie bisher. Die native Anziehungsbewegung und der native Stun enthalten keine eigenen Def-Referenzen und enden zeitlich von selbst; vor der Deinstallationsvorbereitung alle laufenden kurzen Effekte auslaufen lassen. Der eigene Ausweich-Hediff besitzt den expliziten HealthTracker-Entfernungspfad. Der kontrollierte Cleanup bleibt zwingend, gefolgt von einem separaten Save und Validierung. Eine vollständige Live-Spiel-Abnahme ist noch offen.

AP17.4b offen: Gate (10-Felder-Gruppe, 1250 Ticks), Rift (200-Felder-Gruppe, 10000 Ticks) sowie echte Weltflugfähigkeit (Reichweite 4 × MoveSpeed, 1250 Ticks). Diese Welttransporte benötigen einen separaten sicheren Lebenszyklus für die transportierten Pawns, Transitobjekte, Save/Load und Deinstallation. Keinen unfertigen Welttargeter registriert.

## 0.12.1 – AP 17.4b: Gate, Rift und Weltflug

AP17.4a ist nach erneuter Verbindung abgeschlossen und technisch geprüft. Alle lokalen Fähigkeiten verwenden den nativen Core-Job `CastAbilityOnThing` statt eines möglicherweise fremden JobDefs. Der eigene Katalog umfasst jetzt 87 Gene (zuvor 85), acht AbilityDefs und einen zeitlich begrenzten Hediff, zusammen 96 stabile registrierte Definitionen.

| Gen | Metabolismus | Weltfähigkeit |
|---|---:|---|
| Teleportationstor | −5 | Blink als Voraussetzung; Radius 10 Felder, 2 s native Aufwärmzeit und 1250 Ticks Abklingzeit. |
| Dimensionsriss | −7 | Blink als Voraussetzung; Radius 200 Felder, 5 s native Aufwärmzeit und 10000 Ticks Abklingzeit. |
| Schwebeflug / Weltflug | −3 (unverändert) | Bewegung ×1,5 und Geländegrundkosten 0 wie bisher; Weltflug-Reichweite 4 × aktuelle Bewegungsgeschwindigkeit, 1250 Ticks Abklingzeit. |

Weltreise ist auf Spielerkolonisten mit aktivem Gen beschränkt; keine autonome Welt-KI. Auf einer Karte werden für Gate/Rift lebende Pawns im Radius gesammelt, auch fremde/feindliche Personen, Tiere nur aus der eigenen Fraktion und bei passendem Zielbiom. Auf der Weltkarte reist die bestehende Karawane als Ganzes. Für Weltflug reist von einer Karte nur der Anwender, aus einer Karawane die ganze Gruppe. Die Bestätigung warnt vor Gruppentransport, nativen Gefangenenregeln und abgelegten Gegenständen.

**Architektur:** Aktive Weltfähigkeiten sind native `Ability`-Instanzen ohne eigene Komponenten, mit explizitem Cleanup-Eintrag. Targeter prüft aktives Gen, Quelle, Ziel, Layer, Passierbarkeit und Flugradius. Die Zielprüfung ist ohne Mutation. Bei Aktivierung wird die Gruppe erneut geprüft. Getragene Gegenstände/Pawns werden auf der Ursprungskarte mit der nativen CarryTracker-Methode abgelegt, weil `Pawn.ExitMap` getragene Gegenstände sonst zerstören kann; freigelassene Pawns im Radius werden erneut berücksichtigt. Inventar und Ausrüstung werden nicht entfernt. Gate/Rift bilden eine native Karawane über `CaravanExitMapUtility`, verschieben deren Tile und beenden den alten Pfad per `Notify_Teleported`. An einer bereits geladenen Spielerheimat erfolgt der native Karteneintritt; andere Ziele werden über normale Karawanenmenüs betreten. Eine bereits am Ziel befindliche Karawane wird nicht automatisch zusammengelegt (manuelle native Zusammenlegung).

Weltflug benutzt `WorldObjectDefOf.TravellingTransporters`, `ActiveTransporterInfo` und `TransportersArrivalAction_FormCaravan` – alles native Klassen/Defs. Die vorhandenen Pawns werden ohne Kopie und mit ihrem Inventar in den nativen Container übertragen. Ein leerer Ausgangs-Caravan wird erst nach vollständiger Übertragung entfernt. Beim Ziel entsteht eine gewöhnliche Karawane; native Fluggeschwindigkeit und Darstellung des Welttransporters sind nicht SHG-spezifisch. Bei einer fehlgeschlagenen Übertragung bestmöglich Rückführung in die Ausgangskarawane, keine Vernichtung eines Transporters mit Inhalt; im Ausnahmefall bleiben native Reiseobjekte erhalten und der Log meldet den Fehler. Ein nativer laufender Flug enthält keine modeigene Weltobjekt-, Container- oder Ankunftsklasse. Gene, native Fähigkeiten und der Ausweich-Hediff sind selbst weiterhin vor Mod-Entfernung zu bereinigen.

Sicherheitsbedingte Abweichungen von der Referenz: gleiche normale Oberflächenebene, betretbare Ursprung- und Zielkachel, keine Orbit-/Vakuum- oder Shuttle-Karawanen; automatische direkte Kartenlandung nur in bereits geladener Spielerheimat für Gate/Rift. Feindliche Siedlungen und andere Sites werden über native Karawanenoptionen betreten. Weltflug landet bewusst als native Karawane statt mit einer eigenen Flug-Skyfaller-Klasse. Diese Beschränkungen vermeiden unbelegte Sonderfälle in Karten- und Weltobjektgenerierung. Keine Archetypen hinzugefügt.

Quelle: eigener Vergleich der lokal installierten Superhero Genes 1.7 (Workshop 2980061828) mit nativen Methoden/Defs der lokalen RimWorld 1.7-Installation. Eigenständige Implementierung, keine SHG-DLL oder SHG-Assets verteilt. Eine Live-Spielprüfung mit Karte, Karawane, Flug unterwegs, Save/Load während Transit und Deinstallation bleibt separat erforderlich; von Tests außerhalb des Spielprozesses lässt sich keine vollständige Spielstandgarantie ableiten.

Technische Abnahme AP17.4b: .NET-10-Release-Build auf Apple Silicon (0 Warnungen, 0 Fehler), vollständige portable Testsuite und `Checks/run-ap1211-native.sh` bestanden. Darin auch die expliziten 96 Cleanup-Routen, native Ability-Komponenten, Ability-Abbau vor/nach lazy Cache, WorldAbility-Whitelist, die vier globalen Harmony-Hooks, native Transittypen und ein synthetischer gespeicherter Transitfall. Alle XML-Dateien geöffnet, 87/8/1 eindeutige eigene IDs gezählt; die verwendeten JobDefs im nativen Core-Archiv bestätigt. Spiel-, Workshop-, Konfigurations- und Save-Dateien nur gelesen.

## 0.12.2 – AP 17.4c: Nachprüfung und Korrekturen

Die Nachprüfung der lokal installierten RimWorld-1.7-Assembly hat einen echten Fehler in 0.12.1 ergeben: `Pawn.IsColonistPlayerControlled` prüft zuerst `Spawned`. Diese Eigenschaft darf daher nicht als allgemeine Voraussetzung für Gate, Rift oder Weltflug genutzt werden; sie ist in einer bestehenden Karawane immer falsch. Die Zielvalidierung unterscheidet nun gespawnte Spielerkolonisten von tatsächlichen Mitgliedern gespawnter, spielergesteuerter Karawanen. Für beide gilt zusätzlich die native `CaravanUtility.IsOwner`-Prüfung; dadurch können keine führungslosen Karawanen aus einem ungeeigneten Anwender erzeugt werden. Bewusst ausgeschlossen sind nicht berechtigte Träger, z. B. Gefangene, und Shuttle-Karawanen. Fehler in der Zielabfrage blockieren die Aktivierung statt den Targeter mit Exceptions zu unterbrechen.

Der Weltflug hängt den leeren `ActiveTransporterInfo`-Container über `TravellingTransporters.AddTransporter` an den nativen, registrierten Welttransporter an, **bevor** Pawns das Quellobjekt verlassen. Damit sind der native Parent und `savePawnsWithReferenceMode` bereits gesetzt. Der Anwender wird zuletzt übergeben und bei Rückführung zuerst berücksichtigt; es werden nur tatsächliche Pawn-Instanzen übergeben, keine Kopien erstellt. Die Integrität der gesamten Liste und des World-Pawn-Verzeichnisses wird geprüft. Bei Problemen bleibt das native Objekt erhalten, solange es Inhalt besitzt. Falls die Rückführung nur teilweise gelingt, versucht die native `TransportersArrivalAction_GiveToCaravan`, die übrigen Pawns an die Ausgangskarawane zurückzubringen. Bei Störungen durch fremde Hooks ist keine absolute Wiederherstellungsgarantie möglich. Genwerte, 87 Gen-IDs, acht AbilityDefs, ein Hediff und 96 Cleanup-Einträge unverändert.

Abnahme: vollständiger lokaler Release-Build (0 Warnungen, 0 Fehler), portable Tests und `Checks/run-ap1211-native.sh` bestanden. Neuer Test führt die tatsächliche native Off-map-Eigenschaft aus, prüft 256 Kombinationen der Zielträgerregeln, registriert einen leeren nativen Transportcontainer und kontrolliert dessen Parent, Referenz-Speichermodus und Cleanup-Sichtbarkeit; synthetischer Spielstand mit Transit-Pawn-Referenz wird ebenfalls korrekt erfasst. Der native World-Cast-Jobtyp und die Harmony-Registrierung sind verifiziert. Kein Live-Map-/Reise-/Save-Load-Test: im gelesenen lokalen ModsConfig.xml ist `mh.pawngenetics` nicht aktiv, und Player.log zeigt keinen entsprechenden aktuellen Start. Vor einer produktiven Nutzung in separatem Testspiel Gate/Rift von Karte und bestehender Karawane aus prüfen, Weltflug unterwegs speichern und laden, Ankunft abwarten, dann kontrollierte Bereinigung und erneutes Laden ohne Mod. Keine lokalen Spiel-, Workshop-, Konfigurations- oder Save-Dateien verändert.
