---
title: "Arrays, lister og dictionaries"
order: 6
difficulty: begynder
category: samlinger
related_pensum: [07-datastrukturer, 05-loekker]
kompetencemaal:
  - "Kan oprette og bruge arrays med fast størrelse"
  - "Kan bruge List til dynamiske samlinger med Add og Remove"
  - "Kan bruge Dictionary til key-value data"
  - "Kan kombinere loops og input med arrays, lister og dictionaries"
---

## Fem navne i et array

:::exercise level="begynder"

Læs fem fornavne ind i et array. Udskriv derefter navnene i samme rækkefølge, ét pr. linje.

:::

:::code-playground
```csharp
// gf2-input: Anna
// gf2-input: Bo
// gf2-input: Clara
// gf2-input: David
// gf2-input: Eva
string[] names = new string[5];
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Anna
// gf2-input: Bo
// gf2-input: Clara
// gf2-input: David
// gf2-input: Eva
string[] names = new string[5];
for (int i = 0; i < names.Length; i++)
    names[i] = Console.ReadLine()!;

foreach (string name in names)
    Console.WriteLine(name);
```

:::

:::feedback
tip: Brug én løkke til at fylde pladserne fra indeks 0 og en anden til at udskrive navnene.
test: Byt om på Anna og Eva. Nu skal Eva stå først og Anna sidst.
output: Anna\nBo\nClara\nDavid\nEva
:::

## Det største tal i et array

:::exercise level="begynder"

Læs fem heltal ind i et array. Find og udskriv det største tal.

:::

:::code-playground
```csharp
// gf2-input: 12
// gf2-input: 45
// gf2-input: 7
// gf2-input: 89
// gf2-input: 23
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 12
// gf2-input: 45
// gf2-input: 7
// gf2-input: 89
// gf2-input: 23
int[] numbers = new int[5];
for (int i = 0; i < numbers.Length; i++)
    numbers[i] = int.Parse(Console.ReadLine()!);

int max = numbers[0];
for (int i = 1; i < numbers.Length; i++)
{
    if (numbers[i] > max)
        max = numbers[i];
}
Console.WriteLine(max);
```

:::

:::feedback
tip: Start med et tal fra arrayet, så sammenligningen også virker med negative tal.
test: Prøv -5, -2, -7, -9 og -4. Det største tal er -2.
output: 89
:::

## Byer i omvendt rækkefølge

:::exercise level="begynder"

Læs fem bynavne ind i et array. Udskriv dem bagfra, ét pr. linje.

:::

:::code-playground
```csharp
// gf2-input: København
// gf2-input: Aarhus
// gf2-input: Odense
// gf2-input: Aalborg
// gf2-input: Esbjerg
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: København
// gf2-input: Aarhus
// gf2-input: Odense
// gf2-input: Aalborg
// gf2-input: Esbjerg
string[] cities = new string[5];
for (int i = 0; i < cities.Length; i++)
    cities[i] = Console.ReadLine()!;

for (int i = cities.Length - 1; i >= 0; i--)
    Console.WriteLine(cities[i]);
```

:::

:::feedback
tip: Sidste indeks er én mindre end antallet af byer. Husk også byen på indeks 0.
test: Skift Esbjerg til Viborg. Viborg skal stå først og København sidst.
output: Esbjerg\nAalborg\nOdense\nAarhus\nKøbenhavn
:::

## Fem navne i en liste

:::exercise level="begynder"

Læs fem fornavne ind i en `List<string>`. Udskriv derefter navnene i samme rækkefølge, ét pr. linje.

:::

:::code-playground
```csharp
// gf2-input: Kim
// gf2-input: Alex
// gf2-input: Sam
// gf2-input: Jo
// gf2-input: Pat
List<string> names = new List<string>();
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Kim
// gf2-input: Alex
// gf2-input: Sam
// gf2-input: Jo
// gf2-input: Pat
List<string> names = new List<string>();
for (int i = 0; i < 5; i++)
    names.Add(Console.ReadLine()!);

foreach (string name in names)
    Console.WriteLine(name);
```

:::

