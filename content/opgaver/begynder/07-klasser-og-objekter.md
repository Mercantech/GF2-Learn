---
title: "Klasser og objekter"
order: 8
difficulty: begynder
category: oop
related_pensum: [09-oop-grundlaeg]
kompetencemaal:
  - "Kan oprette klasser med egenskaber og metoder"
  - "Kan bruge konstruktører og skrivebeskyttede egenskaber"
  - "Kan arve fra en basisklasse"
  - "Kan strukturere små programmer med OOP"
---

## En person med navn og alder

:::exercise level="begynder"
Lav klassen `Person` med egenskaberne `Name` og `Age`. Opret Emma på 17 år, og udskriv `Emma er 17 år`.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Person person = new Person { Name = "Emma", Age = 17 };
Console.WriteLine($"{person.Name} er {person.Age} år");

class Person
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
}
```
:::

:::feedback
tip: Brug string til navnet og int til alderen. Gør begge egenskaber offentlige med public.
test: Skift alderen til 18. Står der nu »Emma er 18 år«?
output: Emma er 17 år
:::

## To biler fra samme klasse

:::exercise level="begynder"
Lav `Car` med mærke, model og årgang. Opret to forskellige biler, og udskriv alle tre oplysninger for hver bil.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Car car1 = new Car { Brand = "Toyota", Model = "Yaris", Year = 2019 };
Car car2 = new Car { Brand = "VW", Model = "ID.3", Year = 2022 };
Console.WriteLine($"{car1.Brand} {car1.Model} ({car1.Year})");
Console.WriteLine($"{car2.Brand} {car2.Model} ({car2.Year})");

class Car
{
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; }
}
```
:::

:::feedback
tip: Brug new to gange, så hver bil får sine egne værdier.
test: Skift årgang på den første bil. Den anden skal beholde sin årgang.
:::

## Cirklens radius

:::exercise level="begynder"
Lav `Circle` med egenskaben `Radius` af typen `double`. Opret en cirkel med radius 4,5, og udskriv dens radius.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Circle circle = new Circle { Radius = 4.5 };
Console.WriteLine($"Radius: {circle.Radius}");

class Circle
{
    public double Radius { get; set; }
}
```
:::

:::feedback
tip: Skriv decimaltal med punktum i C#. Læs værdien fra objektet med punktnotation.
test: Skift radius til 2,75. Viser programmet også decimalerne?
:::

## Sæt og læs en elevs oplysninger

:::exercise level="begynder"
Giv `Student` egenskaber for navn, alder og karakter med `get` og `set`. Opret en elev, tildel værdierne, og udskriv dem.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Student student = new Student();
student.Name = "Noah";
student.Age = 18;
student.Grade = 10;
Console.WriteLine($"{student.Name}, {student.Age} år, karakter {student.Grade}");

class Student
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
    public int Grade { get; set; }
}
```
:::

:::feedback
tip: Med set kan du tildele en ny værdi, efter du har oprettet eleven.
test: Giv eleven 12 lige før udskriften. Vises den nye karakter?
:::

## Rektanglets beregnede areal

:::exercise level="begynder"
Lav `Rectangle` med længde, bredde og en skrivebeskyttet egenskab `Area`. Beregn arealet som længde gange bredde. Udskriv kun arealet for 5 × 3.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Rectangle rectangle = new Rectangle { Length = 5, Width = 3 };
Console.WriteLine(rectangle.Area);

