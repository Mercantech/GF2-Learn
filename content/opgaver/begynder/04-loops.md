---
title: "Løkker"
order: 4
difficulty: begynder
category: logik
related_pensum: [05-loekker]
kompetencemaal:
  - "Kan bruge for-, while- og do-while-løkker til gentagne opgaver"
  - "Kan kombinere løkker med if-betingelser og brugerinput"
  - "Kan løse små problemer med summering, tælling og gentagen udskrift"
---

## Tæl fra 1 til 10

:::exercise level="begynder"

Brug en løkke til at udskrive tallene fra 1 til og med 10, ét tal pr. linje.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
for (int i = 1; i <= 10; i++)
    Console.WriteLine(i);
```

:::

:::feedback
tip: En for-løkke har en startværdi, en betingelse og et trin. Sørg for, at 10 kommer med.
test: Sæt det sidste tal til 3. Du skal få tre linjer med 1, 2 og 3.
output: 1\n2\n3\n4\n5\n6\n7\n8\n9\n10
:::

## Find de lige tal

:::exercise level="begynder"

Brug en løkke og `if` til at udskrive de lige tal fra 2 til og med 20, ét tal pr. linje.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
for (int i = 2; i <= 20; i++)
{
    if (i % 2 == 0)
        Console.WriteLine(i);
}
```

:::

:::feedback
tip: Undersøg resten ved division med 2 inde i løkken.
test: Stop ved 7. Du skal kun se 2, 4 og 6.
output: 2\n4\n6\n8\n10\n12\n14\n16\n18\n20
:::

## Læg tallene fra 1 til 100 sammen

:::exercise level="begynder"

Beregn summen af alle heltal fra 1 til og med 100 med en løkke. Udskriv kun summen.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
int sum = 0;
for (int i = 1; i <= 100; i++)
    sum += i;

Console.WriteLine(sum);
```

:::

:::feedback
tip: Opret summen før løkken, så du bevarer den mellem gentagelserne.
test: Stop ved 5. Summen skal være 15.
output: 5050
:::

## Gentag et navn

:::exercise level="begynder"

Bed om et navn og et antal. Brug en løkke til at skrive navnet så mange gange, én gang pr. linje.

:::

:::code-playground
```csharp
// gf2-input: navn: Anna
// gf2-input: antal: 3

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: navn: Anna
// gf2-input: antal: 3

Console.Write("Navn: ");
string name = Console.ReadLine()!;
Console.Write("Antal: ");
int count = int.Parse(Console.ReadLine()!);

for (int i = 0; i < count; i++)
    Console.WriteLine(name);
```

:::

:::feedback
tip: Læs navnet én gang før løkken. Brug antallet i løkkens betingelse.
test: Prøv Ida og 2. Du skal se Ida på to linjer.
:::

## Tæl ned til 1

:::exercise level="begynder"

Bed om et positivt heltal. Brug en løkke til at tælle ned fra tallet til og med 1, ét tal pr. linje.

:::

:::code-playground
```csharp
// gf2-input: 5

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 5

Console.Write("Starttal: ");
int number = int.Parse(Console.ReadLine()!);

while (number >= 1)
{
    Console.WriteLine(number);
    number--;
}
```

:::

:::feedback
tip: Træk 1 fra efter hver udskrift. Sørg for, at løkken stopper før 0.
test: Start ved 3. Du skal få 3, 2 og 1.
:::

## Ét bogstav pr. linje

:::exercise level="begynder"

Gem dit navn i en `string`. Brug en løkke til at udskrive ét bogstav pr. linje.

:::

:::code-playground
```csharp
string name = "Mads";

// Skriv din kode her
```
:::

:::solution

```csharp
string name = "Mads";

for (int i = 0; i < name.Length; i++)
    Console.WriteLine(name[i]);
```

:::

:::feedback
tip: Første bogstav har indeks 0. Det sidste har indeks name.Length minus 1.
test: Prøv Liv. Du skal se L, i og v på hver sin linje.
:::

## Tæl store og små a’er

:::exercise level="begynder"

Læs en tekst. Tæl både `a` og `A` med en løkke, og udskriv det samlede antal.

:::

:::code-playground
```csharp
// gf2-input: abrakadabra

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: abrakadabra

string text = Console.ReadLine()!;
int count = 0;

foreach (char letter in text)
{
    if (letter == 'a' || letter == 'A')
        count++;
}

Console.WriteLine(count);
```

:::

:::feedback
tip: Brug en tæller. Operatoren || lader dig teste to mulige tegn i samme betingelse.
test: Prøv Anna. Både det store og det lille a tæller, så svaret er 2.
output: 5
:::

## Find de ulige tal

:::exercise level="begynder"

Brug en løkke til at udskrive de ulige tal fra 1 til 50, ét tal pr. linje.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
for (int i = 1; i <= 50; i += 2)
    Console.WriteLine(i);
```

