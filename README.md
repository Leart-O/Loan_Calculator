# Kalkulatori i Kredisë (Loan Calculator) v2.0

Aplikacion konsole në .NET 8 me ndërfaqe moderne ([Spectre.Console](https://spectreconsole.net)): menu me shigjeta, tabela, grafikë dhe ruajtje e të dhënave.

## Funksionet

**Përdoruesi**
- Krijim llogarie (me pyetje sigurie), hyrje, rikuperim i fjalëkalimit
- Llogaritje e këstit mujor, interesit total dhe totalit për t'u paguar (edhe me 0% interes)
- Plani vjetor (me grafik) dhe plani mujor i amortizimit
- Konvertim në USD, GBP, CHF, ALL, MKD
- Ruajtje, ndryshim, riemërtim dhe fshirje e kredive
- Llogaritje e shpejtë pa llogari

**Administratori** (hyrja e paracaktuar: `admin` / `admin`; aplikacioni ju fton ta ndryshoni)
- Lista e përdoruesve dhe e kredive të tyre, statistika
- Riemërtim, rivendosje fjalëkalimi, ndryshim i të dhënave të kredisë
- Fshirje përdoruesi, ndryshim i kurseve të këmbimit

## Nisja

```powershell
dotnet run --project Loan_Calculator
```

Të dhënat ruhen te `%APPDATA%\LoanCalculator\data.json` (fjalëkalimet ruhen të enkriptuara me PBKDF2).
Për një skedar tjetër: `dotnet run --project Loan_Calculator -- --data rruga\data.json`.

## Testet

```powershell
dotnet test
```
