using System;
using System.Collections.Generic;
using System.Linq;

namespace LoanCalculatorApp
{
    class Program
    {
        static void Main(string[] args)
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("Dëshironi të vazhdoni si user apo admin?");
                Console.WriteLine("1. User");
                Console.WriteLine("2. Admin");
                string choice = Console.ReadLine();

                if (choice == "1")
                {
                    RunUserMode();
                }
                else if (choice == "2")
                {
                    if (AdminLogin())
                    {
                        RunAdminMode();
                    }
                }
                else
                {
                    Console.WriteLine("Zgjedhje e pavlefshme. Provoni përsëri.");
                    Console.WriteLine("Shtypni një tast për të vazhduar...");
                    Console.ReadKey();
                }
            }
        }

        private static void RunUserMode()
        {
            UserAccountManager accountManager = new UserAccountManager();
            if (!accountManager.AuthenticateUser())
            {
                Console.WriteLine("Faleminderit që përdorët aplikacionin tonë!");
                return;
            }

            LoanCalculator loanCalculator = new LoanCalculator();
            bool continueCalculations = true;

            while (continueCalculations)
            {
                loanCalculator.GetLoanDetails();
                loanCalculator.CalculateMonthlyInstallment();
                loanCalculator.DisplayReport();

                Console.WriteLine("\nDëshironi të shikoni detajet e plota të kredisë? (po/jo):");
                string detailedInfoResponse = Console.ReadLine().ToLower();
                if (detailedInfoResponse == "po")
                {
                    loanCalculator.DisplayDetailedInfo();
                }

                Console.WriteLine("\nDëshironi të shikoni shumën e këstit në një valutë tjetër? (po/jo):");
                string conversionResponse = Console.ReadLine().ToLower();
                if (conversionResponse == "po")
                {
                    loanCalculator.OfferCurrencyConversion();
                }

                Console.WriteLine("\nDëshironi të llogarisni përsëri? (po/jo):");
                string response = Console.ReadLine().ToLower();

                if (response != "po")
                {
                    Console.WriteLine("\nDëshironi të kaloni në një llogari admin? (po/jo):");
                    string switchToAdmin = Console.ReadLine().ToLower();

                    if (switchToAdmin == "po")
                    {
                        if (AdminLogin())
                        {
                            RunAdminMode();
                        }
                    }
                    else
                    {
                        Console.WriteLine("Faleminderit që përdorët aplikacionin tonë!");
                        Console.WriteLine("\nDëshironi të bëni log out dhe të filloni nga e para? (po/jo):");
                        string logOut = Console.ReadLine().ToLower();
                        if (logOut == "po")
                        {
                            return; // Restarts the application
                        }
                    }

                    continueCalculations = false;
                }
            }
        }

        private static bool AdminLogin()
        {
            Console.Clear();
            Console.WriteLine("Admin Login");
            Console.WriteLine("Futni emrin e përdoruesit:");
            string adminUsername = Console.ReadLine();
            Console.WriteLine("Futni fjalëkalimin:");
            string adminPassword = ReadPassword(false);

            if (adminUsername == "admin" && adminPassword == "admin")
            {
                Console.WriteLine("Hyrja si admin ishte e suksesshme!");
                Console.WriteLine("Shtypni një tast për të vazhduar...");
                Console.ReadKey();
                Console.Clear();
                return true;
            }
            else
            {
                Console.WriteLine("Hyrja si admin dështoi. Provoni përsëri.");
                Console.WriteLine("Shtypni një tast për të vazhduar...");
                Console.ReadKey();
                return false;
            }
        }

        private static void RunAdminMode()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("Admin Paneli");
                Console.WriteLine("1. Shfaq përdoruesit");
                Console.WriteLine("2. Fshi një përdorues");
                Console.WriteLine("3. Përditëso të dhënat e përdoruesit");
                Console.WriteLine("4. Dil si admin");
                Console.Write("Zgjedhja juaj: ");
                string choice = Console.ReadLine();

                if (choice == "1")
                {
                    UserAccountManager.DisplayAllUsers();
                }
                else if (choice == "2")
                {
                    UserAccountManager.DeleteUser();
                }
                else if (choice == "3")
                {
                    UserAccountManager.UpdateUserDetails();
                }
                else if (choice == "4")
                {
                    return; // Exit admin mode
                }
                else
                {
                    Console.WriteLine("Zgjedhje e pavlefshme. Provoni përsëri.");
                }

                Console.WriteLine("\nShtypni një tast për të vazhduar...");
                Console.ReadKey();
            }
        }

        internal static string ReadPassword(bool showPassword)
        {
            Console.Write("Fjalëkalimi: ");
            string password = "";
            ConsoleKeyInfo key;

            do
            {
                key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter)
                {
                    break;
                }
                if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password = password[0..^1];
                    Console.Write("\b \b");
                }
                else if (key.Key != ConsoleKey.Backspace)
                {
                    password += key.KeyChar;
                    Console.Write(showPassword ? key.KeyChar : '*');
                }
            } while (true);
            Console.WriteLine();
            return password;
        }
    }

    class UserAccountManager
    {
        private static Dictionary<string, (string password, LoanCalculator loanDetails)> userAccounts =
            new Dictionary<string, (string password, LoanCalculator loanDetails)>();

        public bool AuthenticateUser()
        {
            Console.Clear();
            Console.WriteLine("A keni një llogari ekzistuese? (po/jo):");
            string hasAccount = Console.ReadLine().ToLower();

            if (hasAccount == "po")
            {
                return LogIn();
            }
            else
            {
                return SignUp();
            }
        }

        private bool SignUp()
        {
            Console.Clear();
            Console.WriteLine("Krijoni një llogari të re.");
            while (true)
            {
                Console.WriteLine("Futni emrin e përdoruesit:");
                string username = Console.ReadLine();

                if (userAccounts.ContainsKey(username))
                {
                    Console.WriteLine("Ky emër përdoruesi tashmë ekziston. Provoni përsëri.");
                    continue;
                }

                Console.WriteLine("Futni një fjalëkalim:");
                string password = Program.ReadPassword(false);
                userAccounts[username] = (password, new LoanCalculator());
                Console.WriteLine("Llogaria u krijua me sukses!");
                return true;
            }
        }

        private bool LogIn()
        {
            Console.Clear();
            Console.WriteLine("Hyni në llogarinë tuaj.");
            Console.WriteLine("Futni emrin e përdoruesit:");
            string username = Console.ReadLine();

            if (!userAccounts.ContainsKey(username))
            {
                Console.WriteLine("Ky emër përdoruesi nuk ekziston.");
                return false;
            }

            Console.WriteLine("Futni fjalëkalimin (fshehur/shfaqur):");
            string password = Program.ReadPassword(false);

            if (userAccounts[username].password == password)
            {
                Console.WriteLine("Hyrja ishte e suksesshme!");
                return true;
            }
            else
            {
                Console.WriteLine("Fjalëkalimi është i pasaktë.");
                return false;
            }
        }

        public static void DisplayAllUsers()
        {
            Console.Clear();
            Console.WriteLine("Lista e përdoruesve:");
            foreach (var user in userAccounts)
            {
                Console.WriteLine($"Përdoruesi: {user.Key}");
                user.Value.loanDetails.DisplayReport();
            }
        }

        public static void DeleteUser()
        {
            Console.Write("Futni emrin e përdoruesit për ta fshirë: ");
            string username = Console.ReadLine();

            if (userAccounts.Remove(username))
            {
                Console.WriteLine($"Përdoruesi {username} u fshi me sukses.");
            }
            else
            {
                Console.WriteLine("Përdoruesi nuk u gjet.");
            }
        }

        public static void UpdateUserDetails()
        {
            Console.Write("Futni emrin e përdoruesit për përditësim: ");
            string username = Console.ReadLine();

            if (userAccounts.ContainsKey(username))
            {
                Console.WriteLine("Futni një fjalëkalim të ri:");
                string newPassword = Program.ReadPassword(false);
                userAccounts[username] = (newPassword, userAccounts[username].loanDetails);
                Console.WriteLine("Të dhënat u përditësuan me sukses.");
            }
            else
            {
                Console.WriteLine("Përdoruesi nuk u gjet.");
            }
        }
    }

    class LoanCalculator
    {
        public void GetLoanDetails()
        {
            Console.WriteLine("\nFutni shumën e kredisë (në euro):");
            LoanAmount = GetValidDoubleInput();

            Console.WriteLine("Futni normën vjetore të interesit (në përqindje, p.sh. 5.5):");
            AnnualInterestRate = GetValidDoubleInput();

            Console.WriteLine("Futni periudhën e kredisë (në muaj):");
            LoanPeriod = GetValidIntInput();
        }

        public void CalculateMonthlyInstallment()
        {
            double monthlyInterestRate = (AnnualInterestRate / 100) / 12;
            MonthlyInstallment = LoanAmount * monthlyInterestRate * Math.Pow(1 + monthlyInterestRate, LoanPeriod) /
                                 (Math.Pow(1 + monthlyInterestRate, LoanPeriod) - 1);
        }

        public void DisplayReport()
        {
            Console.WriteLine("-------------------------------");
            Console.WriteLine($"Shuma e kredisë: {LoanAmount:N2} euro");
            Console.WriteLine($"Norma vjetore e interesit: {AnnualInterestRate:N2}%");
            Console.WriteLine($"Periudha e kredisë: {LoanPeriod} muaj");
            Console.WriteLine($"Kësti mujor: {MonthlyInstallment:N2} euro");
            Console.WriteLine("-------------------------------");
        }

        public void DisplayDetailedInfo()
        {
            Console.WriteLine("-------------------------------");
            Console.WriteLine($"Shuma e kredisë fillestare: {LoanAmount:N2} euro");
            Console.WriteLine($"Norma mujore e interesit: {(AnnualInterestRate / 12):N2}%");
            Console.WriteLine("-------------------------------");
        }

        public void OfferCurrencyConversion()
        {
            const double euroToUsd = 1.1;
            const double euroToGbp = 0.85;

            Console.WriteLine("Zgjidhni valutën për konvertimin (USD ose GBP):");
            string currency = Console.ReadLine().ToUpper();

            double conversionRate = 1;
            string currencySymbol = "€";

            if (currency == "USD")
            {
                conversionRate = euroToUsd;
                currencySymbol = "$";
            }
            else if (currency == "GBP")
            {
                conversionRate = euroToGbp;
                currencySymbol = "£";
            }
            else
            {
                Console.WriteLine("Valuta e zgjedhur nuk është e mbështetur.");
                return;
            }

            double convertedAmount = LoanAmount * conversionRate;
            double convertedInstallment = MonthlyInstallment * conversionRate;

            Console.WriteLine("-------------------------------");
            Console.WriteLine($"Shuma e kredisë: {convertedAmount:N2} {currencySymbol}");
            Console.WriteLine($"Kësti mujor: {convertedInstallment:N2} {currencySymbol}");
            Console.WriteLine("-------------------------------");
        }

        private static double GetValidDoubleInput()
        {
            while (true)
            {
                if (double.TryParse(Console.ReadLine(), out double input) && input > 0)
                {
                    return input;
                }
                Console.WriteLine("Ju lutem futni një vlerë të vlefshme pozitive.");
            }
        }

        private static int GetValidIntInput()
        {
            while (true)
            {
                if (int.TryParse(Console.ReadLine(), out int input) && input > 0)
                {
                    return input;
                }
                Console.WriteLine("Ju lutem futni një numër të vlefshëm pozitiv.");
            }
        }

        public double LoanAmount { get; private set; }
        public double AnnualInterestRate { get; private set; }
        public int LoanPeriod { get; private set; }
        public double MonthlyInstallment { get; private set; }
    }
}
