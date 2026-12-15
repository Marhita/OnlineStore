using System;
using System.Text;
using System.Globalization;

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
                    ShowCost();
                    break;

                case "3":
                    ShowPriceTable();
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

    static double CalculateCost(double price, int quantity, double discount)
    {
        return price * quantity * (1 - discount / 100);
    }

    static double ReadDouble(string prompt, double min, double max)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? "").Trim().Replace(',', '.');
            if (double.TryParse(input, NumberStyles.Float,
                CultureInfo.InvariantCulture, out double value)
                && double.IsFinite(value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Введіть число від {min} до {max}.");
        }
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int value)
                && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Введіть ціле число від {min} до {max}.");
        }
    }

    static void ShowCost()
    {
        double price = ReadDouble("Введіть ціну товару: ", 0.01, 1000000);
        int quantity = ReadInt("Введіть кількість товару: ", 1, 100000);
        double discount = ReadDouble("Введіть знижку (%): ", 0, 100);

        double total = CalculateCost(price, quantity, discount);
        Console.WriteLine($"Загальна вартість: {total:F2} грн");
    }

    static void ShowPriceTable()
    {
        double price = ReadDouble("Введіть ціну товару: ", 0.01, 1000000);
        PrintPriceTable(price, 10, 10);
    }

    static void PrintPriceTable(double price, int maxQuantity, double discount)
    {
        Console.WriteLine("--------------------------------------------");
        Console.WriteLine($"Кількість | Без знижки | Знижка {discount}%");
        Console.WriteLine("--------------------------------------------");

        for (int i = 1; i <= maxQuantity; i++)
        {
            double cost = CalculateCost(price, i, 0);
            double discounted = CalculateCost(price, i, discount);
            Console.WriteLine($"{i,9} | {cost,10:F2} | {discounted,10:F2}");
        }

        Console.WriteLine("--------------------------------------------");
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
