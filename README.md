# MH Pawn Genetics

Eigenständiger Prototyp für RimWorld 1.7 mit Biotech und Harmony. In den Mod-Optionen aktivieren. Der Testpool verteilt zusätzliche Endogene an neu generierte menschliche Pawns. Bestehende Spielstände vor Tests sichern. Den alten MH Random Pawn Genetics deaktivieren.

## Entwicklung

Mit .NET 10 über `dotnet run --project Tests` die Auswahl testen. Für den vollständigen Build `bash build.sh` auf dem Mac ausführen. RW verweist auf den Ordner mit Assembly-CSharp.dll und UnityStubs.dll, HARMONY auf den Ordner mit 0Harmony.dll. Standardpfade für Steam auf macOS sind voreingestellt. Nur den Ordner MH_Pawn_Genetics mit kompilierter DLL installieren.

Spielbibliotheken sind nicht enthalten. Ein Spieltest steht aus.
