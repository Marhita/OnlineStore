using System;
using System.Text;
using System.Globalization;

namespace OnlineStore;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        const int Capacity = 100;
        double[] productPrices = new double[Capacity];
        int count = 0;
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

                case "4":
                    AddPrice(productPrices, ref count);
                    break;

                case "5":
                    ShowPrices(productPrices, count);
                    break;

                case "6":
                    RemovePrice(productPrices, ref count);
                    break;

                case "7":
                    ShowStatistics(productPrices, count);
                    break;

                case "8":
                    RunTypeExperiment(productPrices, count);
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

    static void AddPrice(double[] prices, ref int count)
    {
        if (count >= prices.Length)
        {
            Console.WriteLine("Масив заповнений.");
            return;
        }

        double price = ReadDouble("Введіть ціну товару: ", 0.01, 1000000);
        prices[count] = price;
        count++;
        Console.WriteLine($"Ціну додано. Кількість записів: {count}");
    }

    static void ShowPrices(double[] prices, int count)
    {
        if (count == 0)
        {
            Console.WriteLine("Масив порожній.");
            return;
        }

        Console.WriteLine($"{"№",5} | {"Ціна, грн",14}");
        Console.WriteLine(new string('-', 23));
        for (int i = 0; i < count; i++)
        {
            Console.WriteLine($"{i + 1,5} | {prices[i],14:F2}");
        }
    }

    static void RemovePrice(double[] prices, ref int count)
    {
        if (count == 0)
        {
            Console.WriteLine("Масив порожній, видаляти нічого.");
            return;
        }

        ShowPrices(prices, count);
        int index = ReadInt("Номер ціни для видалення: ", 1, count) - 1;
        for (int i = index; i < count - 1; i++)
        {
            prices[i] = prices[i + 1];
        }
        count--;
        prices[count] = 0;
        Console.WriteLine($"Ціну видалено. Кількість записів: {count}");
    }

    static bool CalculateStatistics(double[] prices, int count,
        out double min, out double max, out double sum, out double average)
    {
        min = max = sum = average = 0;
        if (count == 0) return false;

        min = max = prices[0];
        for (int i = 0; i < count; i++)
        {
            double price = prices[i];
            if (price < min) min = price;
            if (price > max) max = price;
            sum += price;
        }
        average = sum / count;
        return true;
    }

    static void ShowStatistics(double[] prices, int count)
    {
        if (!CalculateStatistics(prices, count, out double min, out double max,
            out double sum, out double average))
        {
            Console.WriteLine("Масив порожній, статистика відсутня.");
            return;
        }

        Console.WriteLine($"Кількість: {count}");
        Console.WriteLine($"Мінімальна ціна: {min:F2} грн");
        Console.WriteLine($"Максимальна ціна: {max:F2} грн");
        Console.WriteLine($"Сума цін: {sum:F2} грн");
        Console.WriteLine($"Середня ціна: {average:F2} грн");
    }

    static void ChangeValue(int number)
    {
        number += 10;
        Console.WriteLine($"У методі без ref: {number}");
    }

    static void ChangeByRef(ref int number)
    {
        number += 10;
    }

    static void ChangeArrayElement(double[] values)
    {
        values[0] += 10;
    }

    static void ReplaceLocalArray(double[] values)
    {
        values = new double[] { 999 };
        Console.WriteLine($"У методі після заміни масиву: {values[0]:F2}");
    }

    static void RunTypeExperiment(double[] prices, int count)
    {
        int number = 15;
        Console.WriteLine($"Початкове число: {number}");
        ChangeValue(number);
        Console.WriteLine($"Після виклику без ref: {number}");
        ChangeByRef(ref number);
        Console.WriteLine($"Після виклику з ref: {number}");

        // Окремий тестовий масив: ціни магазину не змінюються.
        double[] demo = { count > 0 ? prices[0] : 100.0, 200.0 };
        Console.WriteLine($"\nПерший елемент до виклику: {demo[0]:F2}");
        ChangeArrayElement(demo);
        Console.WriteLine($"Після зміни елемента: {demo[0]:F2}");
        ReplaceLocalArray(demo);
        Console.WriteLine($"Після заміни локального посилання: {demo[0]:F2}");
        Console.WriteLine("Висновок: значення int копіюється, ref змінює аргумент,");
        Console.WriteLine("а копія посилання на масив дозволяє змінювати його елементи.");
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
        Console.WriteLine("4 - Додати ціну товару до масиву");
        Console.WriteLine("5 - Показати масив цін");
        Console.WriteLine("6 - Видалити ціну з масиву");
        Console.WriteLine("7 - Статистика цін");
        Console.WriteLine("8 - Дослід: передавання аргументів");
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