:::feedback
tip: En ny liste er tom. Brug Add for hvert navn, du læser.
test: Skift Alex til Kim. De første to linjer skal begge vise Kim.
output: Kim\nAlex\nSam\nJo\nPat
:::

## En navneliste med stopord

:::exercise level="begynder"

Gem navne i en liste, indtil brugeren skriver `stop`. Udskriv kun navnene, ét pr. linje.

:::

:::code-playground
```csharp
// gf2-input: Line
// gf2-input: Mads
// gf2-input: stop
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Line
// gf2-input: Mads
// gf2-input: stop
List<string> names = new List<string>();
while (true)
{
    string name = Console.ReadLine()!.Trim();
    if (name == "" || name.Equals("stop", StringComparison.OrdinalIgnoreCase))
        break;
    names.Add(name);
}

foreach (string name in names)
    Console.WriteLine(name);
```

:::

:::feedback
tip: Tjek stopordet, før du føjer navnet til listen.
test: Skriv stop som første input. Listen skal være tom.
output: Line\nMads
:::

## Gennemsnittet af fem tal

:::exercise level="begynder"

Læs fem heltal ind i en liste. Beregn og udskriv gennemsnittet med eventuelle decimaler.

:::

:::code-playground
```csharp
// gf2-input: 10
// gf2-input: 20
// gf2-input: 30
// gf2-input: 40
// gf2-input: 50
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 10
// gf2-input: 20
// gf2-input: 30
// gf2-input: 40
// gf2-input: 50
List<int> numbers = new List<int>();
for (int i = 0; i < 5; i++)
    numbers.Add(int.Parse(Console.ReadLine()!));

double sum = 0;
foreach (int number in numbers)
    sum += number;

Console.WriteLine(sum / numbers.Count);
```

:::

:::feedback
tip: Gem summen som double, så divisionen med listens Count bevarer decimalerne.
test: Skift 50 til 51. Gennemsnittet skal være 30,2.
output: 30
:::

## Tilføj og fjern varer

:::exercise level="begynder"

Gem varer i en liste. `fjern brød` skal fjerne brød fra listen. Ved `stop` skal du udskrive de resterende varer, én pr. linje.

:::

:::code-playground
```csharp
// gf2-input: mælk
// gf2-input: brød
// gf2-input: æg
// gf2-input: fjern brød
// gf2-input: stop
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: mælk
// gf2-input: brød
// gf2-input: æg
// gf2-input: fjern brød
// gf2-input: stop
List<string> items = new List<string>();
while (true)
{
    string input = Console.ReadLine()!.Trim();
    if (input == "" || input.Equals("stop", StringComparison.OrdinalIgnoreCase))
        break;

    if (input.StartsWith("fjern ", StringComparison.OrdinalIgnoreCase))
        items.Remove(input.Substring(6).Trim());
    else
        items.Add(input);
}

foreach (string item in items)
    Console.WriteLine(item);
```

:::

:::feedback
tip: Se efter ordet fjern og et mellemrum i starten af linjen. Giv kun varenavnet til Remove.
test: Skift fjern brød til fjern mælk. Nu skal brød og æg stå tilbage.
output: mælk\næg
:::

## Tæl navne med A

:::exercise level="begynder"

Gem vennernes navne i en liste indtil `stop`. Udskriv antallet af navne, der starter med `A` eller `a`.

:::

:::code-playground
```csharp
// gf2-input: Anna
// gf2-input: Bo
// gf2-input: Anders
// gf2-input: Clara
// gf2-input: stop
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Anna
// gf2-input: Bo
// gf2-input: Anders
// gf2-input: Clara
// gf2-input: stop
List<string> friends = new List<string>();
while (true)
{
    string name = Console.ReadLine()!.Trim();
    if (name == "" || name.Equals("stop", StringComparison.OrdinalIgnoreCase))
        break;
    friends.Add(name);
}

int count = 0;
foreach (string name in friends)
{
    if (name.StartsWith("A", StringComparison.OrdinalIgnoreCase))
        count++;
}
Console.WriteLine(count);
```

:::

