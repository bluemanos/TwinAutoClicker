# TwinAutoClicker

Auto clicker dla Windows 10 z dwoma niezależnymi profilami, każdy pod własnym klawiszem. Profile mogą działać jednocześnie.

![Okno programu z profilami A i B](docs/screenshots/main-window.png)

## Uruchomienie

Pobierz `TwinAutoClicker.exe` z zakładki **Releases** albo z artefaktów ostatniego przebiegu w **Actions**. Program nie wymaga instalacji: korzysta z .NET Framework 4.8, który jest częścią Windows 10 od wersji 1903.

Plik nie jest podpisany cyfrowo, więc SmartScreen może przy pierwszym uruchomieniu pokazać ostrzeżenie.

## Obsługa

Klawisz **F6** włącza i wyłącza profil A, a **F7** profil B, także gdy okno programu jest w tle. Podczas klikania ustawienia danego profilu są zablokowane.

| Ustawienie | Znaczenie |
|---|---|
| Start / stop key | Kliknij przycisk i wciśnij nowy klawisz, także z Ctrl, Alt lub Shift. Esc anuluje. |
| Enabled | Odznacz, aby wyłączyć profil. Jego klawisz jest wtedy wolny i działa normalnie w innych programach. |
| Click interval | Odstęp między kliknięciami. *Random offset* dodaje do niego losową wartość z zakresu ± podanej liczby ms. Najkrótszy odstęp to 1 ms. **Same zera oznaczają, że przycisk myszy jest cały czas wciśnięty**, aż do ponownego wciśnięcia klawisza. Losowy odstęp i typ kliknięcia nie mają wtedy znaczenia. |
| Click position | Bieżąca pozycja kursora albo stały punkt, który można wskazać przyciskiem *Pick…*. *Random offset* przesuwa każde kliknięcie losowo o maksymalnie ± podaną liczbę pikseli w obu osiach. |
| Click options | Przycisk myszy oraz kliknięcie pojedyncze lub podwójne. |

Profil A w trakcie klikania:

![Profil A działa, jego ustawienia są zablokowane](docs/screenshots/running.png)

Profil A trzyma wciśnięty przycisk, bo jego interwał to zero:

![Profil A przytrzymuje przycisk myszy](docs/screenshots/holding.png)

Profil B wyłączony, F7 jest wolny dla innych programów:

![Profil B jest wyłączony](docs/screenshots/disabled.png)

Wybór nowego klawisza dla profilu A:

![Przycisk czeka na wciśnięcie nowego klawisza](docs/screenshots/choosing-key.png)

Ustawienia zapisują się automatycznie w `%AppData%\TwinAutoClicker\settings.json`. Inny plik można wskazać parametrem `--settings ścieżka`.

Aby klikać w programach uruchomionych jako administrator, uruchom TwinAutoClicker także jako administrator.

## Budowanie

```
dotnet build TwinAutoClicker.sln -c Release
dotnet test tests/TwinAutoClicker.Tests -c Release
```

Workflow [build.yml](.github/workflows/build.yml) robi to samo na Windows, a potem uruchamia gotowy program, wciska jego klawisze i sprawdza, czy kliknięcia docierają do okna testowego. Zrzuty ekranu z tego testu są w artefakcie `smoke-test`.

## Wydanie

Wypchnięcie tagu, na przykład `v0.1.0`, tworzy GitHub Release z gotowym plikiem `.exe`.