:::

:::feedback
tip: Hvor stort er springet mellem to på hinanden følgende ulige tal?
test: Sæt grænsen til 8. Du skal få 1, 3, 5 og 7.
output: 1\n3\n5\n7\n9\n11\n13\n15\n17\n19\n21\n23\n25\n27\n29\n31\n33\n35\n37\n39\n41\n43\n45\n47\n49
:::

## Læg fem tal sammen

:::exercise level="begynder"

Bed om fem heltal, ét ad gangen. Læg dem sammen i en løkke, og udskriv summen til sidst.

:::

:::code-playground
```csharp
// gf2-input: 10
// gf2-input: 20
// gf2-input: 5
// gf2-input: 15
// gf2-input: 0

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 10
// gf2-input: 20
// gf2-input: 5
// gf2-input: 15
// gf2-input: 0

int sum = 0;
for (int i = 1; i <= 5; i++)
{
    Console.Write($"Tal {i}: ");
    int number = int.Parse(Console.ReadLine()!);
    sum += number;
}

Console.WriteLine(sum);
```

:::

:::feedback
tip: Læs et nyt tal i hver runde. Gem den løbende sum i en variabel uden for løkken.
test: Prøv 1, 2, 3, 4 og 5. Summen skal være 15.
:::

## Gæt et tal

:::exercise level="begynder"

Vælg et hemmeligt heltal fra 1 til 10. Lad brugeren gætte i en løkke, og stop ved første rigtige gæt.

:::

:::code-playground
```csharp
// gf2-input: 3
// gf2-input: 7
// gf2-input: 5

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 3
// gf2-input: 7
// gf2-input: 5

int secretNumber = 7;
int guess;
do
{
    Console.Write("Gæt et tal fra 1 til 10: ");
    guess = int.Parse(Console.ReadLine()!);
    if (guess != secretNumber)
        Console.WriteLine("Prøv igen.");
} while (guess != secretNumber);

Console.WriteLine("Rigtigt!");
```

:::

:::feedback
tip: Med do-while kommer første gæt før testen. Lad et af dine testtal være det rigtige svar.
test: Gæt rigtigt i første forsøg. Programmet skal stoppe med det samme.
:::

## BankeBøf

:::exercise level="begynder"

Gå fra 1 til 30 i en løkke. Skriv `Banke` for tal delelige med 3, `Bøf` for tal delelige med 5 og `BankeBøf` for begge. Skriv ellers tallet. Brug én linje pr. tal.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
for (int i = 1; i <= 30; i++)
{
    if (i % 3 == 0 && i % 5 == 0)
        Console.WriteLine("BankeBøf");
    else if (i % 3 == 0)
        Console.WriteLine("Banke");
    else if (i % 5 == 0)
        Console.WriteLine("Bøf");
    else
        Console.WriteLine(i);
}
```

:::

:::feedback
tip: Tjek først, om begge regler gælder. Ellers kan den første regel fange 15 og 30.
test: Linje 15 og 30 skal begge vise BankeBøf.
output: 1\n2\nBanke\n4\nBøf\nBanke\n7\n8\nBanke\nBøf\n11\nBanke\n13\n14\nBankeBøf\n16\n17\nBanke\n19\nBøf\nBanke\n22\n23\nBanke\nBøf\n26\nBanke\n28\n29\nBankeBøf
:::

## Byg en lommeregner

:::exercise level="begynder"

Læs to tal og et regnetegn (`+`, `-`, `*` eller `/`). Brug `if` og `else` eller `switch` til at vælge regneart, og udskriv resultatet.

:::

:::code-playground
```csharp
// gf2-input: tal1: 10
// gf2-input: tal2: 4
// gf2-input: tegn: +

// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: tal1: 10
// gf2-input: tal2: 4
// gf2-input: tegn: +

double firstNumber = double.Parse(Console.ReadLine()!);
double secondNumber = double.Parse(Console.ReadLine()!);
string symbol = Console.ReadLine()!.Trim();

switch (symbol)
{
    case "+":
        Console.WriteLine(firstNumber + secondNumber);
        break;
    case "-":
        Console.WriteLine(firstNumber - secondNumber);
        break;
    case "*":
        Console.WriteLine(firstNumber * secondNumber);
        break;
    case "/":
        if (secondNumber == 0)
            Console.WriteLine("Du kan ikke dividere med nul.");
        else
            Console.WriteLine(firstNumber / secondNumber);
        break;
    default:
        Console.WriteLine("Ukendt regnetegn.");
        break;
}
```

:::

:::feedback
tip: Brug double, så resultatet kan have decimaler. Tjek for nul, før du dividerer.
test: Skift til division. 10 divideret med 4 skal give 2,5.
output: 14
:::

:::git-step
commit: "feat: opgaver kapitel 4 løkker"
branch: main
:::

:::related-pensum
- 05-loekker
:::
