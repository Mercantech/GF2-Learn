---
title: "Betingelser"
order: 3
difficulty: begynder
category: logik
related_pensum: [04-betingelser]
kompetencemaal:
  - "Kan styre et program med if, else if og else"
  - "Kan vælge mellem switch og den ternære operator (? :)"
  - "Kan kombinere betingelser med brugerinput i små programmer"
---

## Er du fyldt 18?

:::exercise level="begynder"

Brug `if` og `else` til at vise `18 eller derover` eller `Under 18`. Brug `age` i koden, eller læs alderen med `Console.ReadLine()`.

:::

:::code-playground
```csharp
int age = 20;

// Skriv din kode her
```
:::

:::solution

```csharp
int age = 20;

if (age >= 18)
    Console.WriteLine("18 eller derover");
else
    Console.WriteLine("Under 18");
```

:::

:::feedback
tip: Overvej, hvilken af de to grupper en 18-årig hører til.
test: Prøv 17 og 18. Kun 17 skal give Under 18.
output: 18 eller derover
:::

## Lige eller ulige med if

:::exercise level="begynder"

Brug `if` og `else` til at udskrive `Lige` eller `Ulige` for tallet i `number`.

:::

:::code-playground
```csharp
int number = 7;

// Skriv din kode her
```
:::

:::solution

```csharp
int number = 7;

if (number % 2 == 0)
    Console.WriteLine("Lige");
else
    Console.WriteLine("Ulige");
```

:::

:::feedback
tip: Operatoren % giver resten efter division. Hvilken rest får du, når du deler et lige tal med 2?
test: Prøv 0. Du skal få Lige.
output: Ulige
:::

## Lige eller ulige med switch

:::exercise level="begynder"

Brug `switch` til at udskrive `Lige` eller `Ulige` for tallet i `number`.

:::

:::code-playground
```csharp
int number = 8;

// Skriv din kode her
```
:::

:::solution

```csharp
int number = 8;

switch (number % 2)
{
    case 0:
        Console.WriteLine("Lige");
        break;
    default:
        Console.WriteLine("Ulige");
        break;
}
```

:::

:::feedback
tip: Undersøg resten ved division med 2. Brug default til de rester, der er forskellige fra nul.
test: Prøv -3. Du skal få Ulige.
output: Lige
:::

## Lige eller ulige på én linje

:::exercise level="begynder"

Vælg mellem `Lige` og `Ulige` med den ternære operator `? :`. Udskriv resultatet for `number`.

:::

:::code-playground
```csharp
int number = 5;

// Skriv din kode her
```
:::

:::solution

```csharp
int number = 5;

string result = number % 2 == 0 ? "Lige" : "Ulige";
Console.WriteLine(result);
```

:::

:::feedback
tip: Skriv betingelsen før spørgsmålstegnet. Den første værdi vælges, når betingelsen er sand.
test: Prøv 10 og 11. Du skal få Lige og derefter Ulige.
output: Ulige
:::

## Quiz med tre spørgsmål

:::exercise level="begynder"

Stil tre valgfrie spørgsmål, og læs ét svar ad gangen. Tjek hvert svar med `if` og `else`, og udskriv til sidst antallet af rigtige svar.

:::

:::code-playground
```csharp
// gf2-input: svar1: København
// gf2-input: svar2: 4
// gf2-input: svar3: true

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: svar1: København
// gf2-input: svar2: 4
// gf2-input: svar3: true

int points = 0;

Console.WriteLine("Hvad er Danmarks hovedstad?");
string answer1 = Console.ReadLine()!.Trim();
if (answer1.Equals("København", StringComparison.OrdinalIgnoreCase))
    points++;
else
    Console.WriteLine("Hovedstaden er København.");

Console.WriteLine("Hvad er 2 + 2?");
string answer2 = Console.ReadLine()!.Trim();
if (answer2 == "4")
    points++;
else
    Console.WriteLine("2 + 2 giver 4.");

Console.WriteLine("Er C# et programmeringssprog? (true/false)");
string answer3 = Console.ReadLine()!.Trim();
if (answer3.Equals("true", StringComparison.OrdinalIgnoreCase))
    points++;
else
    Console.WriteLine("Ja, C# er et programmeringssprog.");

Console.WriteLine($"Du fik {points} af 3 rigtige.");
```

:::

:::feedback
tip: Start med 0 point. Læg kun et point til, når svaret er rigtigt.
test: Giv ét forkert og to rigtige svar. Du skal få 2 af 3.
:::

## Feedback på en karakter

:::exercise level="begynder"

Læs en karakter fra 7-trinsskalaen. Giv kort feedback med `if` og `else` eller `switch`. Vis en fejl ved ugyldige karakterer.

:::

:::code-playground
```csharp
// gf2-input: 10

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 10

Console.Write("Karakter: ");
string grade = Console.ReadLine()!.Trim();

switch (grade)
{
    case "12":
    case "10":
        Console.WriteLine("Flot arbejde! Prøv en sværere opgave.");
        break;
    case "7":
    case "4":
        Console.WriteLine("Bestået. Gennemgå dine fejl og ret én ad gangen.");
        break;
    case "02":
    case "2":
        Console.WriteLine("Bestået. Øv dig på den del, du var mest i tvivl om.");
        break;
    case "00":
    case "0":
    case "-3":
        Console.WriteLine("Ikke bestået. Bed din lærer om hjælp til næste forsøg.");
        break;
    default:
        Console.WriteLine("Ugyldig karakter.");
        break;
}
```

:::

:::feedback
tip: Flere karakterer kan dele samme besked. Husk, at 02 er bestået.
test: 02 er bestået, 00 er ikke bestået. Kan du også beregne gennemsnittet af 7 og 10? Det er 8,5.
:::

:::git-step
commit: "feat: opgaver kapitel 3 betingelser"
branch: main
:::

:::related-pensum
- 04-betingelser
:::
