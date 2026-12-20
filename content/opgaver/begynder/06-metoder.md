---
title: "Metoder"
order: 7
difficulty: begynder
category: oop
related_pensum: [06-metoder]
kompetencemaal:
  - "Kan definere og kalde egne metoder"
  - "Kan bruge parametre og returværdier"
  - "Kan strukturere programmer med flere små metoder"
  - "Kan lave simple rekursive metoder med base case"
---

## Kald din første metode

:::exercise level="begynder"

Skriv en metode, der udskriver `Hej verden!`. Kald den én gang.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
void SayHelloWorld()
{
    Console.WriteLine("Hej verden!");
}

SayHelloWorld();
```

:::

:::feedback
tip: Brug void, og skriv kaldet med tomme parenteser uden for metoden.
test: Kald metoden to gange. Hilsenen skal stå på to linjer.
output: Hej verden!
:::

## Tæl til fem med en metode

:::exercise level="begynder"

Skriv og kald en metode, der udskriver tallene fra 1 til 5, ét pr. linje.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
void PrintOneToFive()
{
    for (int i = 1; i <= 5; i++)
        Console.WriteLine(i);
}

PrintOneToFive();
```

:::

:::feedback
tip: Læg løkken inde i metoden, og tjek, at betingelsen også tillader 5.
test: Kald metoden igen. Linjen efter det første 5-tal skal vise 1.
output: 1\n2\n3\n4\n5
:::

## Spørg om et navn

:::exercise level="begynder"

Skriv og kald en metode, der spørger om brugerens navn, læser svaret og hilser med fx `Hej Mads!`.

:::

:::code-playground
```csharp
// gf2-input: Mads
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Mads
void Greet()
{
    Console.Write("Hvad hedder du? ");
    string name = Console.ReadLine()!;
    Console.WriteLine($"Hej {name}!");
}

Greet();
```

:::

:::feedback
tip: Lad metoden gemme svaret fra Console.ReadLine i en lokal variabel.
test: Skift Mads til Noor. Hilsenen skal være Hej Noor!
:::

## Send et navn til metoden

:::exercise level="begynder"

Brug en `string` som parameter i en metode, der udskriver `Hej [navn]!`. Kald metoden med dit eget navn.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
void SayHello(string name)
{
    Console.WriteLine($"Hej {name}!");
}

SayHello("Sofia");
```

:::

:::feedback
tip: Giv parameteren et navn i parentesen efter metodenavnet. Send teksten med, når du kalder metoden.
test: Kald metoden med Bo. Du skal få Hej Bo!
:::

## Udskriv summen af to tal

:::exercise level="begynder"

Skriv en metode med to heltal som parametre. Lad metoden udskrive summen, og kald den med 12 og 30.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
void PrintSum(int a, int b)
{
    Console.WriteLine(a + b);
}

PrintSum(12, 30);
```

:::

:::feedback
tip: Angiv typen int for begge parametre, og adskil dem med et komma.
test: Kald metoden med 12 og -3. Summen skal være 9.
output: 42
:::

## Lige eller ulige

:::exercise level="begynder"

Skriv en metode, der tager et heltal og udskriver `lige` eller `ulige`. Kald den først med 8 og så med 7.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
void CheckEvenOdd(int number)
{
    if (number % 2 == 0)
        Console.WriteLine("lige");
    else
        Console.WriteLine("ulige");
}

CheckEvenOdd(8);
CheckEvenOdd(7);
```

:::

:::feedback
tip: Operatoren % giver resten efter division. Hvilken rest har et lige tal ved division med 2?
test: Prøv 0 og -3. Du skal få lige og derefter ulige.
output: lige\nulige
:::

## Præsentation med tre parametre

:::exercise level="begynder"

Skriv en metode med navn, alder og by som parametre. Kald den, og lad den præsentere personen i én sætning.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
void Present(string name, int age, string city)
{
    Console.WriteLine($"Jeg hedder {name}, er {age} år og kommer fra {city}.");
}

Present("Emma", 17, "Aarhus");
```

:::

:::feedback
tip: Vælg en datatype til hver parameter. Sørg for, at rækkefølgen i kaldet passer til metoden.
test: Skift kun byen i kaldet. Navn og alder skal være uændrede.
:::

## Returnér en sum

:::exercise level="begynder"

Skriv en metode, der returnerer summen af to heltal. Kald den med 15 og 27, og udskriv resultatet uden for metoden.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
int CalculateSum(int a, int b)
{
    return a + b;
}

int result = CalculateSum(15, 27);
Console.WriteLine(result);
```

:::

:::feedback
tip: Brug int som returtype. Gem metodens svar i en variabel, før du udskriver det.
test: Læg 1 til returværdien før udskrift. Du skal få 43.
output: 42
:::

## Returnér et sandt eller falsk svar

:::exercise level="begynder"

Skriv en metode, der returnerer `true`, hvis et heltal er lige, og ellers `false`. Udskriv svarene for 10 og 11 på hver sin linje.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
bool IsEven(int number)
{
    return number % 2 == 0;
}

Console.WriteLine(IsEven(10));
Console.WriteLine(IsEven(11));
```

:::

:::feedback
tip: En sammenligning giver en bool-værdi, som du kan returnere direkte.
test: Kald metoden med -4. Den skal returnere true.
output: true\nfalse
:::

