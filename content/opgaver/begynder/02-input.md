---
title: "Brugerinput"
order: 2
difficulty: begynder
category: grundlaeg
related_pensum: [03-operatorer-og-udtryk, 04-betingelser]
kompetencemaal:
  - "Kan læse brugerinput med Console.ReadLine"
  - "Kan konvertere input til string, int, double og bool"
  - "Kan kombinere flere input i et program"
---

## Læs en tekstlinje

:::exercise level="begynder"

Læs en linje med `Console.ReadLine()`, gem den som `string`, og udskriv teksten.

:::

:::code-playground
```csharp
// gf2-input: Hej fra tastaturet

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Hej fra tastaturet

string text = Console.ReadLine()!;
Console.WriteLine(text);
```

:::

:::feedback
tip: Console.ReadLine() læser hele linjen, også mellemrum.
test: Prøv »God morgen«. Begge ord skal stå på samme linje.
output: Hej fra tastaturet
:::

## Læs et heltal

:::exercise level="begynder"

Læs et heltal, gem det som `int`, og udskriv tallet.

:::

:::code-playground
```csharp
// gf2-input: 42

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 42

int number = int.Parse(Console.ReadLine()!);
Console.WriteLine(number);
```

:::

:::feedback
tip: Console.ReadLine() giver tekst. Brug int.Parse til at omdanne teksten til et tal.
test: Indtast 007. Som heltal bliver det til 7.
output: 42
:::

## Læs et decimaltal

:::exercise level="begynder"

Læs et decimaltal med punktum, gem det som `double`, og udskriv tallet.

:::

:::code-playground
```csharp
// gf2-input: 5.25

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 5.25

double number = double.Parse(Console.ReadLine()!);
Console.WriteLine(number);
```

:::

:::feedback
tip: Brug double.Parse til at bevare decimalerne.
test: Indtast 3.50. Tallet skal have værdien 3,5.
output: 5.25
:::

## Læs en sandhedsværdi

:::exercise level="begynder"

Læs `true` eller `false`, gem værdien som `bool`, og udskriv den.

:::

:::code-playground
```csharp
// gf2-input: true

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: true

bool answer = bool.Parse(Console.ReadLine()!);
Console.WriteLine(answer);
```

:::

:::feedback
tip: bool.Parse kan læse både store og små bogstaver.
test: Indtast FALSE. Værdien skal nu være falsk.
output: true
:::

## Præsentér dig selv

:::exercise level="begynder"

Læs navn, alder og hjemby i hver sin variabel. Udskriv én sætning med alle tre oplysninger.

:::

:::code-playground
```csharp
// gf2-input: navn: Mads
// gf2-input: alder: 17
// gf2-input: hjemby: Aalborg

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: navn: Mads
// gf2-input: alder: 17
// gf2-input: hjemby: Aalborg

Console.Write("Navn: ");
string name = Console.ReadLine()!;
Console.Write("Alder: ");
int age = int.Parse(Console.ReadLine()!);
Console.Write("Hjemby: ");
string hometown = Console.ReadLine()!;

Console.WriteLine($"Jeg hedder {name}, er {age} år og kommer fra {hometown}.");
```

:::

:::feedback
tip: Læs oplysningerne i den angivne rækkefølge. Saml dem med strenginterpolation.
test: Prøv Lea, 19 og Ribe. Indeholder sætningen alle tre oplysninger?
:::

## Beregn BMI

:::exercise level="begynder"

Læs vægt i kg og højde i meter. Beregn og udskriv BMI med formlen `vægt / (højde * højde)`.

:::

:::code-playground
```csharp
// gf2-input: vaegt: 70
// gf2-input: hoejde: 1.75

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: vaegt: 70
// gf2-input: hoejde: 1.75

Console.Write("Vægt i kg: ");
double weight = double.Parse(Console.ReadLine()!);
Console.Write("Højde i meter: ");
double height = double.Parse(Console.ReadLine()!);

double bmi = weight / (height * height);
Console.WriteLine($"BMI: {bmi:F2}");
```

:::

:::feedback
tip: Brug double til begge tal. Regn højden i anden ud, før du dividerer.
test: Prøv 80 kg og 2 meter. Det skal give et BMI på 20.
:::

:::git-step
commit: "feat: opgaver kapitel 2 input"
branch: main
:::

:::related-pensum
- 03-operatorer-og-udtryk
- 04-betingelser
:::
