ArbeitszeitTests.Alle();
SnippetTests.Alle();
Console.WriteLine($"{Pruefe.Anzahl - Pruefe.Fehler} von {Pruefe.Anzahl} Prüfungen bestanden.");
return Pruefe.Fehler == 0 ? 0 : 1;