class Rectangle
{
    public double Length { get; set; }
    public double Width { get; set; }
    public double Area => Length * Width;
}
```
:::

:::feedback
tip: Lad Area beregne værdien, hver gang du læser den. Udelad set.
test: Skift bredden fra 3 til 4. Arealet skal nu være 20.
output: 15
:::

## Beskyt saldoen

:::exercise level="begynder"
Giv `BankAccount` et kontonummer og en saldo. Afvis negative beløb i `set`. Sæt saldoen til 500 og derefter -100. Udskriv saldoen efter hvert forsøg.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
BankAccount account = new BankAccount { AccountNumber = "DK001" };
account.Balance = 500;
Console.WriteLine(account.Balance);
account.Balance = -100;
Console.WriteLine(account.Balance);

class BankAccount
{
    public string AccountNumber { get; set; } = "";
    private decimal _balance;

    public decimal Balance
    {
        get => _balance;
        set
        {
            if (value >= 0)
                _balance = value;
        }
    }
}
```
:::

:::feedback
tip: Gem saldoen i et privat felt. Undersøg den nye værdi i value, før du ændrer feltet.
test: Prøv 0 i stedet for -100. Nu skal saldoen blive 0.
output: 500\n500
:::

## Giv hunden et navn fra start

:::exercise level="begynder"
Lav en konstruktør til `Dog`, der gemmer navn og race. Brug den til at oprette en hund, og udskriv begge oplysninger.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Dog dog = new Dog("Balder", "labrador");
Console.WriteLine($"{dog.Name} er en {dog.Breed}");

class Dog
{
    public string Name { get; }
    public string Breed { get; }

    public Dog(string name, string breed)
    {
        Name = name;
        Breed = breed;
    }
}
```
:::

:::feedback
tip: Konstruktøren skal hedde det samme som klassen og har ingen returtype.
test: Opret også en beagle ved navn Luna. Har hundene hver sit navn og hver sin race?
:::

## Opret bøger på to måder

:::exercise level="begynder"
Lav `Book` med titel, forfatter og antal sider. Skriv én konstruktør uden parametre og én med alle tre. Opret en bog med hver, og udskriv alle oplysninger.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Book first = new Book("1984", "George Orwell", 328);
Book second = new Book();
second.Title = "Kort bog";
second.Author = "Ukendt";
second.PageCount = 50;

Console.WriteLine($"{first.Title}, {first.Author}, {first.PageCount} sider");
Console.WriteLine($"{second.Title}, {second.Author}, {second.PageCount} sider");

class Book
{
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public int PageCount { get; set; }

    public Book() { }

    public Book(string title, string author, int pageCount)
    {
        Title = title;
        Author = author;
        PageCount = pageCount;
    }
}
```
:::

:::feedback
tip: Når du skriver en konstruktør med parametre, skal du selv tilføje den tomme konstruktør.
test: Giv den anden bog 60 sider. Den første skal beholde sit sidetal.
:::

## Et punkt med én eller to værdier

:::exercise level="begynder"
Giv `Point` to konstruktører. Den ene tager x og y. Den anden tager kun x og sætter y til 0. Udskriv punkterne for `new Point(3, 7)` og `new Point(5)` som `(x, y)` på hver sin linje.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Point point1 = new Point(3, 7);
Point point2 = new Point(5);
Console.WriteLine($"({point1.X}, {point1.Y})");
Console.WriteLine($"({point2.X}, {point2.Y})");

class Point
{
    public int X { get; }
    public int Y { get; }

    public Point(int x, int y)
    {
        X = x;
        Y = y;
    }

    public Point(int x) : this(x, 0) { }
}
```
:::

:::feedback
tip: Brug this til at kalde den ene konstruktør fra den anden.
test: Opret et punkt med kun -2. Koordinaterne skal være (-2, 0).
output: (3, 7)\n(5, 0)
:::

## Læg to tal sammen med en metode

:::exercise level="begynder"
Lav `Calculator` med metoden `Sum`, som returnerer summen af to heltal. Opret en lommeregner, og udskriv resultatet af `Sum(14, 28)`.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Calculator calculator = new Calculator();
Console.WriteLine(calculator.Sum(14, 28));

class Calculator
{
    public int Sum(int a, int b) => a + b;
}
```
:::

