using System;
using System.Text;

namespace OnlineStore;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        bool running = true;

        while (running)
        {
            ShowMenu();

            switch (Console.ReadLine())
            {
                case "1":
                    ShowAbout();
                    break;

                case "2":
                    Console.Write("Введіть ціну товару: ");
                    if (!double.TryParse(Console.ReadLine(), out double price)
                        || !double.IsFinite(price) || price <= 0)
                    {
                        Console.WriteLine("Некоректна ціна!");
                        break;
                    }

                    Console.Write("Введіть кількість товару: ");
                    if (!int.TryParse(Console.ReadLine(), out int quantity)
                        || quantity <= 0)
                    {
                        Console.WriteLine("Некоректна кількість!");
                        break;
                    }

                    Console.Write("Введіть знижку (%): ");
                    if (!double.TryParse(Console.ReadLine(), out double discount)
                        || !double.IsFinite(discount)
                        || discount < 0 || discount > 100)
                    {
                        Console.WriteLine("Некоректна знижка!");
                        break;
                    }

                    double total = price * quantity * (1 - discount / 100);
                    Console.WriteLine($"Загальна вартість: {total:F2} грн");
                    break;

                case "3":
                    Console.Write("Введіть ціну товару: ");
                    if (!double.TryParse(Console.ReadLine(), out double tablePrice)
                        || !double.IsFinite(tablePrice) || tablePrice <= 0)
                    {
                        Console.WriteLine("Некоректна ціна!");
                        break;
                    }

                    Console.WriteLine("--------------------------------------------");
                    Console.WriteLine("Кількість | Без знижки | Знижка 10%");
                    Console.WriteLine("--------------------------------------------");

                    for (int i = 1; i <= 10; i++)
                    {
                        double cost = tablePrice * i;
                        double discounted = cost * 0.9;
                        Console.WriteLine($"{i,9} | {cost,10:F2} | {discounted,10:F2}");
                    }

                    Console.WriteLine("--------------------------------------------");
                    break;

                case "0":
                    running = false;
                    break;

                default:
                    Console.WriteLine("Невірний пункт меню!");
                    break;
            }

            if (running)
            {
                Pause();
            }
        }
    }

    static void ShowMenu()
    {
        Console.Clear();
        Console.WriteLine("=== Інтернет-магазин ===");
        Console.WriteLine("1 - Про програму");
        Console.WriteLine("2 - Розрахунок вартості товару");
        Console.WriteLine("3 - Таблиця цін");
        Console.WriteLine("0 - Вихід");
        Console.Write("Оберіть пункт: ");
    }

    static void ShowAbout()
    {
        Console.WriteLine("Варіант №14 - Інтернет-магазин");
        Console.WriteLine("Виконав: Маргіта Олександр");
        Console.WriteLine("Група: КН-21");
        Console.WriteLine("Програма для обліку товарів та їх вартості.");
    }

    static void Pause()
    {
        Console.WriteLine("Натисніть Enter...");
        Console.ReadLine();
    }
}
