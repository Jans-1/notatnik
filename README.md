# Notatnik (Zadanie 3.2)

Aplikacja notatnika w Avalonia (.NET) zapisująca wpisy do pliku `notatki.md` w formacie z rundy 4 (najnowsza notatka na górze, kodowanie UTF-8 z polskimi znakami, bezpieczne zapisywanie wielu kolejnych wpisów) oraz z obsługą błędów zapisu dopisaną własną ręką (`try`/`catch` i `StatusText` w `MainWindow.axaml` / `MainWindow.axaml.cs`).

## Porównanie rund (`rundy/`)

We wszystkich rundach zapisywałem te same dwie notatki testowe: `Plan na weekend — nauka` (jednolinijkowa z myślnikiem w tytule) oraz `Zakupy na piątek` (wielolinijkowa z polskimi znakami).

- **`rundy/runda-1.md`** (sama prośba, zero-shot) — model wybrał własny format `notes.json` w katalogu uruchomieniowym, dopisywał wpisy na końcu zamiast na górze, a domyślna serializacja `System.Text.Json` zamieniła polskie znaki na sekwencje typu `\u0105` i `\u0142`.
- **`rundy/runda-2.md`** (opis formatu słowami) — plik trafił do `notatki.md` w folderze projektu, polskie znaki były poprawne i najnowsza notatka była na górze, ale model dodał sekundy w godzinie (`HH:mm:ss`), użył zwykłego myślnika `-` zamiast półpauzy `—` i wstawił linię `---` między wpisami.
- **`rundy/runda-3.md`** (jeden przykład, one-shot) — zniknęły sekundy, pojawiła się półpauza `—` i pojedyncza pusta linia między notatkami, ale parser rozdzielał nagłówek przez `Split(" — ")` bez limitu części i przy ponownym wczytaniu uciął końcówkę tytułu `Plan na weekend — nauka` do `Plan na weekend`.
- **`rundy/runda-4.md`** (trzy różne przykłady, few-shot) — format zgadzał się co do znaku, pełny tytuł z myślnikiem i treść wielolinijkowa przetrwały ponowne wczytanie, a po dopisaniu pięciu notatek w `notatki.md` wszystkie pięć wpisów zostało na miejscu w kolejności od najnowszego.
- **`rundy/runda-5.md`** (meta-prompt — prośba poprawiona przez model) — plik był czytelny i po polsku, ale model dopisał wymagania, których nie zamawiałem: nagłówek `# Moje notatki`, pola `- **Data:**` i `- **ID:**` oraz separatory `---`.

## Powtórka rundy 2 (`rundy/runda-2-powtorka.md`)

Powtórzyłem rundę 2 bez żadnej zmiany w treści prośby. W porównaniu z pierwszym uruchomieniem (`rundy/runda-2.md`) powtórka różni się kilkoma szczegółami: tym razem model pominął sekundy w dacie (`HH:mm`), użył poprawnej półpauzy `—` zamiast `-` i nie wstawił linii `---`, ale sam z siebie dopisał nagłówek `# Notatki` na górze pliku oraz wstawił dwie puste linie między wpisami zamiast jednej.

Znaczna część drobnych różnic między rundami 2 i 3 (takich jak obecność sekund, rodzaj myślnika czy dodatkowe separatory) mogła więc wynikać po prostu z niedeterminizmu modelu przy niedoprecyzowanej prośbie, a dopiero trzy zróżnicowane przykłady z rundy 4 ustabilizowały format i przypadki brzegowe.

## Rada z dokumentacji producenta modelu

- **Źródło:** Google Gemini API — *Prompt design strategies*: https://ai.google.dev/gemini-api/docs/prompting-strategies
- **Data odczytania:** 2026-11-29
- **Rada (nieomawiana na lekcji):** używanie spójnej struktury i wyraźnych separatorów (np. tagów XML typu `<zadanie>`, `<format>`, `<przyklady>`) do oddzielenia poleceń od przykładów i danych wejściowych.
- **Co zrobiła z moim notatnikiem:** oddzielenie wzoru w Markdownie tagami `<przyklady>` sprawiło, że model nie potraktował nagłówków `##` z przykładu jako sekcji samego promptu i czysto odtworzył docelową strukturę `notatki.md` bez dopisywania zbędnego nagłówka `# Notatki`.

## Własną ręką: obsługa błędu zapisu

Przed dodaniem `try`/`catch` ustawiłem plikowi `notatki.md` atrybut „Tylko do odczytu” we Właściwościach w Windowsie i kliknąłem „Zapisz” — aplikacja od razu zamknęła się bez komunikatu (nieobsłużony wyjątek `UnauthorizedAccessException`).

Dopisanie `<TextBlock Grid.Row="5" Name="StatusText" TextWrapping="Wrap" />` w `MainWindow.axaml` i otoczenie `File.WriteAllText` blokiem `try`/`catch` w `MainWindow.axaml.cs` zajęło ok. 15 minut (razem z ponownym testem pliku tylko do odczytu i zdjęciem atrybutu). Najtrudniejsze było dopilnowanie, żeby w `Grid.RowDefinitions` dodać nowy wiersz dla `StatusText` oraz żeby po nieudanym zapisie cofnąć nieudany wpis z listy `_notes` i nie wyczyścić pól formularza.