:::feedback
tip: Giv metoden returtypen int. Lad koden, der kalder metoden, stå for udskriften.
test: Kald metoden med -5 og 8. Du skal få 3.
output: 42
:::

## Cirklens areal og omkreds

:::exercise level="begynder"
Tilføj to metoder til `Circle`, der beregner areal og omkreds. Udskriv begge med to decimaler for en cirkel med radius 3.
:::

:::code-playground
```csharp
Circle circle = new Circle { Radius = 3 };

class Circle
{
    public double Radius { get; set; }
    // Skriv din kode her
}
```
:::

:::solution
```csharp
Circle circle = new Circle { Radius = 3 };
Console.WriteLine($"Areal: {circle.CalculateArea():F2}");
Console.WriteLine($"Omkreds: {circle.CalculateCircumference():F2}");

class Circle
{
    public double Radius { get; set; }

    public double CalculateArea() => Math.PI * Radius * Radius;
    public double CalculateCircumference() => 2 * Math.PI * Radius;
}
```
:::

:::feedback
tip: Brug Math.PI for π. Arealet er π × r², og omkredsen er 2 × π × r.
test: Med radius 1 skal arealet være 3,14 og omkredsen 6,28.
:::

## Lad personen præsentere sig

:::exercise level="begynder"
Føj metoden `IntroduceYourself()` til `Person`, og kald den på objektet. Metoden skal udskrive en hilsen med personens navn og alder.
:::

:::code-playground
```csharp
Person person = new Person { Name = "Sofia", Age = 19 };

class Person
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
    // Skriv din kode her
}
```
:::

:::solution
```csharp
Person person = new Person { Name = "Sofia", Age = 19 };
person.IntroduceYourself();

class Person
{
    public string Name { get; set; } = "";
    public int Age { get; set; }

    public void IntroduceYourself()
    {
        Console.WriteLine($"Hej, jeg hedder {Name} og er {Age} år gammel.");
    }
}
```
:::

:::feedback
tip: Metoden kan læse egenskaberne direkte fra det objekt, den kaldes på.
test: Kald metoden på en anden person. Skifter både navn og alder i hilsenen?
:::

## En hund arver fra et dyr

:::exercise level="begynder"
Lav `Animal` med navn og alder. Lad `Dog` arve fra `Animal`, og tilføj race. Opret ét objekt af hver type, og udskriv deres oplysninger.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Animal animal = new Animal { Name = "Fugl", Age = 2 };
Dog dog = new Dog { Name = "Max", Age = 4, Breed = "Schæfer" };
Console.WriteLine($"{animal.Name}, {animal.Age} år");
Console.WriteLine($"{dog.Name} ({dog.Breed}), {dog.Age} år");

class Animal
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
}

class Dog : Animal
{
    public string Breed { get; set; } = "";
}
```
:::

:::feedback
tip: Skriv basisklassen efter et kolon i klassens erklæring. Definér de fælles egenskaber ét sted.
test: Sæt hundens alder til 4. Kan du udskrive den, selv om kun Animal definerer alderen?
:::

## Bilens egne og arvede oplysninger

:::exercise level="begynder"
Lav `Vehicle` med mærke og årgang. Lad `Car` arve fra `Vehicle`, og tilføj antal døre. Kald en metode på bilen, der udskriver alle tre værdier.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Car car = new Car { Brand = "Ford", Year = 2020, DoorCount = 5 };
car.PrintInfo();

class Vehicle
{
    public string Brand { get; set; } = "";
    public int Year { get; set; }
}

class Car : Vehicle
{
    public int DoorCount { get; set; }

    public void PrintInfo()
    {
        Console.WriteLine($"{Brand} ({Year}), {DoorCount} døre");
    }
}
```
:::

:::feedback
tip: Placér metoden i Car, hvor du både har adgang til dørene og de arvede egenskaber.
test: Skift antal døre til 3. Mærke og årgang skal være uændrede.
:::

