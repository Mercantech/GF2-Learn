---
title: "Tekst og strenge"
order: 10
difficulty: begynder
category: strings
related_pensum: [02-variabler-og-datatyper, 07-datastrukturer]
kompetencemaal:
  - "Kan bruge Length, ToUpper, ToLower og Trim på strenge"
  - "Kan søge i tekst med Contains, StartsWith og IndexOf"
  - "Kan dele og sammensætte tekst med Split og Substring"
  - "Kan lave simpel validering af brugerinput"
---

## Tekstens længde og bogstaver

:::exercise level="begynder"
Læs en tekst. Udskriv længden, teksten med store bogstaver og teksten med små bogstaver på hver sin linje.
:::

:::code-playground
```csharp
// gf2-input: Hej Verden
string text = Console.ReadLine() ?? "";
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: Hej Verden
string text = Console.ReadLine() ?? "";
Console.WriteLine(text.Length);
Console.WriteLine(text.ToUpper());
Console.WriteLine(text.ToLower());
```
:::

:::feedback
tip: Length er en egenskab. ToUpper og ToLower er metoder, der giver dig en ny tekst.
test: Prøv Hej. Du skal få 3, HEJ og hej på tre linjer.
output: 10\nHEJ VERDEN\nhej verden
:::

## Find tegn i teksten

:::exercise level="begynder"
Tjek med `Contains`, om teksten indeholder `C#`, og med `StartsWith`, om den begynder med `GF`. Svar `Ja` eller `Nej` på to separate linjer.
:::

:::code-playground
```csharp
// gf2-input: GF2 lærer C# og Git
string text = Console.ReadLine() ?? "";
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: GF2 lærer C# og Git
string text = Console.ReadLine() ?? "";
Console.WriteLine(text.Contains("C#") ? "Ja" : "Nej");
Console.WriteLine(text.StartsWith("GF") ? "Ja" : "Nej");
```
:::

:::feedback
tip: Lav to uafhængige tjek. Begge kan være sande på én gang.
test: Prøv »C# på GF2«. Svarene skal være Ja og Nej.
output: Ja\nJa
:::

## Hent begyndelsen og slutningen

:::exercise level="begynder"
Brug `Substring` på en tekst med mindst fire tegn. Udskriv de første tre tegn og de sidste fire på hver sin linje.
:::

:::code-playground
```csharp
// gf2-input: Programmering
string text = Console.ReadLine() ?? "";
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: Programmering
string text = Console.ReadLine() ?? "";
if (text.Length < 4)
    Console.WriteLine("Skriv mindst fire tegn.");
else
{
    Console.WriteLine(text.Substring(0, 3));
    Console.WriteLine(text.Substring(text.Length - 4));
}
```
:::

:::feedback
tip: Første tegn har indeks 0. Tæl fire pladser tilbage fra tekstens længde for at finde den sidste del.
test: Med ABCDEFG skal du få ABC og DEFG.
output: Pro\nring
:::

## Del en navneliste

:::exercise level="begynder"
Læs en linje med navne adskilt af kommaer. Brug `Split`, og udskriv ét navn pr. linje uden mellemrum i kanterne.
:::

:::code-playground
```csharp
// gf2-input: names: Anna,Bo,Clara
string names = Console.ReadLine() ?? "";
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: names: Anna,Bo,Clara
string names = Console.ReadLine() ?? "";
foreach (string name in names.Split(','))
    Console.WriteLine(name.Trim());
```
:::

:::feedback
tip: Brug en løkke til at behandle ét navn ad gangen. Trim fjerner mellemrum omkring navnet.
test: Prøv »Ida, Bo«. Der skal stå Ida og Bo på hver sin linje uden indryk.
output: Anna\nBo\nClara
:::

## Erstat alle mellemrum

:::exercise level="begynder"
Brug `Replace` til at erstatte hvert mellemrum med `_`. Udskriv den nye tekst.
:::

:::code-playground
```csharp
// gf2-input: GF2 Learn platform
string text = Console.ReadLine() ?? "";
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: GF2 Learn platform
string text = Console.ReadLine() ?? "";
Console.WriteLine(text.Replace(" ", "_"));
```
:::

:::feedback
tip: Den oprindelige tekst ændrer sig ikke. Brug den værdi, Replace giver tilbage.
test: Prøv to mellemrum mellem A og B. Du skal få A__B.
output: GF2_Learn_platform
:::

## Fjern mellemrum i kanterne

:::exercise level="begynder"
Fjern mellemrum før og efter teksten med `Trim()`. Udskriv resultatet mellem to apostroffer, så du kan se, om der er mellemrum tilbage.
:::

:::code-playground
```csharp
// gf2-input: "   Hej   "
string text = Console.ReadLine() ?? "";
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: "   Hej   "
string text = Console.ReadLine() ?? "";
Console.WriteLine($"'{text.Trim()}'");
```
:::

:::feedback
tip: Behold anførselstegnene om testinputtet, så mellemrummene kommer med ind i programmet.
test: Prøv "  Hej med dig  ". Du skal få 'Hej med dig'.
output: 'Hej'
:::

## Tæl både a og A

:::exercise level="begynder"
Tæl alle små `a` og store `A` i teksten. Udskriv kun det samlede antal.
:::

:::code-playground
```csharp
// gf2-input: Abrakadabra
string text = Console.ReadLine() ?? "";
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: Abrakadabra
string text = Console.ReadLine() ?? "";
int count = 0;
foreach (char letter in text.ToLower())
{
    if (letter == 'a')
        count++;
}
Console.WriteLine(count);
```
:::

:::feedback
tip: Gør hele teksten til små bogstaver, før du sammenligner ét tegn ad gangen.
test: Prøv Ananas. Du skal få 3.
output: 5
:::

## Tjek en e-mailadresse

:::exercise level="begynder"
Brug `IndexOf` til at finde `@` efter mindst ét tegn og et punktum efter `@`. Udskriv `Gyldig` eller `Ugyldig` efter de to regler.
:::

:::code-playground
```csharp
// gf2-input: elev@skole.dk
string email = Console.ReadLine() ?? "";
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: elev@skole.dk
string email = Console.ReadLine() ?? "";
int atIndex = email.IndexOf('@');
bool isValid = atIndex > 0 && email.IndexOf('.', atIndex + 1) > atIndex;
Console.WriteLine(isValid ? "Gyldig" : "Ugyldig");
```
:::

:::feedback
tip: IndexOf giver -1, når tegnet mangler. Start søgningen efter punktummet lige efter @.
test: Prøv elev.test@skole. Resultatet skal være Ugyldig, fordi punktummet står før @.
output: Gyldig
:::
