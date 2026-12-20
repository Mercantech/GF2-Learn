---
title: "Fejlhåndtering med try/catch"
order: 9
difficulty: begynder
category: fejl
related_pensum: [14-fejlfinding, 02-variabler-og-datatyper]
kompetencemaal:
  - "Kan håndtere fejl under kørsel med try/catch"
  - "Kan fange bestemte fejl som division med nul"
  - "Kan bruge både try/catch og TryParse ved indlæsning"
  - "Kan skrive fejlbeskeder, der hjælper brugeren videre"
---

## Fang den første fejl

:::exercise level="begynder"
Kør koden med `abc`. Fang fejlen med `try/catch`, og fortæl brugeren, hvad der kan indtastes. Bevar heltalsdivisionen, når tallet er gyldigt.
:::

:::code-playground
```csharp
// gf2-input: abc
int number = int.Parse(Console.ReadLine()!);
Console.WriteLine(10 / number);
```
:::

:::solution
```csharp
// gf2-input: abc
try
{
    int number = int.Parse(Console.ReadLine()!);
    Console.WriteLine(10 / number);
}
catch (Exception)
{
    Console.WriteLine("Skriv et heltal, der ikke er nul.");
}
```
:::

:::feedback
tip: Find den linje, der forsøger at læse abc som et heltal. Den skal med i try.
test: Prøv 2. Resultatet skal være 5.
:::

## Division med nul

:::exercise level="begynder"
Kør koden med `0`. Fang `DivideByZeroException` med `try/catch`, og forklar brugeren, hvorfor regnestykket fejler.
:::

:::code-playground
```csharp
// gf2-input: 0
int number = int.Parse(Console.ReadLine()!);
Console.WriteLine(100 / number);
```
:::

:::solution
```csharp
// gf2-input: 0
try
{
    int number = int.Parse(Console.ReadLine()!);
    Console.WriteLine(100 / number);
}
catch (DivideByZeroException)
{
    Console.WriteLine("Du kan ikke dividere med nul.");
}
```
:::

:::feedback
tip: Det er lovligt at læse 0 som et heltal. Fejlen opstår først i divisionen.
test: Prøv 4. Resultatet skal være 25.
:::

## To fejl, to beskeder

:::exercise level="begynder"
Brug to `catch`-blokke. Giv én besked ved division med nul og en anden ved andre fejl, fx når brugeren skriver `abc`.
:::

:::code-playground
```csharp
// gf2-input: abc
int number = int.Parse(Console.ReadLine()!);
Console.WriteLine(50 / number);
```
:::

:::solution
```csharp
// gf2-input: abc
try
{
    int number = int.Parse(Console.ReadLine()!);
    Console.WriteLine(50 / number);
}
catch (DivideByZeroException)
{
    Console.WriteLine("Du kan ikke dividere med nul.");
}
catch (Exception)
{
    Console.WriteLine("Skriv et heltal.");
}
```
:::

:::feedback
tip: C# vælger den første blok, der passer. Fang den mest specifikke fejl først.
test: Sammenlign 0 og abc. Kun 0 skal give beskeden om division med nul.
:::

## Læs fejlbeskeden fra C#

:::exercise level="begynder"
Brug `catch (Exception ex)` til at fange fejlen ved `xyz`. Udskriv `ex.Message`.
:::

:::code-playground
```csharp
// gf2-input: xyz
int number = int.Parse(Console.ReadLine()!);
Console.WriteLine(number * 2);
```
:::

:::solution
```csharp
// gf2-input: xyz
try
{
    int number = int.Parse(Console.ReadLine()!);
    Console.WriteLine(number * 2);
}
catch (Exception ex)
{
    Console.WriteLine(ex.Message);
}
```
:::

:::feedback
tip: Variablen ex findes inde i catch-blokken. Brug punktum til at læse dens egenskaber.
test: Med 6 skal programmet skrive 12 uden en fejlbesked.
:::

## Prøv igen med et heltal

