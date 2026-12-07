using System;
using System.Globalization;
using System.Text;

namespace FoodDelivery
{
    internal class Program
    {
        const double BaseFee = 30;     // фіксована плата за виклик, грн
        const double PerKm = 8;        // ціна за кілометр, грн
        const double NightRate = 1.25; // нічний тариф дорожчий на 25%

        const int MaxRows = 20; // найбільше кур'єрів
        const int MaxCols = 7;  // у тижні сім днів
        static readonly string[] Days = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

        // Головний цикл меню: програма працює, поки користувач сам не вибере «0»
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // Масив сум замовлень живе в Main і передається в методи параметрами
            const int Capacity = 100;
            double[] orderSums = new double[Capacity];
            int sumCount = 0;

            bool running = true;
            while (running)
            {
                ShowMenu();

                // Читаємо рядок, а не число: Enter чи літера не обвалять програму
                string choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowAbout(); Pause(); break;
                    case "2": ShowCostTable(); Pause(); break;
                    case "3": ShowCouriersTable(); Pause(); break;
                    case "4":
                        double newSum = ReadDouble("Сума замовлення, грн (0–99999): ", 0, 99999);
                        AddValue(orderSums, ref sumCount, newSum, Capacity);
                        Console.WriteLine($"Елементів у масиві: {sumCount}.");
                        Pause();
                        break;
                    case "0":
                        running = false; // єдиний спосіб вийти з циклу
                        break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        Pause();
                        break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню
        static void ShowMenu()
        {
            Console.WriteLine("=== Доставка їжі ===");
            Console.WriteLine("1 — довідка");
            Console.WriteLine("2 — вартість доставки залежно від відстані");
            Console.WriteLine("3 — доставки кур'єрів за тиждень");
            Console.WriteLine("4 — додати суму замовлення");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Пауза, щоб результат не зникав одразу після дії
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        // Пункт 1: довідка про тему проєкту
        static void ShowAbout()
        {
            Console.WriteLine("Тема проєкту: №20 — Доставка їжі.");
            Console.WriteLine("Сутності: Користувач, Замовлення, Статус (довідник).");
            Console.WriteLine("Головна сутність: Замовлення. Полів: 9.");
            Console.WriteLine();
            Console.WriteLine("Поля сутності «Замовлення»:");
            Console.WriteLine("  int    — номер");
            Console.WriteLine("  string — клієнт");
            Console.WriteLine("  string — адреса");
            Console.WriteLine("  string — склад замовлення");
            Console.WriteLine("  double — сума");
            Console.WriteLine("  string — кур'єр");
            Console.WriteLine("  string — час прийняття");
            Console.WriteLine("  string — час доставки");
            Console.WriteLine("  int    — код статусу (значення з довідника «Статус»)");
            Console.WriteLine();
            Console.WriteLine("Підсумкова величина: середній час доставки по кожному кур'єру.");
        }

        // Пункт 2: питає межі й крок, потім друкує таблицю вартості доставки
        static void ShowCostTable()
        {
            Console.WriteLine("Вартість доставки залежно від відстані");
            Console.WriteLine("День: 30 грн + 8 грн/км. Ніч: на 25% дорожче.");
            Console.WriteLine();

            double start = ReadDouble("Початок, км (0,1–20): ", 0.1, 20);
            double end = ReadDouble($"Кінець, км ({start:0.###}–20): ", start, 20);
            double step = ReadDouble("Крок, км (0,1–5): ", 0.1, 5);
            Console.WriteLine();

            PrintCostTable(start, end, step);
        }

        // Друкує таблицю вартості для відстаней від start до end з кроком step
        static void PrintCostTable(double start, double end, double step)
        {
            Console.WriteLine("{0,15}{1,15}{2,15}", "Відстань, км", "День, грн", "Ніч, грн");
            Console.WriteLine(new string('-', 45));

            // 1e-9 — запас на похибку дробових чисел, щоб не зникла остання стрічка
            for (double x = start; x <= end + 1e-9; x += step)
            {
                double day = CalculateCost(x, BaseFee, PerKm);
                double night = ApplyNightRate(day, NightRate);
                Console.WriteLine($"{x,15:F2}{day,15:F2}{night,15:F2}");
            }
        }

        // Повертає вартість доставки: плата за виклик плюс ціна за кілометри
        static double CalculateCost(double distanceKm, double baseFee, double perKm)
        {
            return baseFee + perKm * distanceKm;
        }

        // Повертає вартість із нічною націнкою
        static double ApplyNightRate(double cost, double rate)
        {
            return cost * rate;
        }

        // Пункт 3: питає розміри таблиці (повторює запит при помилці), потім друкує її
        static void ShowCouriersTable()
        {
            int rows = ReadInt("Скільки кур'єрів (рядків, 1–20): ", 1, MaxRows);
            int cols = ReadInt("Скільки днів (стовпців, 1–7): ", 1, MaxCols);

            Console.WriteLine();
            Console.WriteLine("Кількість доставлених замовлень за тиждень");
            Console.WriteLine();

            PrintCouriersTable(rows, cols);
        }

        // Друкує всю таблицю: шапку, рядки кур'єрів і рядок підсумків
        static void PrintCouriersTable(int rows, int cols)
        {
            PrintCouriersHeader(cols);

            int grandTotal = 0; // загальний підсумок
            for (int r = 1; r <= rows; r++)
            {
                int rowSum = CalculateRowTotal(r, cols);
                PrintCourierRow(r, cols, rowSum);
                grandTotal += rowSum;
            }

            PrintSeparator(cols);
            PrintTotalsRow(rows, cols, grandTotal);
        }

        // Друкує шапку: назви стовпців і лінію під ними
        static void PrintCouriersHeader(int cols)
        {
            Console.Write("{0,-10}", "Кур'єр");
            for (int c = 0; c < cols; c++)
            {
                Console.Write("{0,6}", Days[c]);
            }
            Console.WriteLine("{0,8}", "Разом");
            PrintSeparator(cols);
        }

        // Друкує один рядок таблиці: кур'єр, його доставки по днях і підсумок
        static void PrintCourierRow(int courier, int cols, int rowSum)
        {
            Console.Write("{0,-10}", "Кур'єр " + courier);
            for (int c = 0; c < cols; c++)
            {
                Console.Write("{0,6}", Deliveries(courier, c));
            }
            Console.WriteLine("{0,8}", rowSum);
        }

        // Друкує рядок підсумків під таблицею
        static void PrintTotalsRow(int rows, int cols, int grandTotal)
        {
            Console.Write("{0,-10}", "Разом");
            for (int c = 0; c < cols; c++)
            {
                Console.Write("{0,6}", CalculateColumnTotal(c, rows));
            }
            Console.WriteLine("{0,8}", grandTotal);
        }

        // Друкує розділювальну лінію потрібної ширини
        static void PrintSeparator(int cols)
        {
            Console.WriteLine(new string('-', 10 + 6 * cols + 8));
        }

        // Повертає суму доставок одного кур'єра за всі дні
        static int CalculateRowTotal(int courier, int cols)
        {
            int sum = 0;
            for (int c = 0; c < cols; c++)
            {
                sum += Deliveries(courier, c);
            }
            return sum;
        }

        // Повертає суму доставок усіх кур'єрів за один день
        static int CalculateColumnTotal(int day, int rows)
        {
            int sum = 0;
            for (int r = 1; r <= rows; r++)
            {
                sum += Deliveries(r, day);
            }
            return sum;
        }

        // Умовна кількість доставок кур'єра r у день c (навчальні дані: від 2 до 10)
        static int Deliveries(int r, int c)
        {
            return (r * 3 + c * 5 + r * c) % 9 + 2;
        }

        // Додає значення в кінець масиву. Лічильник іде через ref — інакше зміна не вийде з методу
        static void AddValue(double[] values, ref int count, double newValue, int capacity)
        {
            if (count == capacity)
            {
                Console.WriteLine("Місця більше немає.");
                return;
            }

            values[count] = newValue;
            count++;
            Console.WriteLine($"Додано суму {newValue:F2} грн під номером {count}.");
        }

        // Питає ціле число від min до max, поки користувач не введе прийнятне
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();

                if (!int.TryParse(text, out int value))
                {
                    Console.WriteLine("Помилка: потрібно ввести ціле число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;
            }
        }

        // Питає дробове число від min до max, поки користувач не введе прийнятне.
        // Крапка й кома як роздільник сприймаються однаково
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = NormalizeNumber(Console.ReadLine());

                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    Console.WriteLine("Помилка: потрібно ввести число, наприклад 2,5.");
                    continue;
                }
                // Запис «не (в межах)» відсіює й NaN, який порівняннями не ловиться
                if (!(value >= min && value <= max))
                {
                    Console.WriteLine($"Помилка: число має бути від {min:0.###} до {max:0.###}.");
                    continue;
                }
                return value;
            }
        }

        // Готує текст до розбору: прибирає пробіли, кому міняє на крапку
        static string NormalizeNumber(string text)
        {
            if (text == null)
            {
                return "";
            }
            return text.Trim().Replace(',', '.');
        }
    }
}
