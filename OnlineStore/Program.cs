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
            Console.Clear();

            Console.WriteLine("=== Інтернет-магазин ===");
            Console.WriteLine("1 - Про програму");
            Console.WriteLine("2 - Розрахунок вартості товару");
            Console.WriteLine("3 - Таблиця цін");
            Console.WriteLine("0 - Вихід");
            Console.Write("Оберіть пункт: ");

            switch (Console.ReadLine())
            {
                case "1":
                    Console.WriteLine("Інтернет-магазин");
                    break;

                case "2":
                    Console.WriteLine("Розрахунок вартості");
                    break;

                case "3":
                    Console.WriteLine("Таблиця цін");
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
                Console.WriteLine("Натисніть Enter...");
                Console.ReadLine();
            }
        }
    }
}