:::exercise level="begynder"
Læs med `int.TryParse` uden `try/catch`. Skriv `Ugyldigt tal` ved fejl, og prøv igen. Udskriv det første gyldige heltal, og stop. En tom linje afslutter også programmet.
:::

:::code-playground
```csharp
// gf2-input: hej
// gf2-input: 12
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: hej
// gf2-input: 12
while (true)
{
    string? input = Console.ReadLine();
    if (string.IsNullOrEmpty(input))
        break;

    if (int.TryParse(input, out int number))
    {
        Console.WriteLine(number);
        break;
    }

    Console.WriteLine("Ugyldigt tal");
}
```
:::

:::feedback
tip: TryParse returnerer en sandhedsværdi. Brug kun tallet fra out, når konverteringen lykkes.
test: Prøv først x og derefter -3. Du skal få én fejlbesked og så -3.
output: Ugyldigt tal\n12
:::

## Afslut med samme besked

:::exercise level="begynder"
Brug `try/catch` til at udskrive tallets kvadrat eller en fejlbesked. Skriv altid `Færdig med beregning` i `finally`.
:::

:::code-playground
```csharp
// gf2-input: 5
int number = int.Parse(Console.ReadLine()!);
Console.WriteLine(number * number);
```
:::

:::solution
```csharp
// gf2-input: 5
try
{
    int number = int.Parse(Console.ReadLine()!);
    Console.WriteLine(number * number);
}
catch (Exception)
{
    Console.WriteLine("Skriv et heltal.");
}
finally
{
    Console.WriteLine("Færdig med beregning");
}
```
:::

:::feedback
tip: Placér finally efter den sidste catch-blok, så den kører i begge tilfælde.
test: Prøv abc. Efter fejlbeskeden skal der stadig stå »Færdig med beregning«.
output: 25\nFærdig med beregning
:::

## Håndtér division i en metode

:::exercise level="begynder"
Skriv `PrintQuotient(int a, int b)`. Udskriv resultatet af heltalsdivisionen, og fang division med nul i metoden. Læs to heltal, og kald metoden.
:::

:::code-playground
```csharp
// gf2-input: 20
// gf2-input: 4
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: 20
// gf2-input: 4
void PrintQuotient(int a, int b)
{
    try
    {
        Console.WriteLine(a / b);
    }
    catch (DivideByZeroException)
    {
        Console.WriteLine("Du kan ikke dividere med nul.");
    }
}

int numerator = int.Parse(Console.ReadLine()!);
int denominator = int.Parse(Console.ReadLine()!);
PrintQuotient(numerator, denominator);
```
:::

:::feedback
tip: Send tælleren først og nævneren sidst. Lad metoden håndtere selve regnestykket.
test: Prøv 20 og 0. Du skal få en besked om division med nul.
output: 5
:::

## Lommeregner med fejlhåndtering

:::exercise level="begynder"
Læs to heltal og derefter `+` eller `/`. Udskriv summen eller resultatet af heltalsdivisionen. Brug `try/catch` til at håndtere ugyldige tal og division med nul. Giv også besked ved et ukendt regnetegn.
:::

:::code-playground
```csharp
// gf2-input: 10
// gf2-input: 0
// gf2-input: /
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: 10
// gf2-input: 0
// gf2-input: /
try
{
    int first = int.Parse(Console.ReadLine()!);
    int second = int.Parse(Console.ReadLine()!);
    string operation = Console.ReadLine()!.Trim();

    if (operation == "+")
        Console.WriteLine(first + second);
    else if (operation == "/")
        Console.WriteLine(first / second);
    else
        Console.WriteLine("Vælg + eller /.");
}
catch (DivideByZeroException)
{
    Console.WriteLine("Du kan ikke dividere med nul.");
}
catch (Exception)
{
    Console.WriteLine("Skriv et heltal.");
}
```
:::

:::feedback
tip: Tjek regnetegnet, før du regner. Det er kun ved division, at det andet tal skal være forskelligt fra nul.
test: Med 10, 0 og + skal du få 10. Prøv også et ukendt regnetegn.
:::
