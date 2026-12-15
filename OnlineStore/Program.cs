using System;
using System.Text;
using System.Globalization;

namespace OnlineStore;

class Program
{
    const int Capacity = 100;
    static int[] ids = new int[Capacity];
    static string[] articles = new string[Capacity];
    static string[] names = new string[Capacity];
    static int[] categoryIds = new int[Capacity];
    static double[] prices = new double[Capacity];
    static double[] discounts = new double[Capacity];
    static string[] stocks = new string[Capacity];
    static int[] ratings = new int[Capacity];
    static bool[] inStock = new bool[Capacity];
    static int count = 0;
    static int nextId = 1;

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        double[] productPrices = new double[Capacity];
        int seriesCount = 0;
        bool running = true;

        while (running)
        {
            ShowMenu();

            switch (Console.ReadLine())
            {
                case "1":
                    ShowAllProducts();
                    break;

                case "2":
                    AddProduct();
                    break;

                case "3":
                    SearchProducts();
                    break;

                case "4":
                    EditProduct();
                    break;

                case "5":
                    DeleteProduct();
                    break;

                case "6":
                    ShowProductSummary();
                    break;

                case "12":
                    ShowPriceTable();
                    break;

                case "13":
                    AddPrice(productPrices, ref seriesCount);
                    break;

                case "14":
                    ShowPrices(productPrices, seriesCount);
                    break;

                case "15":
                    RemovePrice(productPrices, ref seriesCount);
                    break;

                case "7":
                    ShowStatistics(productPrices, seriesCount);
                    break;

                case "8":
                    RunTypeExperiment(productPrices, seriesCount);
                    break;

                case "9":
                    ShowAbout();
                    break;

                case "10":
                    ShowCost();
                    break;

                case "11":
                    SeedSampleProducts();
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

    static string ReadText(string prompt, int maxLength)
    {
        while (true)
        {
            Console.Write(prompt);
            string value = (Console.ReadLine() ?? "").Trim();
            if (value.Length > 0 && value.Length <= maxLength && !value.Contains(';'))
                return value;
            Console.WriteLine($"Введіть від 1 до {maxLength} символів без крапки з комою.");
        }
    }

    static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string answer = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (answer == "так" || answer == "т") return true;
            if (answer == "ні" || answer == "н") return false;
            Console.WriteLine("Введіть так або ні.");
        }
    }

