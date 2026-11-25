using System;
using System.Text;

namespace FoodDelivery
{
    internal class Program
    {

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            bool running = true;
            while (running)
            {
                Console.WriteLine("=== Доставка їжі ===");
                Console.WriteLine("1 — довідка");
                Console.WriteLine("2 — вартість доставки залежно від відстані");
                Console.WriteLine("3 — доставки кур'єрів за тиждень");
                Console.WriteLine("0 — вихід");
                Console.Write("Ваш вибір: ");
                string choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        ShowAbout();
                        Pause();
                        break;
                    case "2":
                        Console.WriteLine("Поки не зроблено.");
                        Pause();
                        break;
                    case "3":
                        Console.WriteLine("Поки не зроблено.");
                        Pause();
                        break;
                    case "0":
                        running = false;
                        Console.WriteLine("До побачення.");
                        break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        Pause();
                        break;
                }
            }
        }

        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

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
    }
}
