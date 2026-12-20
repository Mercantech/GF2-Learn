---
title: "Variabler"
order: 1
difficulty: begynder
category: grundlaeg
related_pensum: [02-variabler-og-datatyper]
kompetencemaal:
  - "Kan erklære og bruge grundlæggende datatyper (int, double, string, bool, float, char, decimal)"
  - "Kan tildele værdier til variabler og udskrive dem"
  - "Kan samle tekst med strenginterpolation"
---

## Et heltal med int

:::exercise level="begynder"

Gem tallet 10 i en `int`-variabel, og udskriv variablen.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
int number = 10;
Console.WriteLine(number);
```

:::

:::feedback
tip: Giv variablen et navn. Skriv navnet uden anførselstegn i Console.WriteLine().
test: Skift værdien til 12. Nu skal der stå 12.
output: 10
:::

## Et decimaltal med double

:::exercise level="begynder"

Gem 5,25 i en `double`-variabel, og udskriv den.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
double number = 5.25;
Console.WriteLine(number);
```

:::

:::feedback
tip: Brug punktum mellem heltallet og decimalerne i C#.
test: Prøv 2.5. Værdien skal nu være 2,5.
output: 5.25
:::

## En hilsen med string

:::exercise level="begynder"

Gem `Hello, World!` i en `string`-variabel, og udskriv den.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
string greeting = "Hello, World!";
Console.WriteLine(greeting);
```

:::

:::feedback
tip: Sæt dobbelte anførselstegn omkring hele teksten, også udråbstegnet.
test: Skift teksten til »Hej!«. Der skal stå Hej! uden anførselstegn.
output: Hello, World!
:::

## Sandt eller falsk med bool

:::exercise level="begynder"

Gem `true` eller `false` i en `bool`-variabel, og udskriv den.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
bool isActive = true;
Console.WriteLine(isActive);
```

:::

:::feedback
tip: Skriv værdien med små bogstaver og uden anførselstegn.
test: Skift til den modsatte værdi. Skifter udskriften også?
:::

## Sæt to tekster sammen

:::exercise level="begynder"

Gem `"Hello, "` og `"World!"` i hver sin `string`. Udskriv dem på én linje med strenginterpolation.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
string firstPart = "Hello, ";
string secondPart = "World!";
Console.WriteLine($"{firstPart}{secondPart}");
```

:::

:::feedback
tip: Sæt $ foran det første anførselstegn i udskriften, og brug { } omkring hvert variabelnavn.
test: Erstat »World!« med »Ada!«. Du skal få Hello, Ada!
output: Hello, World!
:::

## Find den rigtige rækkefølge

:::exercise level="begynder"

Brug alle fire variabler og strenginterpolation til at udskrive `Hej med dig!`.

:::

:::code-playground
```csharp
string part1 = "Hej";
string part4 = "med";
string part3 = "dig";
string part2 = "!";

// Skriv din kode her
```
:::

:::solution

```csharp
string part1 = "Hej";
string part4 = "med";
string part3 = "dig";
string part2 = "!";

Console.WriteLine($"{part1} {part4} {part3}{part2}");
```

:::

:::feedback
tip: Brug ordene til at finde rækkefølgen. Sæt kun mellemrum mellem ordene.
test: Skift part3 til jer. Der skal stå Hej med jer!
output: Hej med dig!
:::

## Et decimaltal med float

:::exercise level="begynder"

Gem 3,14 i en `float`-variabel, og udskriv den.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
float pi = 3.14f;
Console.WriteLine(pi);
```

:::

:::feedback
tip: Skriv et lille f lige efter tallet, så C# læser det som en float.
test: Prøv 1.5f. Værdien skal nu være 1,5.
output: 3.14
:::

## Ét tegn med char

:::exercise level="begynder"

Gem det store bogstav A i en `char`-variabel, og udskriv den.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
char letter = 'A';
Console.WriteLine(letter);
```

:::

:::feedback
tip: Brug enkelte anførselstegn omkring ét tegn.
test: Skift A til Ø. Konsollen skal vise Ø.
output: A
:::

## Et beløb med decimal

:::exercise level="begynder"

Gem beløbet 100,5 i en `decimal`-variabel, og udskriv den.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
decimal price = 100.5m;
Console.WriteLine(price);
```

:::

:::feedback
tip: Sæt et lille m lige efter tallet, så C# læser det som en decimal.
test: Prøv 19.95m. Beløbet skal være 19,95.
output: 100.5
:::

:::git-step
commit: "feat: opgaver kapitel 1 variabler"
branch: main
:::

:::related-pensum
- 02-variabler-og-datatyper
:::