    static bool ArticleExists(string article)
    {
        for (int i = 0; i < count; i++)
            if (string.Equals(articles[i], article, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    static void AddProduct()
    {
        if (count >= Capacity)
        {
            Console.WriteLine("Сховище заповнене.");
            return;
        }

        string article;
        do
        {
            article = ReadText("Артикул: ", 20);
            if (!ArticleExists(article)) break;
            Console.WriteLine("Товар із таким артикулом уже існує.");
        } while (true);

        string name = ReadText("Назва товару: ", 60);
        int category = ReadInt("Код категорії: ", 1, int.MaxValue);
        double price = ReadDouble("Ціна, грн: ", 0.01, 1000000);
        double discount = ReadDouble("Знижка, %: ", 0, 100);
        // За умовою залишок зберігається рядком, але містить ціле число.
        string stock = ReadInt("Залишок, шт.: ", 0, 100000).ToString(CultureInfo.InvariantCulture);
        int rating = ReadInt("Рейтинг (1–5): ", 1, 5);
        bool available;
        while (true)
        {
            available = ReadYesNo("Є в наявності (так/ні): ");
            if (available == (stock != "0")) break;
            Console.WriteLine("Наявність має відповідати залишку на складі.");
        }

        ids[count] = nextId;
        articles[count] = article;
        names[count] = name;
        categoryIds[count] = category;
        prices[count] = price;
        discounts[count] = discount;
        stocks[count] = stock;
        ratings[count] = rating;
        inStock[count] = available;
        count++;
        nextId++;
        Console.WriteLine($"Додано товар №{ids[count - 1]}.");
    }

    static int FindIndexById(int[] ids, int count, int id)
    {
        for (int i = 0; i < count; i++)
            if (ids[i] == id) return i;
        return -1;
    }

    static void EditProduct()
    {
        if (count == 0)
        {
            Console.WriteLine("Сховище товарів порожнє.");
            return;
        }

        int id = ReadInt("Введіть ID товару: ", 1, int.MaxValue);
        int index = FindIndexById(ids, count, id);
        if (index < 0)
        {
            Console.WriteLine("Товар із таким ID не знайдено.");
            return;
        }

        PrintProductHeader();
        PrintProductRow(index);
        Console.WriteLine("Порожній Enter залишає поле без змін. ID не змінюється.");
        string article;
        while (true)
        {
            article = ReadEditedText("Артикул", articles[index], 20);
            bool duplicate = false;
            for (int i = 0; i < count; i++)
            {
                if (i != index && string.Equals(articles[i], article, StringComparison.OrdinalIgnoreCase))
                {
                    duplicate = true;
                    break;
                }
            }
            if (!duplicate) break;
            Console.WriteLine("Інший товар уже має такий артикул.");
        }
        string name = ReadEditedText("Назва товару", names[index], 60);
        int category = ReadEditedInt("Код категорії", categoryIds[index], 1, int.MaxValue);
        double price = ReadEditedDouble("Ціна, грн", prices[index], 0.01, 1000000);
        double discount = ReadEditedDouble("Знижка, %", discounts[index], 0, 100);
        int quantity = ReadEditedInt("Залишок, шт.", int.Parse(stocks[index], CultureInfo.InvariantCulture), 0, 100000);
        string stock = quantity.ToString(CultureInfo.InvariantCulture);
        int rating = ReadEditedInt("Рейтинг (1–5)", ratings[index], 1, 5);
        bool available;
        while (true)
        {
            Console.Write($"Є в наявності [{(inStock[index] ? "так" : "ні")}]: ");
            string answer = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (answer == "") available = inStock[index];
            else if (answer == "так" || answer == "т") available = true;
            else if (answer == "ні" || answer == "н") available = false;
            else { Console.WriteLine("Введіть так або ні."); continue; }
            if (available == (quantity > 0)) break;
            Console.WriteLine("Наявність має відповідати залишку на складі.");
        }

        if (!ReadYesNo("Зберегти зміни (так/ні)? "))
        {
            Console.WriteLine("Редагування скасовано.");
            return;
        }

        articles[index] = article;
        names[index] = name;
        categoryIds[index] = category;
        prices[index] = price;
        discounts[index] = discount;
        stocks[index] = stock;
        ratings[index] = rating;
        inStock[index] = available;
        Console.WriteLine($"Товар №{id} оновлено.");
    }

    static string ReadEditedText(string label, string previous, int maxLength)
    {
        while (true)
        {
            Console.Write($"{label} [{previous}]: ");
            string input = (Console.ReadLine() ?? "").Trim();
            if (input.Length == 0) return previous;
            if (input.Length <= maxLength && !input.Contains(';')) return input;
            Console.WriteLine($"Максимум {maxLength} символів, без крапки з комою.");
        }
    }

    static int ReadEditedInt(string label, int previous, int min, int max)
    {
        while (true)
        {
            Console.Write($"{label} [{previous}]: ");
            string input = (Console.ReadLine() ?? "").Trim();
            if (input.Length == 0) return previous;
            if (int.TryParse(input, out int value) && value >= min && value <= max) return value;
            Console.WriteLine($"Введіть ціле число від {min} до {max}.");
        }
    }

    static double ReadEditedDouble(string label, double previous, double min, double max)
    {
        while (true)
        {
            Console.Write($"{label} [{previous}]: ");
            string input = (Console.ReadLine() ?? "").Trim().Replace(',', '.');
            if (input.Length == 0) return previous;
            if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                && double.IsFinite(value) && value >= min && value <= max) return value;
            Console.WriteLine($"Введіть число від {min} до {max}.");
        }
    }

    static void DeleteProduct()
    {
        if (count == 0)
        {
            Console.WriteLine("Сховище порожнє, видаляти нічого.");
            return;
        }
        int id = ReadInt("ID товару для видалення: ", 1, int.MaxValue);
        int index = FindIndexById(ids, count, id);
        if (index < 0)
        {
            Console.WriteLine("Товар із таким ID не знайдено.");
            return;
        }
        PrintProductHeader();
        PrintProductRow(index);
        if (!ReadYesNo($"Видалити товар №{id} (так/ні)? "))
        {
            Console.WriteLine("Видалення скасовано.");
            return;
        }
        RemoveProductAt(index);
        Console.WriteLine($"Товар №{id} видалено. Залишилося записів: {count}.");
    }

    static void RemoveProductAt(int index)
    {
        // Зсуваємо всі поля разом, щоб не порушити відповідність записів.
        for (int i = index; i < count - 1; i++)
        {
            ids[i] = ids[i + 1];
            articles[i] = articles[i + 1];
            names[i] = names[i + 1];
            categoryIds[i] = categoryIds[i + 1];
            prices[i] = prices[i + 1];
            discounts[i] = discounts[i + 1];
            stocks[i] = stocks[i + 1];
            ratings[i] = ratings[i + 1];
            inStock[i] = inStock[i + 1];
        }
        count--;
        ids[count] = 0;
        articles[count] = names[count] = stocks[count] = "";
        categoryIds[count] = ratings[count] = 0;
        prices[count] = discounts[count] = 0;
        inStock[count] = false;
        // nextId не зменшується: номери видалених записів не використовуємо повторно.
    }

    static bool CalculateProductSummary(int[] ids, double[] prices, double[] discounts,
        string[] stocks, int count, out int discountedCount, out double total,
        out double discountedTotal, out double min, out int minId,
        out double max, out int maxId, out double average)
    {
        discountedCount = minId = maxId = 0;
        total = discountedTotal = min = max = average = 0;
        if (count == 0) return false;
        min = max = prices[0];
        minId = maxId = ids[0];
        double sumPrices = 0;
        for (int i = 0; i < count; i++)
        {
            double price = prices[i];
            if (discounts[i] > 0) discountedCount++;
            int quantity = int.Parse(stocks[i], CultureInfo.InvariantCulture);
            total += CalculateCost(price, quantity, 0);
            discountedTotal += CalculateCost(price, quantity, discounts[i]);
            sumPrices += price;
            if (price < min) { min = price; minId = ids[i]; }
            if (price > max) { max = price; maxId = ids[i]; }
        }
        average = sumPrices / count;
        return true;
    }

    static void ShowProductSummary()
    {
        if (!CalculateProductSummary(ids, prices, discounts, stocks, count,
            out int discountedCount, out double total, out double discountedTotal,
            out double min, out int minId, out double max, out int maxId, out double average))
        {
            Console.WriteLine("Сховище порожнє. Підсумки відсутні.");
            return;
        }
        Console.WriteLine($"Кількість записів: {count}");
        Console.WriteLine($"Товарів зі знижкою: {discountedCount}");
        Console.WriteLine($"Вартість складу без знижок: {total:F2} грн");
        Console.WriteLine($"Вартість складу зі знижками: {discountedTotal:F2} грн");
        Console.WriteLine($"Мінімальна ціна: {min:F2} грн (ID {minId})");
        Console.WriteLine($"Максимальна ціна: {max:F2} грн (ID {maxId})");
        Console.WriteLine($"Середня ціна: {average:F2} грн");
        if (discountedCount > 0)
        {
            Console.WriteLine("Товари зі знижкою:");
            PrintProductHeader();
            for (int i = 0; i < count; i++)
                if (discounts[i] > 0) PrintProductRow(i);
        }
    }

    static void SearchProducts()
    {
        if (count == 0)
        {
            Console.WriteLine("Сховище товарів порожнє.");
            return;
        }

        Console.WriteLine("1 - За частиною назви");
        Console.WriteLine("2 - За діапазоном ціни");
        int mode = ReadInt("Оберіть спосіб пошуку: ", 1, 2);
        if (mode == 1)
            SearchByName(ReadText("Частина назви: ", 60));
        else
        {
            double from = ReadDouble("Мінімальна ціна: ", 0, 1000000);
            double to = ReadDouble("Максимальна ціна: ", 0, 1000000);
            if (from > to)
            {
                Console.WriteLine("Помилка: нижня межа більша за верхню.");
                return;
            }
            SearchByPriceRange(from, to);
        }
    }

    static void SearchByName(string query)
    {
        int found = 0;
        for (int i = 0; i < count; i++)
        {
            // Нечутливість до регістру додамо в лабораторній 13.
            if (names[i].Contains(query))
            {
                if (found == 0) PrintProductHeader();
                PrintProductRow(i);
                found++;
            }
        }
        PrintSearchResult(found);
    }

    static void SearchByPriceRange(double from, double to)
    {
        int found = 0;
        for (int i = 0; i < count; i++)
        {
            if (prices[i] >= from && prices[i] <= to)
            {
                if (found == 0) PrintProductHeader();
                PrintProductRow(i);
                found++;
            }
        }
        PrintSearchResult(found);
    }

    static void PrintSearchResult(int found)
    {
        if (found == 0)
            Console.WriteLine("Товарів не знайдено.");
        else
        {
            Console.WriteLine(new string('-', 107));
            Console.WriteLine($"Знайдено товарів: {found}.");
        }
    }

    static void ShowAllProducts()
    {
        ShowStorageStatus();
        if (count == 0)
        {
            Console.WriteLine("Сховище товарів порожнє.");
            return;
        }

        PrintProductHeader();
        for (int i = 0; i < count; i++)
        {
            PrintProductRow(i);
        }
        Console.WriteLine(new string('-', 107));
        Console.WriteLine($"Товарів зі знижкою: {CountDiscountedProducts(discounts, count)}");
        Console.WriteLine($"Загальна вартість складу без знижок: {CalculateStockValue(prices, discounts, stocks, count, false):F2} грн");
        Console.WriteLine($"Загальна вартість складу зі знижками: {CalculateStockValue(prices, discounts, stocks, count, true):F2} грн");
    }

    static int CountDiscountedProducts(double[] discounts, int count)
    {
        int result = 0;
        for (int i = 0; i < count; i++)
            if (discounts[i] > 0) result++;
        return result;
    }

    static double CalculateStockValue(double[] prices, double[] discounts,
        string[] stocks, int count, bool applyDiscount)
    {
        double total = 0;
        for (int i = 0; i < count; i++)
        {
            if (int.TryParse(stocks[i], NumberStyles.None,
                CultureInfo.InvariantCulture, out int quantity) && quantity >= 0)
                total += CalculateCost(prices[i], quantity, applyDiscount ? discounts[i] : 0);
        }
        return total;
    }

    static void SeedSampleProducts()
    {
        string[] sampleArticles = { "EL-001", "EL-002", "EL-003", "BK-001", "HM-001", "HM-002" };
        string[] sampleNames = { "Навушники", "Клавіатура", "Миша", "Блокнот", "Настільна лампа", "Чашка" };
        int[] sampleCategories = { 1, 1, 1, 2, 3, 3 };
        double[] samplePrices = { 1200, 850, 450, 100, 750, 200 };
        double[] sampleDiscounts = { 10, 0, 15, 0, 20, 5 };
        int[] sampleStocks = { 5, 8, 0, 20, 4, 10 };
        int[] sampleRatings = { 5, 4, 4, 5, 5, 4 };

        int added = 0;
        for (int i = 0; i < sampleArticles.Length && count < Capacity; i++)
        {
            if (ArticleExists(sampleArticles[i])) continue;
            ids[count] = nextId++;
            articles[count] = sampleArticles[i];
            names[count] = sampleNames[i];
            categoryIds[count] = sampleCategories[i];
            prices[count] = samplePrices[i];
            discounts[count] = sampleDiscounts[i];
            stocks[count] = sampleStocks[i].ToString(CultureInfo.InvariantCulture);
            ratings[count] = sampleRatings[i];
            inStock[count] = sampleStocks[i] > 0;
            count++;
            added++;
        }
        Console.WriteLine($"Додано тестових товарів: {added}. Наявні артикули не дублюються.");
        ShowStorageStatus();
    }

    static void PrintProductHeader()
    {
        Console.WriteLine($"{"ID",4} | {"Артикул",12} | {"Назва",20} | {"Кат.",10} | {"Ціна, грн",10} | {"Знижка",7} | {"Залишок",7} | {"Рейтинг",7} | {"Наявн.",6}");
        Console.WriteLine(new string('-', 107));
    }

    static void PrintProductRow(int i)
    {
        string article = articles[i].Length > 12 ? articles[i].Substring(0, 9) + "..." : articles[i];
        string name = names[i].Length > 20 ? names[i].Substring(0, 17) + "..." : names[i];
        string available = inStock[i] ? "так" : "ні";
        Console.WriteLine($"{ids[i],4} | {article,12} | {name,-20} | {categoryIds[i],10} | {prices[i],10:F2} | {discounts[i],6:F1}% | {stocks[i],7} | {ratings[i],7} | {available,6}");
    }

    static void ShowStorageStatus()
    {
        Console.WriteLine($"Записів у сховищі: {count} із {Capacity}.");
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
        Console.WriteLine("1 - Показати всі товари");
        Console.WriteLine("2 - Додати товар");
        Console.WriteLine("3 - Пошук товарів");
        Console.WriteLine("4 - Редагувати товар за ID");
        Console.WriteLine("5 - Видалити товар за ID");
        Console.WriteLine("6 - Підсумки товарів");
        Console.WriteLine("7 - Статистика цін");
        Console.WriteLine("8 - Дослід: передавання аргументів");
        Console.WriteLine("9 - Про програму");
        Console.WriteLine("10 - Розрахунок вартості товару");
        Console.WriteLine("11 - Додати тестові товари");
        Console.WriteLine("12 - Таблиця цін");
        Console.WriteLine("13 - Додати ціну товару до масиву");
        Console.WriteLine("14 - Показати масив цін");
        Console.WriteLine("15 - Видалити ціну з масиву");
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