## Returnér en hilsen

:::exercise level="begynder"

Skriv en metode, der tager et navn og returnerer teksten `Hej [navn]!`. Kald den med `Noah`, og udskriv svaret.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
string CreateGreeting(string name)
{
    return $"Hej {name}!";
}

Console.WriteLine(CreateGreeting("Noah"));
```

:::

:::feedback
tip: Vælg string som returtype, så du kan gemme og genbruge hilsenen.
test: Skift Noah til Ida. Du skal få Hej Ida!
output: Hej Noah!
:::

## Find det største af tre tal

:::exercise level="begynder"

Skriv en metode, der returnerer det største af tre heltal. Udskriv resultatet for 3, 9 og 5.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
int Largest(int a, int b, int c)
{
    int max = a;
    if (b > max)
        max = b;
    if (c > max)
        max = c;
    return max;
}

Console.WriteLine(Largest(3, 9, 5));
```

:::

:::feedback
tip: Gem det første tal som det hidtil største. Sammenlign det med de næste to tal ét ad gangen.
test: Prøv -3, -9 og -5. Metoden skal returnere -3.
output: 9
:::

## Beregn fakultet med rekursion

:::exercise level="begynder"

Skriv en rekursiv metode, der returnerer et heltals fakultet. Udskriv `5!`, altså `5 × 4 × 3 × 2 × 1`.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
int Factorial(int n)
{
    if (n <= 1)
        return 1;

    return n * Factorial(n - 1);
}

Console.WriteLine(Factorial(5));
```

:::

:::feedback
tip: Stop ved 0 eller 1, hvor fakultetet er 1. Hvert nyt kald skal bruge et mindre tal.
test: Prøv 0 og 4. Du skal få henholdsvis 1 og 24.
output: 120
:::

## Tæl ned med rekursion

:::exercise level="begynder"

Skriv en rekursiv metode, der tæller ned fra et heltal til og med 0. Start ved 3, og udskriv ét tal pr. linje.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
void CountDown(int n)
{
    Console.WriteLine(n);
    if (n > 0)
        CountDown(n - 1);
}

CountDown(3);
```

:::

:::feedback
tip: Udskriv tallet før næste kald. Sørg for, at metoden stopper ved 0.
test: Start ved 0. Kun én linje med 0 skal vises.
output: 3\n2\n1\n0
:::

## Lommeregner med fire metoder

:::exercise level="begynder"

Læs to tal og en operator (`+`, `-`, `*` eller `/`). Skriv én metode pr. regneart, som tager begge tal og returnerer resultatet. Kald den rigtige metode, og udskriv svaret.

:::

:::code-playground
```csharp
// gf2-input: 20
// gf2-input: 4
// gf2-input: /
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 20
// gf2-input: 4
// gf2-input: /
double Add(double a, double b) => a + b;
double Subtract(double a, double b) => a - b;
double Multiply(double a, double b) => a * b;
double Divide(double a, double b) => a / b;

double first = double.Parse(Console.ReadLine()!);
double second = double.Parse(Console.ReadLine()!);
string op = Console.ReadLine()!.Trim();

switch (op)
{
    case "+":
        Console.WriteLine(Add(first, second));
        break;
    case "-":
        Console.WriteLine(Subtract(first, second));
        break;
    case "*":
        Console.WriteLine(Multiply(first, second));
        break;
    case "/":
        if (second == 0)
            Console.WriteLine("Du kan ikke dividere med nul.");
        else
            Console.WriteLine(Divide(first, second));
        break;
    default:
        Console.WriteLine("Ukendt regneart.");
        break;
}
```

:::

:::feedback
tip: Vælg metode med switch. Tjek den anden værdi, før du dividerer.
test: Skift operatoren til minus. Resultatet skal være 16.
output: 5
:::

## Gæt et tal med feedback

:::exercise level="begynder"

Skriv metoder til at trække ét tal fra 1 til 10 med `rnd`, læse et gæt og give feedback. Udskriv `For lavt!` eller `For højt!` efter hvert gæt, og stop ved `Rigtigt!`.

:::

:::code-playground
```csharp
// gf2-setup: Random rnd = new Random(42);
// gf2-input: 5
// gf2-input: 8
// gf2-input: 7
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-setup: Random rnd = new Random(42);
// gf2-input: 5
// gf2-input: 8
// gf2-input: 7
int CreateSecretNumber()
{
    return rnd.Next(1, 11);
}

int ReadGuess()
{
    return int.Parse(Console.ReadLine()!);
}

string GiveFeedback(int guess, int secretNumber)
{
    if (guess < secretNumber)
        return "For lavt!";
    if (guess > secretNumber)
        return "For højt!";
    return "Rigtigt!";
}

int secretNumber = CreateSecretNumber();
int guess;
do
{
    guess = ReadGuess();
    Console.WriteLine(GiveFeedback(guess, secretNumber));
}
while (guess != secretNumber);
```

:::

:::feedback
tip: Træk tallet før løkken. Den faste startværdi i rnd gør, at du kan afprøve de samme gæt igen.
test: Byt om på de to første gæt. Nu skal du først få For højt! og derefter For lavt!
output: For lavt!\nFor højt!\nRigtigt!
:::
