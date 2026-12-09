; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
GGS012 | GroveGames.Serialization | Error | SchemaDiagnostics
GGS013 | GroveGames.Serialization | Warning | SchemaDiagnostics

### Removed Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
GGS005 | GroveGames.Serialization | Error | SchemaDiagnostics
GGS007 | GroveGames.Serialization | Error | SchemaDiagnostics

### Changed Rules

Rule ID | New Category | New Severity | Old Category | Old Severity | Notes
--------|--------------|--------------|--------------|--------------|-------
GGS004 | GroveGames.Serialization | Warning | GroveGames.Serialization | Info | SchemaDiagnostics