:::feedback
tip: Brug StartsWith til at tjekke begyndelsen af hvert navn. Ignorér forskellen på store og små bogstaver.
test: Skift Bo til anna. Nu skal du tælle 3 navne.
output: 2
:::

## Navn og alder i en ordbog

:::exercise level="begynder"

Gem tre personers navne og aldre i en `Dictionary<string, int>`. Udskriv navn og alder for hver person.

:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution

```csharp
Dictionary<string, int> people = new Dictionary<string, int>
{
    { "Anna", 17 },
    { "Bo", 18 },
    { "Clara", 16 }
};

foreach (var person in people)
    Console.WriteLine($"{person.Key} er {person.Value} år");
```

:::

:::feedback
tip: Brug navnet som nøgle. I en foreach-løkke kan du læse hvert par med Key og Value.
test: Ret én alder. Kun den pågældende persons alder skal ændre sig i udskriften.
:::

## Slå en alder op

:::exercise level="begynder"

Læs et navn, og slå det op i `people`. Udskriv alderen eller `Ukendt navn`, hvis personen mangler.

:::

:::code-playground
```csharp
// gf2-input: Bo
Dictionary<string, int> people = new Dictionary<string, int>
{
    { "Anna", 17 },
    { "Bo", 18 },
    { "Clara", 16 }
};
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Bo
Dictionary<string, int> people = new Dictionary<string, int>
{
    { "Anna", 17 },
    { "Bo", 18 },
    { "Clara", 16 }
};

string name = Console.ReadLine()!.Trim();
if (people.TryGetValue(name, out int age))
    Console.WriteLine(age);
else
    Console.WriteLine("Ukendt navn");
```

:::

:::feedback
tip: TryGetValue kan både tjekke, om nøglen findes, og hente den tilhørende værdi.
test: Prøv Clara og derefter Ida. Du skal få 16 og Ukendt navn.
output: 18
:::

## Nummereret klasseliste

:::exercise level="begynder"

Læs fem elevnavne ind i en liste. Udskriv ét navn pr. linje med numre fra 1, fx `1. Emma`.

:::

:::code-playground
```csharp
// gf2-input: Emma
// gf2-input: Noah
// gf2-input: Olivia
// gf2-input: Lucas
// gf2-input: Sofia
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Emma
// gf2-input: Noah
// gf2-input: Olivia
// gf2-input: Lucas
// gf2-input: Sofia
List<string> students = new List<string>();
for (int i = 0; i < 5; i++)
    students.Add(Console.ReadLine()!);

for (int i = 0; i < students.Count; i++)
    Console.WriteLine($"{i + 1}. {students[i]}");
```

:::

:::feedback
tip: Brug listens indeks til at hente navnet. Elevens nummer er én højere.
test: Skift Olivia til Lea. Tredje linje skal vise 3. Lea.
output: 1. Emma\n2. Noah\n3. Olivia\n4. Lucas\n5. Sofia
:::

## Indkøbslisten og den samlede pris

:::exercise level="begynder"

Læs navn og pris for tre forskellige varer. Gem dem i en `Dictionary<string, double>`, og udskriv varerne med priser og det samlede beløb.

:::

:::code-playground
```csharp
// gf2-input: mælk
// gf2-input: 12.50
// gf2-input: brød
// gf2-input: 25
// gf2-input: æg
// gf2-input: 28.95
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: mælk
// gf2-input: 12.50
// gf2-input: brød
// gf2-input: 25
// gf2-input: æg
// gf2-input: 28.95
Dictionary<string, double> items = new Dictionary<string, double>();
for (int i = 0; i < 3; i++)
{
    string name = Console.ReadLine()!;
    double price = double.Parse(Console.ReadLine()!);
    items[name] = price;
}

double total = 0;
foreach (var item in items)
{
    Console.WriteLine($"{item.Key} koster {item.Value:F2} kr.");
    total += item.Value;
}
Console.WriteLine($"I alt {total:F2} kr.");
```

:::

:::feedback
tip: Læs to linjer pr. vare. Brug varenavnet som nøgle, og læg priserne sammen, mens du udskriver varerne.
test: Skift brødets pris fra 25 til 20. Det samlede beløb skal være 61,45 kr.
:::
