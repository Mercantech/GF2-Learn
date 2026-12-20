---
title: "Miniprojekter"
order: 11
difficulty: begynder
category: projekter
related_pensum: [07-datastrukturer, 06-metoder, 14-fejlfinding]
kompetencemaal:
  - "Kan kombinere lister, løkker og metoder i et større program"
  - "Kan bruge strings og validering i en sammenhængende løsning"
  - "Kan strukturere kode med flere metoder og tydelige ansvar"
  - "Kan løse et lille problem trin for trin i én opgave"
---

## Opgaveliste med menu

:::exercise level="begynder"

Lav en menu med `1` for at tilføje en opgave, `2` for at vise listen og `3` for at afslutte. Brug en `List<string>`, en `while`-løkke og mindst to metoder.

:::

:::code-playground
```csharp
// gf2-input: 1
// gf2-input: Køb mælk
// gf2-input: 2
// gf2-input: 3
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 1
// gf2-input: Køb mælk
// gf2-input: 2
// gf2-input: 3
List<string> tasks = new List<string>();

void ShowMenu()
{
    Console.WriteLine("1) Tilføj  2) Vis  3) Afslut");
}

void ShowTasks()
{
    if (tasks.Count == 0)
        Console.WriteLine("Listen er tom.");

    for (int i = 0; i < tasks.Count; i++)
        Console.WriteLine($"{i + 1}. {tasks[i]}");
}

while (true)
{
    ShowMenu();
    string choice = Console.ReadLine()!.Trim();
    if (choice == "3" || choice == "")
        break;

    if (choice == "1")
    {
        Console.Write("Opgave: ");
        string task = Console.ReadLine()!.Trim();
        if (task != "")
            tasks.Add(task);
    }
    else if (choice == "2")
        ShowTasks();
    else
        Console.WriteLine("Vælg 1, 2 eller 3.");
}
```

:::

:::feedback
tip: Opret listen før løkken, så opgaverne bevares, når menuen vises igen.
test: Vælg 2 to gange efter den første tilføjelse. Begge gange skal listen kun vise Køb mælk.
:::

## Quiz med tre spørgsmål

:::exercise level="begynder"

Gem tre spørgsmål og deres svar i to arrays eller lister i samme rækkefølge. Stil spørgsmålene ét ad gangen, giv ét point pr. rigtigt svar, og vis til sidst den samlede score.

:::

:::code-playground
```csharp
// gf2-input: 4
// gf2-input: Paris
// gf2-input: C#
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: 4
// gf2-input: Paris
// gf2-input: C#
string[] questions =
{
    "Hvad er 2 + 2?",
    "Hvad hedder Frankrigs hovedstad?",
    "Hvilket sprog bruger vi i disse øvelser?"
};
string[] answers = { "4", "Paris", "C#" };

int score = 0;
for (int i = 0; i < questions.Length; i++)
{
    Console.WriteLine(questions[i]);
    string answer = Console.ReadLine()!.Trim();
    if (answer.Equals(answers[i], StringComparison.OrdinalIgnoreCase))
    {
        score++;
        Console.WriteLine("Rigtigt!");
    }
    else
        Console.WriteLine($"Det rigtige svar er {answers[i]}.");
}

Console.WriteLine($"Du fik {score} af {questions.Length} point.");
```

:::

:::feedback
tip: Brug samme indeks til et spørgsmål og det tilhørende svar. Tilpas testinput til dine spørgsmål.
test: Svar forkert på ét spørgsmål og rigtigt på resten. Du skal få 2 af 3 point.
:::

## Indkøb med pristjek

:::exercise level="begynder"

Læs varenavn og pris i par, indtil brugeren skriver `stop` som varenavn. Gem varerne i en `Dictionary<string, double>`. Brug `TryParse` eller `try/catch` til at afvise ugyldige priser. Udskriv varer, priser og samlet beløb.

:::

:::code-playground
```csharp
// gf2-input: Brød
// gf2-input: 25
// gf2-input: Mælk
// gf2-input: 12.50
// gf2-input: stop
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Brød
// gf2-input: 25
// gf2-input: Mælk
// gf2-input: 12.50
// gf2-input: stop
Dictionary<string, double> items = new Dictionary<string, double>();

while (true)
{
    string item = Console.ReadLine()!.Trim();
    if (item == "" || item.Equals("stop", StringComparison.OrdinalIgnoreCase))
        break;

    if (!double.TryParse(Console.ReadLine(), out double price) || price < 0)
    {
        Console.WriteLine($"Ugyldig pris for {item}.");
        continue;
    }

    items[item] = price;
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
tip: Tjek stopordet, før du læser en pris. Gem først varen, når prisen er gyldig.
test: Erstat 25 med dyr. Du skal få en fejl om brød, og kun mælken til 12,50 kr. skal tælle med.
:::

## Klasseregister med validering

:::exercise level="begynder"

Lav klassen `Student` med navn, alder, e-mail og metoden `Print()`. Læs tre elever ind i en `List<Student>`. Bed om en ny værdi, hvis alderen ikke er et positivt heltal, eller e-mailen mangler `@`. Udskriv alle elever med `Print()`.

:::

:::code-playground
```csharp
// gf2-input: Emma
// gf2-input: 17
// gf2-input: emma@skole.dk
// gf2-input: Noah
// gf2-input: 18
// gf2-input: noah@skole.dk
// gf2-input: Olivia
// gf2-input: 16
// gf2-input: olivia@skole.dk
// Skriv din kode her
```
:::

:::solution

```csharp
// gf2-input: Emma
// gf2-input: 17
// gf2-input: emma@skole.dk
// gf2-input: Noah
// gf2-input: 18
// gf2-input: noah@skole.dk
// gf2-input: Olivia
// gf2-input: 16
// gf2-input: olivia@skole.dk
List<Student> students = new List<Student>();

void ReadStudents()
{
    while (students.Count < 3)
    {
        Console.Write("Navn: ");
        string name = Console.ReadLine()!.Trim();
        if (name == "")
            return;

        int age;
        Console.Write("Alder: ");
        string input = Console.ReadLine()!;
        while (!int.TryParse(input, out age) || age <= 0)
        {
            if (input == "")
                return;
            Console.Write("Skriv en alder over 0: ");
            input = Console.ReadLine()!;
        }

        Console.Write("E-mail: ");
        string email = Console.ReadLine()!.Trim();
        while (!email.Contains('@'))
        {
            if (email == "")
                return;
            Console.Write("Skriv en e-mail med @: ");
            email = Console.ReadLine()!.Trim();
        }

        students.Add(new Student { Name = name, Age = age, Email = email });
    }
}

ReadStudents();
foreach (Student student in students)
    student.Print();

class Student
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
    public string Email { get; set; } = "";

    public void Print()
    {
        Console.WriteLine($"{Name}, {Age} år, {Email}");
    }
}
```

:::

:::feedback
tip: Giv alder og e-mail hver sin løkke. Føj først eleven til listen, når begge værdier er gyldige.
test: Indsæt 0 lige før 17. Programmet skal bede om alderen igen og stadig udskrive tre elever.
:::
