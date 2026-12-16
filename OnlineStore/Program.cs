using System;
using System.Text;
using System.Globalization;
using System.IO;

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

    const int CategoryCapacity = 20;
    static int[] catIds = new int[CategoryCapacity];
    static string[] catNames = new string[CategoryCapacity];
    static bool[] catActive = new bool[CategoryCapacity];
    static int catCount = 0;
    static int nextCatId = 1;

    const int UserCapacity = 30;
    static int[] userIds = new int[UserCapacity];
    static string[] userLogins = new string[UserCapacity];
    static int[] userPasswordHashes = new int[UserCapacity];
    static string[] userFullNames = new string[UserCapacity];
    static string[] userRoles = new string[UserCapacity];
    static bool[] userActive = new bool[UserCapacity];
    static int userCount = 0;
    static int nextUserId = 1;
    static int currentUserIndex = -1;
    static bool storeDirty = false;
    static bool usersDirty = false;
    static bool startupLoadFailed = false;

    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        if (args.Length == 1 && args[0] == "--self-test")
        {
            RunSelfTests();
            return;
        }
        try
        {
            RunApplication();
        }
        catch (EndOfStreamException)
        {
            Console.WriteLine("Введення завершено. Незбережені зміни не записано.");
            Environment.ExitCode = 1;
        }
    }

    static void RunApplication()
    {
        SeedCategories();
        EnsureDefaultAdmin();
        LoadOnStartup();
        double[] productPrices = new double[Capacity];
        int seriesCount = 0;
        bool running = true;

        while (running)
        {
            if (currentUserIndex < 0)
            {
                running = RunAuthScreen();
                continue;
            }

            ShowMenu();

            string? choice = Console.ReadLine();
            // Дозволені дії звичайного користувача: перегляд, пошук, зведення та акаунт.
            if (!IsAdmin() && choice != "1" && choice != "3" && choice != "6" &&
                choice != "21" && choice != "22" && choice != "0" && choice != null)
            {
                Console.WriteLine("Ця дія доступна лише адміністратору.");
                Pause();
                continue;
            }

            switch (choice)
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
                    ShowPivotTable();
                    break;

                case "19":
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
                    SaveData();
                    break;

                case "23":
                    ShowStatistics(productPrices, seriesCount);
                    break;

                case "8":
                    LoadData();
                    break;

                case "24":
                    RunTypeExperiment(productPrices, seriesCount);
                    break;

                case "9":
                    CsvMenu();
                    break;

                case "25":
                    ShowAbout();
                    break;

                case "10":
                    ShowCost();
                    break;

                case "11":
                    SeedSampleProducts();
                    break;

                case "16":
                    ShowCategories();
                    break;

                case "17":
                    AddCategory();
                    break;

                case "18":
                    DisableCategory();
                    break;

                case "20":
                    InspectTextEncoding();
                    break;

                case "21":
                    if (IsAdmin() && (storeDirty || usersDirty) &&
                        ReadYesNo("Зберегти зміни перед виходом з акаунта (так/ні)? ") && !TrySaveData())
                        break;
                    currentUserIndex = -1;
                    Console.WriteLine("Ви вийшли з облікового запису.");
                    break;

                case "22":
                    ChangePassword();
                    break;

                case "0":
                    running = !ConfirmExit();
                    break;

                case null:
                    if (storeDirty || usersDirty) Console.WriteLine("Увага: є незбережені зміни.");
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

    static void SeedCategories()
    {
        if (catCount != 0) return;
        string[] initialNames = { "Електроніка", "Канцтовари", "Для дому", "Одяг" };
        for (int i = 0; i < initialNames.Length; i++)
        {
            catIds[catCount] = nextCatId++;
            catNames[catCount] = initialNames[i];
            catActive[catCount] = true;
            catCount++;
        }
    }

    static int FindCategoryIndex(int id)
    {
        for (int i = 0; i < catCount; i++)
            if (catIds[i] == id) return i;
        return -1;
    }

    static void ShowCategories()
    {
        if (catCount == 0)
        {
            Console.WriteLine("Довідник категорій порожній.");
            return;
        }
        Console.WriteLine($"{"Код",4} | {Fit("Назва",30)} | Статус");
        for (int i = 0; i < catCount; i++)
            Console.WriteLine($"{catIds[i],4} | {Fit(catNames[i],30)} | {(catActive[i] ? "активна" : "вимкнена")}");
    }

    static void AddCategory()
    {
        if (!EnsureAuthenticated(true)) return;
        if (catCount >= CategoryCapacity)
        {
            Console.WriteLine("Довідник заповнений.");
            return;
        }
        if (!CanAllocateId(nextCatId))
        {
            Console.WriteLine("Вичерпано доступні ID категорій.");
            return;
        }
        string name = ReadText("Назва категорії: ", 30, true);
        for (int i = 0; i < catCount; i++)
        {
            if (string.Equals(catNames[i], name, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Така категорія вже існує.");
                return;
            }
        }
        catIds[catCount] = nextCatId++;
        catNames[catCount] = name;
        catActive[catCount] = true;
        catCount++;
        storeDirty = true;
        Console.WriteLine($"Додано категорію №{catIds[catCount - 1]}.");
    }

    static bool IsActiveCategory(int id)
    {
        int index = FindCategoryIndex(id);
        return index >= 0 && catActive[index];
    }

    static bool HasActiveCategories()
    {
        for (int i = 0; i < catCount; i++)
            if (catActive[i]) return true;
        return false;
    }

    static string CategoryName(int id)
    {
        int index = FindCategoryIndex(id);
        if (index < 0) return "Невідома";
        return catNames[index] + (catActive[index] ? "" : " (вимкн.)");
    }

    static void DisableCategory()
    {
        if (!EnsureAuthenticated(true)) return;
        if (catCount == 0)
        {
            Console.WriteLine("Довідник порожній.");
            return;
        }
        ShowCategories();
        int id = ReadInt("Код категорії: ", 1, int.MaxValue);
        int index = FindCategoryIndex(id);
        if (index < 0 || !catActive[index])
        {
            Console.WriteLine("Активну категорію не знайдено.");
            return;
        }
        if (!ReadYesNo("Вимкнути категорію (так/ні)? ")) return;
        catActive[index] = false;
        storeDirty = true;
        Console.WriteLine("Категорію вимкнено. Старі товари збережено.");
    }

    static int ReadCategoryId()
    {
        ShowCategories();
        while (true)
        {
            int id = ReadInt("Оберіть код категорії: ", 1, int.MaxValue);
            if (IsActiveCategory(id)) return id;
            Console.WriteLine("Категорію не знайдено або вона вимкнена.");
        }
    }

    // Прибираємо крайні пробіли, стискаємо внутрішні та нормалізуємо Unicode.
    static string Normalize(string input)
    {
        StringBuilder result = new StringBuilder();
        bool pendingSpace = false;
        foreach (char c in input)
        {
            if (char.IsWhiteSpace(c))
            {
                if (result.Length > 0) pendingSpace = true;
            }
            else
            {
                if (pendingSpace) result.Append(' ');
                result.Append(c);
                pendingSpace = false;
            }
        }
        return result.ToString().Normalize(NormalizationForm.FormC);
    }

    static bool TryNormalizeText(string raw, int maxLength, bool requireLetter, out string value, bool allowSeparator = false)
    {
        value = "";
        foreach (char c in raw)
        {
            if ((char.IsControl(c) && c != '\t') || (!allowSeparator && c == ';') ||
                char.GetUnicodeCategory(c) == UnicodeCategory.Format)
                return false;
        }
        try { value = Normalize(raw); }
        catch (ArgumentException) { return false; }
        if (value.Length == 0 || value.Length > maxLength) return false;
        if (!requireLetter) return true;
        foreach (char c in value)
            if (char.IsLetter(c)) return true;
        return false;
    }

    static string ReadText(string prompt, int maxLength, bool requireLetter = false, bool allowSeparator = false)
    {
        while (true)
        {
            Console.Write(prompt);
            string raw = ReadRequiredLine();
            if (TryNormalizeText(raw, maxLength, requireLetter, out string value, allowSeparator)) return value;
            Console.WriteLine($"Введіть коректний текст (1–{maxLength} символів, без службових символів)." +
                (allowSeparator ? "" : " Крапка з комою не дозволена.") +
                (requireLetter ? " Потрібна хоча б одна літера." : ""));
        }
    }

    static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string answer = (ReadRequiredLine()).Trim().ToLowerInvariant();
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
        if (!EnsureAuthenticated(true)) return;
        if (count >= Capacity)
        {
            Console.WriteLine("Сховище заповнене.");
            return;
        }

        if (!CanAllocateId(nextId))
        {
            Console.WriteLine("Вичерпано доступні ID товарів.");
            return;
        }
        if (!HasActiveCategories())
        {
            Console.WriteLine("Спочатку додайте активну категорію.");
            return;
        }

        string article;
        do
        {
            article = ReadText("Артикул: ", 20);
            if (!ArticleExists(article)) break;
            Console.WriteLine("Товар із таким артикулом уже існує.");
        } while (true);

        string name = ReadText("Назва товару: ", 60, true, true);
        int category = ReadCategoryId();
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
        storeDirty = true;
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
        if (!EnsureAuthenticated(true)) return;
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
        string name = ReadEditedText("Назва товару", names[index], 60, true, true);
        ShowCategories();
        int category;
        while (true)
        {
            category = ReadEditedInt("Код категорії", categoryIds[index], 1, int.MaxValue);
            if (category == categoryIds[index] || IsActiveCategory(category)) break;
            Console.WriteLine("Оберіть активну категорію або залиште попередню.");
        }
        double price = ReadEditedDouble("Ціна, грн", prices[index], 0.01, 1000000);
        double discount = ReadEditedDouble("Знижка, %", discounts[index], 0, 100);
        int quantity = ReadEditedInt("Залишок, шт.", int.Parse(stocks[index], CultureInfo.InvariantCulture), 0, 100000);
        string stock = quantity.ToString(CultureInfo.InvariantCulture);
        int rating = ReadEditedInt("Рейтинг (1–5)", ratings[index], 1, 5);
        bool available;
        while (true)
        {
            Console.Write($"Є в наявності [{(inStock[index] ? "так" : "ні")}]: ");
            string answer = (ReadRequiredLine()).Trim().ToLowerInvariant();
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
        storeDirty = true;
        Console.WriteLine($"Товар №{id} оновлено.");
    }

    static string ReadEditedText(string label, string previous, int maxLength, bool requireLetter = false, bool allowSeparator = false)
    {
        while (true)
        {
            Console.Write($"{label} [{previous}]: ");
            string input = ReadRequiredLine();
            if (input.Length == 0) return previous;
            if (TryNormalizeText(input, maxLength, requireLetter, out string value, allowSeparator)) return value;
            Console.WriteLine($"Введіть коректний текст (1–{maxLength} символів)." +
                (requireLetter ? " Потрібна хоча б одна літера." : ""));
        }
    }

    static int ReadEditedInt(string label, int previous, int min, int max)
    {
        while (true)
        {
            Console.Write($"{label} [{previous}]: ");
            string input = (ReadRequiredLine()).Trim();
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
            string input = (ReadRequiredLine()).Trim().Replace(',', '.');
            if (input.Length == 0) return previous;
            if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                && double.IsFinite(value) && value >= min && value <= max) return value;
            Console.WriteLine($"Введіть число від {min} до {max}.");
        }
    }

    static void DeleteProduct()
    {
        if (!EnsureAuthenticated(true)) return;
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
        storeDirty = true;
        Console.WriteLine($"Товар №{id} видалено. Залишилося записів: {count}.");
    }

    static void RemoveProductAt(int index)
    {
        if (index < 0 || index >= count) return;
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
        if (!EnsureAuthenticated(false)) return;
        if (count == 0)
        {
            Console.WriteLine("Сховище товарів порожнє.");
            return;
        }

        Console.WriteLine("1 - За частиною назви або артикулу");
        Console.WriteLine("2 - За діапазоном ціни");
        Console.WriteLine("3 - За початком назви або артикулу");
        int mode = ReadInt("Оберіть спосіб пошуку: ", 1, 3);
        if (mode == 1 || mode == 3)
            SearchByName(ReadText("Пошуковий текст: ", 60, false, true), mode == 3);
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

    // Однакове подання пробілів, Unicode та варіантів апострофа.
    static string SearchKey(string text)
    {
        return Normalize(text).Replace('’', '\'').Replace('ʼ', '\'');
    }

    static bool TextMatches(string text, string query, bool prefix)
    {
        string key = SearchKey(text);
        string pattern = SearchKey(query);
        if (pattern.Length == 0) return false;
        return prefix
            ? key.StartsWith(pattern, StringComparison.OrdinalIgnoreCase)
            : key.Contains(pattern, StringComparison.OrdinalIgnoreCase);
    }

    static void SearchByName(string query, bool prefix)
    {
        int found = 0;
        for (int i = 0; i < count; i++)
        {
            if (TextMatches(names[i], query, prefix) ||
                TextMatches(articles[i], query, prefix))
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
            Console.WriteLine(new string('-', ProductTableWidth));
            Console.WriteLine($"Знайдено товарів: {found}.");
        }
    }

    static void ShowAllProducts()
    {
        if (!EnsureAuthenticated(false)) return;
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
        Console.WriteLine(new string('-', ProductTableWidth));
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
        if (!EnsureAuthenticated(true)) return;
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
            if (ArticleExists(sampleArticles[i]) || !IsActiveCategory(sampleCategories[i])) continue;
            if (!CanAllocateId(nextId))
            {
                Console.WriteLine("Вичерпано доступні ID товарів.");
                break;
            }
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
        if (added > 0) storeDirty = true;
        Console.WriteLine($"Додано тестових товарів: {added}. Наявні артикули не дублюються.");
        ShowStorageStatus();
    }

    // Форматування тексту до заданої ширини без розриву сурогатної пари.
    static string Fit(string value, int width, bool right = false)
    {
        if (width <= 0) return "";
        value ??= "";
        if (value.Length > width)
        {
            if (width <= 3) return new string('.', width);
            int cut = width - 3;
            if (char.IsHighSurrogate(value[cut - 1])) cut--;
            value = value.Substring(0, cut) + "...";
        }
        return right ? value.PadLeft(width) : value.PadRight(width);
    }

    const int ProductTableWidth = 117;

    static void PrintProductHeader()
    {
        Console.WriteLine($"{"ID",4} | {Fit("Артикул",12,true)} | {Fit("Назва",20)} | {Fit("Категорія",20)} | {"Ціна, грн",10} | {"Знижка",7} | {Fit("Залишок",7,true)} | {"Рейтинг",7} | {"Наявн.",6}");
        Console.WriteLine(new string('-', ProductTableWidth));
    }

    static void PrintProductRow(int i)
    {
        string available = inStock[i] ? "так" : "ні";
        Console.WriteLine($"{ids[i],4} | {Fit(articles[i],12,true)} | {Fit(names[i],20)} | {Fit(CategoryName(categoryIds[i]),20)} | {prices[i],10:F2} | {discounts[i],6:F1}% | {Fit(stocks[i],7,true)} | {ratings[i],7} | {available,6}");
    }

    static void ShowStorageStatus()
    {
        Console.WriteLine($"Записів у сховищі: {count} із {Capacity}.");
    }

    static void AddPrice(double[] prices, ref int count)
    {
        if (!EnsureAuthenticated(true)) return;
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
        if (!EnsureAuthenticated(true)) return;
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
            string input = (ReadRequiredLine()).Trim().Replace(',', '.');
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
            if (int.TryParse(ReadRequiredLine(), out int value)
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

    // Рядки — категорії, стовпці — наявність товару.
    // Один метод будує таблицю для обох режимів.
    static double[,] BuildPivotGrid(bool sumMode, out int skipped)
    {
        double[,] grid = new double[CategoryCapacity, 2];
        skipped = 0;
        for (int i = 0; i < count; i++)
        {
            int row = FindCategoryIndex(categoryIds[i]);
            if (row < 0)
            {
                skipped++;
                continue;
            }
            int col = inStock[i] ? 0 : 1;
            if (sumMode)
            {
                if (int.TryParse(stocks[i], NumberStyles.None,
                    CultureInfo.InvariantCulture, out int quantity) && quantity >= 0)
                    grid[row, col] += CalculateCost(prices[i], quantity, discounts[i]);
                else
                    skipped++;
            }
            else
                grid[row, col]++;
        }
        return grid;
    }

    static void PrintPivotGrid(double[,] grid, bool sumMode)
    {
        int rows = catCount;
        int cols = grid.GetLength(1);
        string format = sumMode ? "F2" : "F0";
        double rowGrandTotal = 0;
        double columnGrandTotal = 0;
        double[] colTotals = new double[2];

        Console.WriteLine(sumMode
            ? "Вартість залишків зі знижками (грн)"
            : "Кількість записів товарів (шт.)");
        Console.WriteLine($"{"Категорія",-25} | {"В наявності",15} | {"Немає",15} | {"Разом",15}");
        Console.WriteLine(new string('-', 79));
        // Перший обхід — по рядках.
        for (int i = 0; i < rows; i++)
        {
            double rowTotal = 0;
            string label = CategoryName(catIds[i]);
            Console.Write(Fit(label, 25));
            for (int j = 0; j < cols; j++)
            {
                rowTotal += grid[i, j];
                Console.Write($" | {grid[i, j].ToString(format),15}");
            }
            rowGrandTotal += rowTotal;
            Console.WriteLine($" | {rowTotal.ToString(format),15}");
        }
        // Незалежний обхід — по стовпцях.
        for (int j = 0; j < cols; j++)
        {
            for (int i = 0; i < rows; i++)
                colTotals[j] += grid[i, j];
            columnGrandTotal += colTotals[j];
        }
        Console.WriteLine(new string('-', 79));
        Console.Write($"{"Усього",-25}");
        for (int j = 0; j < cols; j++)
            Console.Write($" | {colTotals[j].ToString(format),15}");
        Console.WriteLine($" | {columnGrandTotal.ToString(format),15}");

        bool equal = Math.Abs(rowGrandTotal - columnGrandTotal)
            <= (sumMode ? 0.005 : 0);
        Console.WriteLine($"Підсумок рядків: {rowGrandTotal.ToString(format)}");
        Console.WriteLine($"Підсумок стовпців: {columnGrandTotal.ToString(format)}");
        Console.WriteLine(equal ? "Підсумки збігаються." : "Помилка: підсумки не збігаються.");
    }

    static void ShowPivotTable()
    {
        if (!EnsureAuthenticated(false)) return;
        if (catCount == 0)
        {
            Console.WriteLine("Довідник категорій порожній.");
            return;
        }
        if (count == 0)
        {
            Console.WriteLine("Сховище товарів порожнє.");
            return;
        }
        Console.WriteLine("1 - Кількість товарів за категоріями та наявністю");
        Console.WriteLine("2 - Вартість складу зі знижками");
        int mode = ReadInt("Оберіть режим: ", 1, 2);
        bool sumMode = mode == 2;
        double[,] grid = BuildPivotGrid(sumMode, out int skipped);
        PrintPivotGrid(grid, sumMode);
        if (skipped > 0)
            Console.WriteLine($"Пропущено некоректних записів: {skipped}.");
    }

    static void ShowMenu()
    {
        Console.Clear();
        Console.WriteLine($"=== Інтернет-магазин — {userFullNames[currentUserIndex]} ({userRoles[currentUserIndex]}) ===");
        Console.WriteLine("1 - Показати всі товари");
        if (IsAdmin()) Console.WriteLine("2 - Додати товар");
        Console.WriteLine("3 - Пошук товарів");
        if (IsAdmin()) Console.WriteLine("4 - Редагувати товар за ID");
        if (IsAdmin()) Console.WriteLine("5 - Видалити товар за ID");
        Console.WriteLine("6 - Зведена таблиця за категоріями");
        if (IsAdmin()) Console.WriteLine("7 - Зберегти дані у файли");
        if (IsAdmin()) Console.WriteLine("23 - Статистика цін");
        if (IsAdmin()) Console.WriteLine("8 - Завантажити дані з файлів");
        if (IsAdmin()) Console.WriteLine("24 - Дослід: передавання аргументів");
        if (IsAdmin()) Console.WriteLine("9 - Обмін даними CSV");
        if (IsAdmin()) Console.WriteLine("25 - Про програму");
        if (IsAdmin()) Console.WriteLine("10 - Розрахунок вартості товару");
        if (IsAdmin()) Console.WriteLine("11 - Додати тестові товари");
        if (IsAdmin()) Console.WriteLine("12 - Таблиця цін");
        if (IsAdmin()) Console.WriteLine("13 - Додати ціну товару до масиву");
        if (IsAdmin()) Console.WriteLine("14 - Показати масив цін");
        if (IsAdmin()) Console.WriteLine("15 - Видалити ціну з масиву");
        if (IsAdmin()) Console.WriteLine("16 - Показати довідник категорій");
        if (IsAdmin()) Console.WriteLine("17 - Додати категорію");
        if (IsAdmin()) Console.WriteLine("18 - Вимкнути категорію");
        if (IsAdmin()) Console.WriteLine("19 - Підсумки товарів");
        if (IsAdmin()) Console.WriteLine("20 - Дослід кодів символів та UTF-8");
        Console.WriteLine("22 - Змінити пароль");
        Console.WriteLine("21 - Вийти з облікового запису");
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

    static string ReadRequiredLine()
    {
        return Console.ReadLine() ?? throw new EndOfStreamException();
    }

    static void Pause()
    {
        Console.WriteLine("Натисніть Enter...");
        Console.ReadLine();
    }

    static bool IsAuthenticated()
    {
        return currentUserIndex >= 0 && currentUserIndex < userCount && userActive[currentUserIndex];
    }

    static bool IsAdmin()
    {
        return IsAuthenticated() && userRoles[currentUserIndex] == "адміністратор";
    }

    static bool EnsureAuthenticated(bool requireAdmin)
    {
        if (!IsAuthenticated())
        {
            Console.WriteLine("Спочатку увійдіть у систему.");
            return false;
        }
        if (requireAdmin && !IsAdmin())
        {
            Console.WriteLine("Ця дія доступна лише адміністратору.");
            return false;
        }
        return true;
    }

    static void ChangePassword()
    {
        if (!EnsureAuthenticated(false)) return;
        string current = ReadPassword("Поточний пароль: ");
        if (PasswordHash(current) != userPasswordHashes[currentUserIndex])
        {
            Console.WriteLine("Неправильний поточний пароль.");
            return;
        }
        string next = ReadPassword("Новий пароль (4–64 символи): ");
        if (next.Length < 4 || next.Length > 64)
        {
            Console.WriteLine("Некоректна довжина пароля.");
            return;
        }
        if (next != ReadPassword("Повторіть новий пароль: "))
        {
            Console.WriteLine("Паролі не збігаються.");
            return;
        }
        userPasswordHashes[currentUserIndex] = PasswordHash(next);
        usersDirty = true;
        Console.WriteLine("Пароль успішно змінено.");
    }

    // Навчальний відбиток з кодів символів, не криптографічний захист.
    static int PasswordHash(string password)
    {
        int hash = 7;
        unchecked
        {
            for (int i = 0; i < password.Length; i++)
                hash = hash * 31 + (int)password[i];
        }
        return hash;
    }

    static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        // ReadKey не працює з перенаправленим вводом (наприклад, тестовим файлом).
        if (Console.IsInputRedirected) return ReadRequiredLine();
        StringBuilder password = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                    Console.Write("\b \b");
                }
                continue;
            }
            if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                Console.Write("*");
            }
        }
    }

    static void EnsureDefaultAdmin()
    {
        if (userCount != 0) return;
        userIds[0] = nextUserId++;
        userLogins[0] = "admin";
        userPasswordHashes[0] = PasswordHash("admin123");
        userFullNames[0] = "Адміністратор";
        userRoles[0] = "адміністратор";
        userActive[0] = true;
        userCount = 1;
    }

    static bool TryNormalizeLogin(string raw, out string login)
    {
        login = "";
        foreach (char c in raw)
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c) || c == ';' ||
                char.GetUnicodeCategory(c) == UnicodeCategory.Format)
                return false;
        }
        try { login = raw.Normalize(NormalizationForm.FormC); }
        catch (ArgumentException) { return false; }
        if (login.Length < 3 || login.Length > 20) return false;
        foreach (char c in login)
            if (!char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != '.')
                return false;
        return true;
    }

    static int FindUserByLogin(string login)
    {
        for (int i = 0; i < userCount; i++)
            if (string.Equals(userLogins[i], login, StringComparison.OrdinalIgnoreCase))
                return i;
        return -1;
    }

    static void RegisterUser()
    {
        if (userCount >= UserCapacity)
        {
            Console.WriteLine("Сховище користувачів заповнене.");
            return;
        }
        if (!CanAllocateId(nextUserId))
        {
            Console.WriteLine("Вичерпано доступні ID користувачів.");
            return;
        }
        Console.Write("Логін (3–20 символів, літери, цифри, _, -, .): ");
        if (!TryNormalizeLogin(ReadRequiredLine(), out string login))
        {
            Console.WriteLine("Некоректний логін.");
            return;
        }
        if (FindUserByLogin(login) >= 0)
        {
            Console.WriteLine("Такий логін уже існує.");
            return;
        }
        string password = ReadPassword("Пароль (4–64 символи): ");
        if (password.Length < 4 || password.Length > 64)
        {
            Console.WriteLine("Некоректна довжина пароля.");
            return;
        }
        if (password != ReadPassword("Повторіть пароль: "))
        {
            Console.WriteLine("Паролі не збігаються.");
            return;
        }
        string fullName = ReadText("Ім'я та прізвище: ", 60, true);
        userIds[userCount] = nextUserId++;
        userLogins[userCount] = login;
        userPasswordHashes[userCount] = PasswordHash(password);
        userFullNames[userCount] = fullName;
        userRoles[userCount] = "користувач";
        userActive[userCount] = true;
        userCount++;
        usersDirty = true;
        Console.WriteLine("Реєстрація успішна. Тепер увійдіть у систему.");
    }

    static int LoginUser()
    {
        Console.Write("Логін: ");
        bool valid = TryNormalizeLogin(ReadRequiredLine(), out string login);
        int hash = PasswordHash(ReadPassword("Пароль: "));
        int index = valid ? FindUserByLogin(login) : -1;
        if (index >= 0 && userActive[index] && userPasswordHashes[index] == hash)
            return index;
        Console.WriteLine("Неправильний логін або пароль.");
        return -1;
    }

    static bool RunAuthScreen()
    {
        Console.Clear();
        Console.WriteLine("=== Вхід в інтернет-магазин ===");
        Console.WriteLine("1 - Увійти");
        Console.WriteLine("2 - Зареєструватися");
        Console.WriteLine("0 - Вихід");
        Console.Write("Оберіть пункт: ");
        switch (Console.ReadLine())
        {
            case "1":
                currentUserIndex = LoginUser();
                if (currentUserIndex >= 0)
                    Console.WriteLine("Вхід успішний.");
                Pause();
                return true;
            case "2":
                RegisterUser();
                Pause();
                return true;
            case "0":
                return !ConfirmExit();
            case null:
                if (storeDirty || usersDirty) Console.WriteLine("Увага: є незбережені зміни.");
                return false;
            default:
                Console.WriteLine("Невірний пункт меню!");
                Pause();
                return true;
        }
    }

    static void InspectTextEncoding()
    {
        Console.Write("Введіть рядок для досліду: ");
        string text = ReadRequiredLine();
        Console.WriteLine($"{"Символ",-12} | {"Unicode",10} | {"UTF-8 (байтів)",14}");
        int symbols = 0;
        for (int i = 0; i < text.Length;)
        {
            int length = char.IsSurrogatePair(text, i) ? 2 : 1;
            string symbol = text.Substring(i, length);
            int code = length == 2 ? char.ConvertToUtf32(text, i) : (int)text[i];
            string label = symbol == " " ? "(пробіл)" : symbol;
            Console.WriteLine($"{label,-12} | {$"U+{code:X4}",10} | {Encoding.UTF8.GetByteCount(symbol),14}");
            symbols++;
            i += length;
        }
        Console.WriteLine($"Кодових позицій: {symbols}; одиниць UTF-16 (Length): {text.Length}; байтів UTF-8: {Encoding.UTF8.GetByteCount(text)}.");
    }

    // Дані поза репозиторієм, щоб не публікувати облікові записи в Git.
    static string? testDataDirectory;

    static string DataDirectory()
    {
        if (testDataDirectory != null) return testDataDirectory;
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OnlineStore", "data");
    }

    static void WriteDataFile(string filename, string[] lines)
    {
        string path = Path.Combine(DataDirectory(), filename);
        string temporary = path + ".tmp";
        File.WriteAllLines(temporary, lines, new UTF8Encoding(false));
        File.Move(temporary, path, true);
    }

    static string[] ProductLines()
    {
        string[] lines = new string[count + 1];
        lines[0] = CsvHeader; // Позначка нового формату; старі файли теж читаються.
        for (int i = 0; i < count; i++)
        {
            lines[i + 1] = string.Join(CsvSeparator, ids[i].ToString(CultureInfo.InvariantCulture),
                Escape(articles[i]), Escape(names[i]), categoryIds[i].ToString(CultureInfo.InvariantCulture),
                prices[i].ToString("R", CultureInfo.InvariantCulture),
                discounts[i].ToString("R", CultureInfo.InvariantCulture), stocks[i],
                ratings[i].ToString(CultureInfo.InvariantCulture), inStock[i] ? "1" : "0");
        }
        return lines;
    }

    static string[] CategoryLines()
    {
        string[] lines = new string[catCount];
        for (int i = 0; i < catCount; i++)
            lines[i] = string.Join(";", catIds[i].ToString(CultureInfo.InvariantCulture),
                catNames[i], catActive[i] ? "1" : "0");
        return lines;
    }

    static string[] UserLines()
    {
        string[] lines = new string[userCount];
        for (int i = 0; i < userCount; i++)
            lines[i] = string.Join(";", userIds[i].ToString(CultureInfo.InvariantCulture),
                userLogins[i], userPasswordHashes[i].ToString(CultureInfo.InvariantCulture),
                userFullNames[i], userRoles[i], userActive[i] ? "1" : "0");
        return lines;
    }

    static void SaveData()
    {
        if (!EnsureAuthenticated(true)) return;
        TrySaveData();
    }

    static bool TrySaveData()
    {
        if (startupLoadFailed && (!IsAdmin() || !ReadYesNo("Початкове завантаження не вдалося. Перезаписати файли (так/ні)? ")))
        {
            Console.WriteLine("Файли залишено без змін.");
            return false;
        }
        try
        {
            Directory.CreateDirectory(DataDirectory());
            WriteDataFile("categories.txt", CategoryLines());
            WriteDataFile("users.txt", UserLines());
            WriteDataFile("records.txt", ProductLines());
            Console.WriteLine($"Збережено товарів: {count}, категорій: {catCount}, користувачів: {userCount}.");
            Console.WriteLine($"Папка даних: {DataDirectory()}");
            storeDirty = false;
            usersDirty = false;
            startupLoadFailed = false;
            return true;
        }
        catch (UnauthorizedAccessException e)
        {
            Console.WriteLine($"Немає доступу до файлів: {e.Message}");
        }
        catch (IOException e)
        {
            Console.WriteLine($"Не всі файли вдалося зберегти: {e.Message}");
        }
        return false;
    }

    static void LoadOnStartup()
    {
        Console.WriteLine($"Папка даних: {DataDirectory()}");
        string directory = DataDirectory();
        if (!File.Exists(Path.Combine(directory, "records.txt")) &&
            !File.Exists(Path.Combine(directory, "categories.txt")) &&
            !File.Exists(Path.Combine(directory, "users.txt")))
        {
            Console.WriteLine("Файлів ще немає. Починаємо з порожнього складу.");
        }
        else
        {
            startupLoadFailed = !TryLoadData();
        }
        Pause();
    }

    static bool ConfirmExit()
    {
        if (!storeDirty && !usersDirty) return true;
        if (ReadYesNo("Є незбережені зміни. Зберегти перед виходом (так/ні)? "))
        {
            if (storeDirty && !IsAdmin())
            {
                Console.WriteLine("Для збереження змін товарів і категорій увійдіть як адміністратор.");
                return false;
            }
            // Якщо змінено лише облікові записи, дозволяємо зберегти їх при виході.
            if (TrySaveData()) return true;
            return ReadYesNo("Збереження не вдалося. Вийти без збереження (так/ні)? ");
        }
        return ReadYesNo("Вийти без збереження (так/ні)? ");
    }

    // Однакова допустима межа для нових і завантажених ID.
    static bool CanAllocateId(int id)
    {
        return id > 0 && id < int.MaxValue - 1;
    }

    static bool TryStoredId(string text, out int id)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id)
            && CanAllocateId(id);
    }

    static bool TryStoredDouble(string text, double min, double max, out double number)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
            && double.IsFinite(number) && number >= min && number <= max;
    }

    static bool TryStoredFlag(string text, out bool value)
    {
        value = text == "1";
        return text == "0" || text == "1";
    }

    static string[] ReadDataFile(string filename, int capacity)
    {
        string[] lines = File.ReadAllLines(Path.Combine(DataDirectory(), filename), new UTF8Encoding(false, true));
        if (lines.Length > capacity)
            throw new InvalidDataException($"{filename}: перевищено місткість сховища.");
        return lines;
    }

    static void LoadData()
    {
        if (!EnsureAuthenticated(true)) return;
        if (!ReadYesNo("Завантажити дані? Поточні зміни можуть бути втрачені (так/ні): ")) return;
        if (TryLoadData()) currentUserIndex = -1;
    }

    // Перевіряємо всі три файли у тимчасових масивах перед заміною даних.
    static bool TryLoadData()
    {
        try
        {
            string[] categoryLines = ReadDataFile("categories.txt", CategoryCapacity);
            string[] userLines = ReadDataFile("users.txt", UserCapacity);
            string[] productLines = ReadDataFile("records.txt", Capacity + 1);
            bool quotedFormat = productLines.Length > 0 && productLines[0] == CsvHeader;
            int productStart = quotedFormat ? 1 : 0;
            int loadedProductCount = productLines.Length - productStart;
            if (loadedProductCount > Capacity) throw new InvalidDataException("records.txt: перевищено місткість.");
            int[] loadedCatIds = new int[CategoryCapacity];
            string[] loadedCatNames = new string[CategoryCapacity];
            bool[] loadedCatActive = new bool[CategoryCapacity];
            int[] loadedUserIds = new int[UserCapacity];
            string[] loadedUserLogins = new string[UserCapacity];
            int[] loadedUserPasswordHashes = new int[UserCapacity];
            string[] loadedUserFullNames = new string[UserCapacity];
            string[] loadedUserRoles = new string[UserCapacity];
            bool[] loadedUserActive = new bool[UserCapacity];
            int[] loadedIds = new int[Capacity];
            string[] loadedArticles = new string[Capacity];
            string[] loadedNames = new string[Capacity];
            int[] loadedCategoryIds = new int[Capacity];
            double[] loadedPrices = new double[Capacity];
            double[] loadedDiscounts = new double[Capacity];
            string[] loadedStocks = new string[Capacity];
            int[] loadedRatings = new int[Capacity];
            bool[] loadedInStock = new bool[Capacity];
            int maxCategoryId = 0, maxUserId = 0, maxProductId = 0;
            bool hasAdmin = false;
            for (int i = 0; i < categoryLines.Length; i++)
            {
                string[] fields = categoryLines[i].Split(';');
                if (fields.Length != 3 || !TryStoredId(fields[0], out int id) ||
                    !TryNormalizeText(fields[1], 30, true, out string name) ||
                    !TryStoredFlag(fields[2], out bool active))
                    throw new InvalidDataException($"categories.txt: некоректний рядок {i + 1}.");
                for (int j = 0; j < i; j++)
                    if (loadedCatIds[j] == id || string.Equals(loadedCatNames[j], name, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"categories.txt: дублікат у рядку {i + 1}.");
                loadedCatIds[i] = id;
                loadedCatNames[i] = name;
                loadedCatActive[i] = active;
                if (id > maxCategoryId) maxCategoryId = id;
            }

            for (int i = 0; i < userLines.Length; i++)
            {
                string[] fields = userLines[i].Split(';');
                if (fields.Length != 6 || !TryStoredId(fields[0], out int id) ||
                    !TryNormalizeLogin(fields[1], out string login) ||
                    !int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hash) ||
                    !TryNormalizeText(fields[3], 60, true, out string fullName) ||
                    (fields[4] != "адміністратор" && fields[4] != "користувач") ||
                    !TryStoredFlag(fields[5], out bool active))
                    throw new InvalidDataException($"users.txt: некоректний рядок {i + 1}.");
                for (int j = 0; j < i; j++)
                    if (loadedUserIds[j] == id || string.Equals(loadedUserLogins[j], login, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"users.txt: дублікат у рядку {i + 1}.");
                loadedUserIds[i] = id;
                loadedUserLogins[i] = login;
                loadedUserPasswordHashes[i] = hash;
                loadedUserFullNames[i] = fullName;
                loadedUserRoles[i] = fields[4];
                loadedUserActive[i] = active;
                if (active && fields[4] == "адміністратор") hasAdmin = true;
                if (id > maxUserId) maxUserId = id;
            }
            if (!hasAdmin) throw new InvalidDataException("users.txt: немає активного адміністратора.");

            for (int i = 0; i < loadedProductCount; i++)
            {
                string[] fields;
                if (quotedFormat)
                {
                    if (!TrySplitCsvLine(productLines[i + productStart], out fields))
                        throw new InvalidDataException($"records.txt: некоректний CSV-рядок {i + 2}.");
                }
                else fields = productLines[i].Split(';');
                if (fields.Length != 9 || !TryStoredId(fields[0], out int id) ||
                    !TryNormalizeText(fields[1], 20, false, out string article) ||
                    !TryNormalizeText(fields[2], 60, true, out string name, true) ||
                    !TryStoredId(fields[3], out int categoryId) ||
                    !TryStoredDouble(fields[4], 0.01, 1000000, out double price) ||
                    !TryStoredDouble(fields[5], 0, 100, out double discount) ||
                    !int.TryParse(fields[6], NumberStyles.None, CultureInfo.InvariantCulture, out int stock) || stock < 0 || stock > 100000 ||
                    !int.TryParse(fields[7], NumberStyles.None, CultureInfo.InvariantCulture, out int rating) || rating < 1 || rating > 5 ||
                    !TryStoredFlag(fields[8], out bool available) || available != (stock > 0))
                    throw new InvalidDataException($"records.txt: некоректний рядок {i + 1}.");
                if (FindIndexById(loadedCatIds, categoryLines.Length, categoryId) < 0)
                    throw new InvalidDataException($"records.txt: невідома категорія у рядку {i + 1}.");
                for (int j = 0; j < i; j++)
                    if (loadedIds[j] == id || string.Equals(loadedArticles[j], article, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"records.txt: дублікат у рядку {i + 1}.");
                loadedIds[i] = id;
                loadedArticles[i] = article;
                loadedNames[i] = name;
                loadedCategoryIds[i] = categoryId;
                loadedPrices[i] = price;
                loadedDiscounts[i] = discount;
                loadedStocks[i] = stock.ToString(CultureInfo.InvariantCulture);
                loadedRatings[i] = rating;
                loadedInStock[i] = available;
                if (id > maxProductId) maxProductId = id;
            }
            catIds = loadedCatIds;
            catNames = loadedCatNames;
            catActive = loadedCatActive;
            userIds = loadedUserIds;
            userLogins = loadedUserLogins;
            userPasswordHashes = loadedUserPasswordHashes;
            userFullNames = loadedUserFullNames;
            userRoles = loadedUserRoles;
            userActive = loadedUserActive;
            ids = loadedIds;
            articles = loadedArticles;
            names = loadedNames;
            categoryIds = loadedCategoryIds;
            prices = loadedPrices;
            discounts = loadedDiscounts;
            stocks = loadedStocks;
            ratings = loadedRatings;
            inStock = loadedInStock;
            catCount = categoryLines.Length;
            userCount = userLines.Length;
            count = loadedProductCount;
            nextCatId = maxCategoryId + 1;
            nextUserId = maxUserId + 1;
            nextId = maxProductId + 1;
            storeDirty = false;
            usersDirty = false;
            startupLoadFailed = false;
            Console.WriteLine($"Завантажено товарів: {count}, категорій: {catCount}, користувачів: {userCount}.");
            return true;
        }
        catch (UnauthorizedAccessException e)
        {
            Console.WriteLine($"Немає доступу до файлів: {e.Message}");
        }
        catch (InvalidDataException e)
        {
            Console.WriteLine($"Некоректні дані: {e.Message}");
        }
        catch (IOException e)
        {
            Console.WriteLine($"Помилка завантаження: {e.Message}");
        }
        catch (DecoderFallbackException)
        {
            Console.WriteLine("Файл має некоректне кодування UTF-8.");
        }
        Console.WriteLine("Поточні дані залишено без змін.");
        return false;
    }

    // Лабораторна 16 — експорт CSV.
    const string CsvSeparator = ";";
    const string CsvHeader = "ID;Артикул;Назва;Код категорії;Ціна;Знижка;Залишок;Рейтинг;В наявності";

    static string Escape(string value)
    {
        if (value.Contains(CsvSeparator) || value.Contains('"') ||
            value.Contains('\r') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    static void CsvMenu()
    {
        if (!EnsureAuthenticated(true)) return;
        Console.WriteLine("1 - Експорт CSV");
        Console.WriteLine("2 - Імпорт CSV (додати або замінити)");
        Console.WriteLine("0 - Назад");
        int choice = ReadInt("Ваш вибір: ", 0, 2);
        if (choice == 1) ExportCsv();
        if (choice == 2) ImportCsv();
    }

    static void ExportCsv()
    {
        if (!EnsureAuthenticated(true)) return;
        string defaultPath = Path.Combine(DataDirectory(), "records.csv");
        Console.Write($"Шлях до CSV (Enter — {defaultPath}): ");
        string entered = (ReadRequiredLine()).Trim();
        string path = entered.Length == 0 ? defaultPath : entered;
        try
        {
            if (entered.Length == 0) Directory.CreateDirectory(DataDirectory());
            path = Path.GetFullPath(path);
            if (File.Exists(path) && !ReadYesNo("Файл вже існує. Перезаписати (так/ні)? ")) return;
            string[] lines = new string[count + 1];
            lines[0] = CsvHeader;
            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(CsvSeparator,
                    ids[i].ToString(CultureInfo.InvariantCulture),
                    Escape(articles[i]), Escape(names[i]),
                    categoryIds[i].ToString(CultureInfo.InvariantCulture),
                    prices[i].ToString("R", CultureInfo.InvariantCulture),
                    discounts[i].ToString("R", CultureInfo.InvariantCulture),
                    Escape(stocks[i]), ratings[i].ToString(CultureInfo.InvariantCulture),
                    inStock[i] ? "1" : "0");
            }
            File.WriteAllLines(path, lines, new UTF8Encoding(true));
            Console.WriteLine($"Експортовано товарів: {count}. Файл: {path}");
        }
        catch (DirectoryNotFoundException) { Console.WriteLine("Папку не знайдено."); }
        catch (UnauthorizedAccessException) { Console.WriteLine("Немає прав на запис у файл."); }
        catch (IOException e) when ((e.HResult & 0xFFFF) == 32 || (e.HResult & 0xFFFF) == 33)
        { Console.WriteLine("CSV зайнятий іншою програмою. Закрийте файл та повторіть експорт."); }
        catch (IOException e) { Console.WriteLine($"Не вдалося записати CSV: {e.Message}. Перевірте, чи файл не відкритий в Excel."); }
        catch (ArgumentException) { Console.WriteLine("Некоректний шлях до файлу."); }
        catch (NotSupportedException) { Console.WriteLine("Формат шляху не підтримується."); }
    }

    // Розбір одного CSV-рядка: роздільники в лапках та подвоєні лапки.
    static bool TrySplitCsvLine(string line, out string[] fields)
    {
        fields = new string[9];
        int index = 0;
        bool quoted = false, closed = false;
        StringBuilder field = new StringBuilder();
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (quoted)
            {
                if (c != '"') field.Append(c);
                else if (i + 1 < line.Length && line[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else { quoted = false; closed = true; }
            }
            else if (c == CsvSeparator[0])
            {
                if (index >= fields.Length - 1) return false;
                fields[index++] = field.ToString();
                field.Clear();
                closed = false;
            }
            else if (closed) return false;
            else if (c == '"')
            {
                if (field.Length != 0) return false;
                quoted = true;
            }
            else field.Append(c);
        }
        if (quoted || index != fields.Length - 1) return false;
        fields[index] = field.ToString();
        return true;
    }

    static bool TryImportProduct(string[] fields, out string reason)
    {
        reason = "";
        if (!TryStoredId(fields[0], out int id)) { reason = "некоректний ID"; return false; }
        if (!TryNormalizeText(fields[1], 20, false, out string article)) { reason = "некоректний артикул"; return false; }
        if (!TryNormalizeText(fields[2], 60, true, out string name, true)) { reason = "некоректна назва"; return false; }
        if (!TryStoredId(fields[3], out int categoryId) || FindCategoryIndex(categoryId) < 0)
        { reason = "невідома категорія"; return false; }
        if (!TryStoredDouble(fields[4], 0.01, 1000000, out double price)) { reason = "некоректна ціна"; return false; }
        if (!TryStoredDouble(fields[5], 0, 100, out double discount)) { reason = "некоректна знижка"; return false; }
        if (!int.TryParse(fields[6], NumberStyles.None, CultureInfo.InvariantCulture, out int stock) || stock < 0 || stock > 100000)
        { reason = "некоректний залишок"; return false; }
        if (!int.TryParse(fields[7], NumberStyles.None, CultureInfo.InvariantCulture, out int rating) || rating < 1 || rating > 5)
        { reason = "некоректний рейтинг"; return false; }
        if (!TryStoredFlag(fields[8], out bool available) || available != (stock > 0))
        { reason = "некоректна наявність"; return false; }
        if (ArticleExists(article)) { reason = "дублікат артикула"; return false; }
        if (count >= Capacity) { reason = "сховище заповнене"; return false; }
        // Під час додавання зберігаємо ID, якщо він вільний, інакше видаємо новий.
        if (FindIndexById(ids, count, id) >= 0) id = nextId;
        if (!CanAllocateId(id)) { reason = "вичерпано доступні ID"; return false; }
        ids[count] = id;
        articles[count] = article;
        names[count] = name;
        categoryIds[count] = categoryId;
        prices[count] = price;
        discounts[count] = discount;
        stocks[count] = stock.ToString(CultureInfo.InvariantCulture);
        ratings[count] = rating;
        inStock[count] = available;
        count++;
        if (id >= nextId) nextId = id + 1;
        storeDirty = true;
        return true;
    }

    // Окремий метод обробки рядків: зручно перевіряти тестами без консолі введення.
    static void ImportCsvRows(string[] lines, bool replace, out int read, out int accepted,
        out int rejected, out int overflow)
    {
        // У режимі заміни працюємо з новими масивами. Старі не чіпаємо,
        // доки не переконаємося, що хоча б один запис придатний.
        int[] oldIds = ids;
        string[] oldArticles = articles, oldNames = names, oldStocks = stocks;
        int[] oldCategoryIds = categoryIds, oldRatings = ratings;
        double[] oldPrices = prices, oldDiscounts = discounts;
        bool[] oldInStock = inStock;
        int oldCount = count, oldNextId = nextId;
        bool oldDirty = storeDirty;
        if (replace)
        {
            ids = new int[Capacity]; articles = new string[Capacity]; names = new string[Capacity];
            categoryIds = new int[Capacity]; prices = new double[Capacity]; discounts = new double[Capacity];
            stocks = new string[Capacity]; ratings = new int[Capacity]; inStock = new bool[Capacity];
            count = 0;
            nextId = 1;
        }

        read = accepted = rejected = overflow = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (i == 0 && (line.Trim() == CsvHeader ||
                (TrySplitCsvLine(line, out string[] header) &&
                 (string.Equals(header[0].Trim(), "ID", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(header[0].Trim(), "Номер", StringComparison.OrdinalIgnoreCase)))))
                continue;
            read++;
            if (!TrySplitCsvLine(line, out string[] fields))
            {
                Console.WriteLine($"Рядок {i + 1}: неправильна кількість полів або лапки.");
                rejected++;
                continue;
            }
            if (replace && TryStoredId(fields[0], out int id) && FindIndexById(ids, count, id) >= 0)
            {
                rejected++;
                Console.WriteLine($"Рядок {i + 1}: дублікат ID у режимі заміни.");
                continue;
            }
            if (TryImportProduct(fields, out string reason)) accepted++;
            else
            {
                rejected++;
                if (reason == "сховище заповнене") overflow++;
                Console.WriteLine($"Рядок {i + 1}: {reason}.");
            }
        }
        if (replace && accepted == 0)
        {
            ids = oldIds; articles = oldArticles; names = oldNames; categoryIds = oldCategoryIds;
            prices = oldPrices; discounts = oldDiscounts; stocks = oldStocks; ratings = oldRatings;
            inStock = oldInStock; count = oldCount; nextId = oldNextId; storeDirty = oldDirty;
            Console.WriteLine("Не прийнято жодного запису. Попереднє сховище збережено.");
        }
    }

    static void ImportCsv()
    {
        if (!EnsureAuthenticated(true)) return;
        Console.WriteLine("1 - Додати товари до наявних");
        Console.WriteLine("2 - Замінити всі товари прочитаними");
        Console.WriteLine("0 - Скасувати");
        int mode = ReadInt("Режим: ", 0, 2);
        if (mode == 0) return;
        if (mode == 2 && !ReadYesNo("Замінити поточні товари (так/ні)? ")) return;
        string defaultPath = Path.Combine(DataDirectory(), "records.csv");
        Console.Write($"Шлях до CSV (Enter — {defaultPath}): ");
        string entered = (ReadRequiredLine()).Trim();
        string path = entered.Length == 0 ? defaultPath : entered;
        try
        {
            string[] lines = File.ReadAllLines(path, new UTF8Encoding(false, true));
            ImportCsvRows(lines, mode == 2, out int read, out int accepted, out int rejected, out int overflow);
            Console.WriteLine($"Прочитано записів: {read}. Прийнято: {accepted}. Відкинуто: {rejected}.");
            Console.WriteLine($"З них поза межами місткості ({Capacity}): {overflow}.");
        }
        catch (FileNotFoundException) { Console.WriteLine("Файл CSV не знайдено."); }
        catch (DirectoryNotFoundException) { Console.WriteLine("Папку не знайдено."); }
        catch (UnauthorizedAccessException) { Console.WriteLine("Немає прав на читання CSV."); }
        catch (IOException e) when ((e.HResult & 0xFFFF) == 32 || (e.HResult & 0xFFFF) == 33)
        { Console.WriteLine("CSV зайнятий іншою програмою. Закрийте файл та повторіть імпорт."); }
        catch (IOException e) { Console.WriteLine($"Не вдалося прочитати CSV: {e.Message}"); }
        catch (DecoderFallbackException) { Console.WriteLine("Некоректне кодування UTF-8."); }
        catch (ArgumentException) { Console.WriteLine("Некоректний шлях до файлу."); }
        catch (NotSupportedException) { Console.WriteLine("Формат шляху не підтримується."); }
    }

    // Режим тестування не читає та не записує файли користувача.
    static void RunSelfTests()
    {
        int passed = 0, total = 0;
        Check("Вартість без знижки", CalculateCost(100, 3, 0) == 300, ref passed, ref total);
        Check("Вартість зі знижкою", Math.Abs(CalculateCost(500, 3, 10) - 1350) < 0.001, ref passed, ref total);
        Check("Знижка 100%", CalculateCost(100, 1, 100) == 0, ref passed, ref total);
        Check("Порожній масив", !CalculateStatistics(new double[Capacity], 0, out _, out _, out _, out _), ref passed, ref total);
        double[] sample = { 10, 20, 30 };
        bool stats = CalculateStatistics(sample, 3, out double min, out double max, out double sum, out double average);
        Check("Статистика масиву", stats && min == 10 && max == 30 && sum == 60 && average == 20, ref passed, ref total);
        Check("Нормалізація пробілів", Normalize("  Назва   товару  ") == "Назва товару", ref passed, ref total);
        Check("Порожня назва", !TryNormalizeText("   ", 60, true, out _), ref passed, ref total);
        Check("Назва без літер", !TryNormalizeText("123", 60, true, out _), ref passed, ref total);
        Check("Пошук без регістру", TextMatches("Клавіатура", "КЛАВ", true), ref passed, ref total);
        Check("Пошук апострофа", TextMatches("П’ять", "п'ять", false), ref passed, ref total);
        Check("Порожній пошуковий запит", !TextMatches("Товар", "  ", false), ref passed, ref total);
        Check("Обрізання довгого тексту", Fit("abcdefghij", 6) == "abc...", ref passed, ref total);
        Check("Доповнення короткого тексту", Fit("abc", 5) == "abc  ", ref passed, ref total);
        Check("Некоректна ціна NaN", !TryStoredDouble("NaN", 0.01, 1000000, out _), ref passed, ref total);
        Check("Гранична ціна", TryStoredDouble("1000000", 0.01, 1000000, out _), ref passed, ref total);
        Check("Логін із пробілом", !TryNormalizeLogin("a b c", out _), ref passed, ref total);
        Check("Коректний логін", TryNormalizeLogin("user_01", out _), ref passed, ref total);
        Check("Український текст UTF-8", Encoding.UTF8.GetByteCount("Привіт") == 12, ref passed, ref total);
        Check("Пошук відсутнього ID", FindIndexById(ids, count, 1) == -1, ref passed, ref total);
        SeedCategories();
        EnsureDefaultAdmin();
        Check("Створення адміністратора", userCount == 1 && FindUserByLogin("ADMIN") == 0 && userPasswordHashes[0] == PasswordHash("admin123"), ref passed, ref total);
        Check("Доступ без входу", !IsAuthenticated() && !IsAdmin(), ref passed, ref total);
        currentUserIndex = 0;
        Check("Права адміністратора", IsAdmin(), ref passed, ref total);
        string line = "1;A-001;" + Escape("Лампа; \"LED\"") + ";1;100;10;3;5;1";
        bool parsed = TrySplitCsvLine(line, out string[] fields);
        Check("CSV: лапки та роздільник", parsed && fields[2] == "Лампа; \"LED\"", ref passed, ref total);
        Check("CSV: незакрита лапка", !TrySplitCsvLine("1;\"abc", out _), ref passed, ref total);
        bool added = parsed && TryImportProduct(fields, out _);
        Check("CSV: додавання товару", added && count == 1 && ids[0] == 1, ref passed, ref total);
        Check("CSV: дублікат артикула", parsed && !TryImportProduct(fields, out _) && count == 1, ref passed, ref total);
        double[,] grid = BuildPivotGrid(true, out int skipped);
        Check("Зведена таблиця", Math.Abs(grid[0, 0] - 270) < 0.001 && skipped == 0, ref passed, ref total);
        if (count == 1) RemoveProductAt(0);
        Check("Видалення єдиного запису", count == 0 && ids[0] == 0 && nextId == 2, ref passed, ref total);
        RunBoundaryTests(ref passed, ref total);
        RunRegressionTests(ref passed, ref total);
        Console.WriteLine($"Успішно: {passed}/{total}");
        Environment.ExitCode = passed == total ? 0 : 1;
    }

    static string[] TestProductFields(int id, string article, string name, int stock = 2)
    {
        return new string[] { id.ToString(CultureInfo.InvariantCulture), article, name,
            "1", "100", "10", stock.ToString(CultureInfo.InvariantCulture), "5", stock > 0 ? "1" : "0" };
    }

    static void RunBoundaryTests(ref int passed, ref int total)
    {
        Check("Нульовий ID", !TryStoredId("0", out _), ref passed, ref total);
        Check("Завеликий ID", !TryStoredId("2147483647", out _), ref passed, ref total);
        Check("Від'ємна ціна", !TryStoredDouble("-1", 0.01, 1000000, out _), ref passed, ref total);
        Check("Нескінченна ціна", !TryStoredDouble("Infinity", 0.01, 1000000, out _), ref passed, ref total);
        Check("Знижка понад 100%", !TryStoredDouble("101", 0, 100, out _), ref passed, ref total);
        Check("Нульова кількість", CalculateCost(100, 0, 10) == 0, ref passed, ref total);
        Check("Логін: мінімальна довжина", TryNormalizeLogin("abc", out _) && !TryNormalizeLogin("ab", out _), ref passed, ref total);
        Check("Логін: максимальна довжина", TryNormalizeLogin(new string('a', 20), out _) && !TryNormalizeLogin(new string('a', 21), out _), ref passed, ref total);
        Check("Невидимий символ у логіні", !TryNormalizeLogin("ab\u200Bcd", out _), ref passed, ref total);
        Check("CSV: зайве поле", !TrySplitCsvLine("1;2;3;4;5;6;7;8;9;10", out _), ref passed, ref total);
        string[] bad = TestProductFields(1, "BAD", "Товар");
        bad[7] = "6";
        Check("CSV: рейтинг поза межами", !TryImportProduct(bad, out _) && count == 0, ref passed, ref total);
        bad = TestProductFields(1, "BAD", "Товар", 0);
        bad[8] = "1";
        Check("CSV: суперечлива наявність", !TryImportProduct(bad, out _) && count == 0, ref passed, ref total);
        bad = TestProductFields(1, "BAD", "Товар");
        bad[3] = "999";
        Check("CSV: відсутня категорія", !TryImportProduct(bad, out _) && count == 0, ref passed, ref total);
        bool allAdded = true;
        for (int i = 0; i < Capacity; i++)
            if (!TryImportProduct(TestProductFields(i + 1, $"T-{i+1}", $"Товар {i+1}"), out _)) allAdded = false;
        Check("Заповнення 100 товарів", allAdded && count == Capacity, ref passed, ref total);
        Check("Відмова у 101-му товарі", !TryImportProduct(TestProductFields(101, "T-101", "Товар 101"), out _) && count == Capacity, ref passed, ref total);
        if (count > 0) RemoveProductAt(0);
        Check("Видалення першого: зсув усіх полів", count == Capacity - 1 && ids[0] == 2 && articles[0] == "T-2" && names[0] == "Товар 2" && stocks[0] == "2" && ratings[0] == 5 && prices[0] == 100 && discounts[0] == 10 && categoryIds[0] == 1 && inStock[0], ref passed, ref total);
        if (count > 0) RemoveProductAt(count - 1);
        Check("Видалення останнього", count == Capacity - 2 && ids[count] == 0 && articles[count] == "" && !inStock[count], ref passed, ref total);
        int before = count;
        int oldFirst = ids[0];
        ImportCsvRows(new string[] { CsvHeader, "битий рядок" }, true, out int read, out int accepted, out int rejected, out _);
        Check("Невдалий імпорт заміни не стирає дані", read == 1 && accepted == 0 && rejected == 1 && count == before && ids[0] == oldFirst, ref passed, ref total);
        ImportCsvRows(new string[] { CsvHeader, "1;NEW;Новий товар;1;50;10;2;4;1" }, true, out read, out accepted, out rejected, out _);
        Check("Успішний імпорт заміни", read == 1 && accepted == 1 && rejected == 0 && count == 1 && articles[0] == "NEW", ref passed, ref total);
        string folder = Path.Combine(Path.GetTempPath(), "OnlineStore-tests-" + Guid.NewGuid().ToString("N"));
        testDataDirectory = folder;
        try
        {
            bool saved = TrySaveData();
            Check("Збереження трьох файлів", saved && File.Exists(Path.Combine(folder, "records.txt")) && File.Exists(Path.Combine(folder, "users.txt")) && File.Exists(Path.Combine(folder, "categories.txt")), ref passed, ref total);
            if (count > 0) RemoveProductAt(0);
            bool loaded = TryLoadData();
            Check("Відновлення товару після читання", loaded && count == 1 && articles[0] == "NEW" && prices[0] == 50 && stocks[0] == "2", ref passed, ref total);
            Check("Відновлення категорій і адміністратора", loaded && catCount == 4 && userCount == 1 && FindUserByLogin("admin") == 0, ref passed, ref total);
            File.WriteAllText(Path.Combine(folder, "records.txt"), "пошкоджений рядок", Encoding.UTF8);
            Check("Пошкоджений файл не змінює сховище", !TryLoadData() && count == 1 && articles[0] == "NEW", ref passed, ref total);
        }
        finally
        {
            testDataDirectory = null;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    // Регресійні перевірки для виправлень останнього етапу.
    static void RunRegressionTests(ref int passed, ref int total)
    {
        Check("Останній допустимий ID", CanAllocateId(int.MaxValue - 2), ref passed, ref total);
        Check("Вичерпано ID", !CanAllocateId(int.MaxValue - 1) && !CanAllocateId(int.MaxValue) && !CanAllocateId(0), ref passed, ref total);
        int savedNext = nextId, savedCatNext = nextCatId, savedUserNext = nextUserId;
        int savedCount = count, savedCatCount = catCount, savedUserCount = userCount;
        nextId = nextCatId = nextUserId = int.MaxValue - 1;
        currentUserIndex = FindUserByLogin("admin");
        AddProduct();
        Check("Додавання товару при вичерпанні ID", count == savedCount && nextId == int.MaxValue - 1, ref passed, ref total);
        SeedSampleProducts();
        Check("Тестові товари при вичерпанні ID", count == savedCount && nextId == int.MaxValue - 1, ref passed, ref total);
        AddCategory();
        Check("Категорія при вичерпанні ID", catCount == savedCatCount && nextCatId == int.MaxValue - 1, ref passed, ref total);
        RegisterUser();
        Check("Реєстрація при вичерпанні ID", userCount == savedUserCount && nextUserId == int.MaxValue - 1, ref passed, ref total);
        bool imported = TryImportProduct(TestProductFields(ids[0], "LIMIT", "Тест межі"), out string reason);
        Check("CSV: вичерпано ID при колізії", !imported && reason == "вичерпано доступні ID" && count == savedCount, ref passed, ref total);
        nextId = savedNext; nextCatId = savedCatNext; nextUserId = savedUserNext;
        int firstId = ids[0];
        RemoveProductAt(-1);
        Check("Видалення: від’ємний індекс", count == savedCount && ids[0] == firstId, ref passed, ref total);
        RemoveProductAt(count);
        Check("Видалення: індекс за межами", count == savedCount && ids[0] == firstId, ref passed, ref total);
        TextReader originalInput = Console.In;
        try
        {
            Console.SetIn(new StringReader("\n"));
            Check("Порожній Enter не є кінцем вводу", ReadRequiredLine() == "", ref passed, ref total);
            bool endDetected = false;
            try { ReadRequiredLine(); }
            catch (EndOfStreamException) { endDetected = true; }
            Check("Кінець вводу визначено без зациклення", endDetected, ref passed, ref total);
        }
        finally { Console.SetIn(originalInput); }
        if (count > 0) RemoveProductAt(0);
        RemoveProductAt(0);
        Check("Видалення з порожнього сховища", count == 0, ref passed, ref total);
    }

    static void Check(string name, bool condition, ref int passed, ref int total)
    {
        total++;
        if (condition) passed++;
        Console.WriteLine($"{(condition ? "OK" : "FAIL")}: {name}");
    }
}