## Hold styr på to personer

:::exercise level="begynder"
Opret to `Person`-objekter med navn, positiv alder, e-mail og telefon. Kræv `@` i e-mailen. Skriv metoder til at vise alle oplysninger og ændre e-mail. Læs en ny adresse til den første person, og vis begge personer før og efter.
:::

:::code-playground
```csharp
// gf2-input: ny@mail.dk
// Skriv din kode her
```
:::

:::solution
```csharp
// gf2-input: ny@mail.dk
Person first = new Person("Mads", 20, "mads@test.dk", "12345678");
Person second = new Person("Liv", 19, "liv@test.dk", "87654321");
first.PrintInfo();
second.PrintInfo();

first.ChangeEmail(Console.ReadLine() ?? "");
first.PrintInfo();
second.PrintInfo();

class Person
{
    public string Name { get; }
    public int Age { get; }
    public string Email { get; private set; }
    public string Phone { get; }

    public Person(string name, int age, string email, string phone)
    {
        if (age <= 0)
            throw new ArgumentException("Alderen skal være positiv.");
        if (!email.Contains('@'))
            throw new ArgumentException("E-mailen mangler @.");

        Name = name;
        Age = age;
        Email = email;
        Phone = phone;
    }

    public void PrintInfo()
    {
        Console.WriteLine($"{Name}, {Age} år, {Email}, tlf. {Phone}");
    }

    public void ChangeEmail(string newEmail)
    {
        if (newEmail.Contains('@'))
            Email = newEmail;
        else
            Console.WriteLine("E-mailen mangler @.");
    }
}
```
:::

:::feedback
tip: Tjek oplysningerne i konstruktøren. Lad kun metoden til at skifte e-mail ændre den gemte adresse.
test: Prøv ny.mail.dk uden @. Begge personer skal beholde deres gamle adresser.
:::

## Biler og motorcykler til salg

:::exercise level="begynder"
Lad `Car` og `Motorcycle` arve mærke, model og årgang fra `Vehicle`. Tilføj døre og brændstof til bilen og antal cylindre til motorcyklen. Brug metoder til at vise oplysningerne, beregne alder og afgøre, om køretøjet er over 10 år. Test begge typer.
:::

:::code-playground
```csharp
// Skriv din kode her
```
:::

:::solution
```csharp
Vehicle[] display =
{
    new Car { Brand = "Toyota", Model = "Yaris", Year = 2010, DoorCount = 5, FuelType = "Benzin" },
    new Motorcycle { Brand = "Honda", Model = "CB500", Year = 2022, CylinderCount = 2 }
};

foreach (var vehicle in display)
{
    vehicle.PrintInfo();
    Console.WriteLine(vehicle.IsOverTenYearsOld() ? "Over 10 år" : "Højst 10 år");
}

class Vehicle
{
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; }

    public int CalculateAge() => DateTime.Now.Year - Year;
    public bool IsOverTenYearsOld() => CalculateAge() > 10;

    public virtual void PrintInfo()
    {
        Console.WriteLine($"{Brand} {Model} ({Year}) — alder {CalculateAge()} år");
    }
}

class Car : Vehicle
{
    public int DoorCount { get; set; }
    public string FuelType { get; set; } = "";

    public override void PrintInfo()
    {
        base.PrintInfo();
        Console.WriteLine($"{DoorCount} døre, {FuelType}");
    }
}

class Motorcycle : Vehicle
{
    public int CylinderCount { get; set; }

    public override void PrintInfo()
    {
        base.PrintInfo();
        Console.WriteLine($"{CylinderCount} cylindre");
    }
}
```
:::

:::feedback
tip: Brug DateTime.Now.Year til at finde det aktuelle år. Lad begge typer arve aldersberegningen fra Vehicle.
test: Et køretøj på præcis 10 år skal være i den yngste gruppe. Et på 11 år skal være i den ældste.
:::
