using System;
using System.Collections.Generic;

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
                    string adminResponse = Console.ReadLine().ToLower();
                    if (adminResponse == "po" && AdminLogin())
                    {
                        RunAdminMode();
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
                Console.ReadKey();
                return true;
            }
            else
            {
                Console.WriteLine("Hyrja si admin dështoi. Provoni përsëri.");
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
                    return;
                }
                else
                {
                    Console.WriteLine("Zgjedhje e pavlefshme. Provoni përsëri.");
                }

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
            Console.WriteLine("Krijoni një llogari të re.");
            while (true)
            {
                Console.WriteLine("Futni emrin e përdoruesit:");
                string username = Console.ReadLine();

                if (userAccounts.ContainsKey(username))
                {
                    Console.WriteLine("Ky emër përdoruesi tashmë ekziston.");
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
            Console.WriteLine("Hyni në llogarinë tuaj.");
            string username = "";

            while (true)
            {
                Console.WriteLine("Futni emrin e përdoruesit ose 'forgot' për rikuperim:");
                username = Console.ReadLine();

                if (username.ToLower() == "forgot")
                {
                    HandleForgotPassword();
                    continue;
                }

                if (!userAccounts.ContainsKey(username))
                {
                    Console.WriteLine("Ky emër përdoruesi nuk ekziston.");
                }
                else
                {
                    break;
                }
            }

            bool showPassword = false;
            while (true)
            {
                Console.WriteLine(showPassword
                    ? "Futni fjalëkalimin (shfaqet):"
                    : "Futni fjalëkalimin (fshehur). Shkruani 'show' për ta shfaqur, 'hide' për ta fshehur:");
                string passwordInput = Program.ReadPassword(showPassword);

                if (passwordInput.ToLower() == "show")
                {
                    showPassword = true;
                    continue;
                }
                else if (passwordInput.ToLower() == "hide")
                {
                    showPassword = false;
                    continue;
                }

                if (userAccounts[username].password == passwordInput)
                {
                    Console.WriteLine("Hyrja ishte e suksesshme!");
                    return true;
                }
                else
                {
                    Console.WriteLine("Fjalëkalimi nuk është korrekt. Provoni përsëri.");
                }
            }
        }

        private static void HandleForgotPassword()
        {
            Console.WriteLine("Futni emrin tuaj të përdoruesit për rikuperim:");
            string username = Console.ReadLine();

            if (userAccounts.TryGetValue(username, out var userDetails))
            {
                Console.WriteLine($"Emri juaj i përdoruesit: {username}");
                Console.WriteLine($"Fjalëkalimi juaj: {userDetails.password}");
                Console.WriteLine("Dëshironi të përditësoni fjalëkalimin tuaj? (po/jo):");
                string updatePassword = Console.ReadLine().ToLower();

                if (updatePassword == "po")
                {
                    Console.Write("Futni një fjalëkalim të ri: ");
                    string newPassword = Program.ReadPassword(false);
                    userAccounts[username] = (newPassword, userDetails.loanDetails);
                    Console.WriteLine("Fjalëkalimi u përditësua me sukses.");
                }
            }
            else
            {
                Console.WriteLine("Përdoruesi nuk u gjet.");
            }
        }

        public static void DisplayAllUsers()
        {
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
                Console.WriteLine("Përdoruesi u fshi me sukses.");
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
                Console.WriteLine("Dëshironi të përditësoni:");
                Console.WriteLine("1. Të dhënat e llogarisë (username/fjalëkalim)");
                Console.WriteLine("2. Të dhënat e kredisë (shuma totale/koha/interesi)");
                string choice = Console.ReadLine();

                if (choice == "1")
                {
                    Console.Write("Futni një username të ri: ");
                    string newUsername = Console.ReadLine();
                    Console.Write("Futni një password të ri: ");
                    string newPassword = Program.ReadPassword(false);

                    var loanDetails = userAccounts[username].loanDetails;
                    userAccounts.Remove(username);
                    userAccounts[newUsername] = (newPassword, loanDetails);
                    Console.WriteLine("Të dhënat e llogarisë u përditësuan me sukses.");
                }
                else if (choice == "2")
                {
                    var loanDetails = userAccounts[username].loanDetails;
                    Console.WriteLine("Përditëso të dhënat e kredisë:");

                    Console.Write("Shuma e re totale e kredisë: ");
                    loanDetails.LoanAmount = LoanCalculator.GetValidDoubleInput();
                    Console.Write("Norma e re e interesit: ");
                    loanDetails.AnnualInterestRate = LoanCalculator.GetValidDoubleInput();
                    Console.Write("Koha e re e kredisë (muaj): ");
                    loanDetails.LoanPeriod = LoanCalculator.GetValidIntInput();

                    Console.WriteLine("Të dhënat e kredisë u përditësuan me sukses.");
                }
                else
                {
                    Console.WriteLine("Zgjedhje e pavlefshme.");
                }
            }
            else
            {
                Console.WriteLine("Përdoruesi nuk u gjet.");
            }
        }
    }

    class LoanCalculator
    {
        public double LoanAmount { get; set; }
        public double AnnualInterestRate { get; set; }
        public int LoanPeriod { get; set; }
        public double MonthlyInstallment { get; private set; }

        public void GetLoanDetails()
        {
            Console.WriteLine("Futni shumën e kredisë:");
            LoanAmount = GetValidDoubleInput();
            Console.WriteLine("Futni normën vjetore të interesit:");
            AnnualInterestRate = GetValidDoubleInput();
            Console.WriteLine("Futni periudhën në muaj:");
            LoanPeriod = GetValidIntInput();
        }

        public void CalculateMonthlyInstallment()
        {
            double monthlyRate = AnnualInterestRate / 100 / 12;
            MonthlyInstallment = LoanAmount * monthlyRate * Math.Pow(1 + monthlyRate, LoanPeriod) /
                                 (Math.Pow(1 + monthlyRate, LoanPeriod) - 1);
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
            double totalInterest = (MonthlyInstallment * LoanPeriod) - LoanAmount;

            Console.WriteLine("-------------------------------");
            Console.WriteLine($"Shuma e kredisë fillestare: {LoanAmount:N2} euro");
            Console.WriteLine($"Norma mujore e interesit: {(AnnualInterestRate / 12):N2}%");
            Console.WriteLine($"Shuma totale e interesit: {totalInterest:N2} euro");
            Console.WriteLine($"Shuma totale për t'u paguar: {(LoanAmount + totalInterest):N2} euro");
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
            double totalInterest = (MonthlyInstallment * LoanPeriod) - LoanAmount;
            double convertedTotal = (LoanAmount + totalInterest) * conversionRate;

            Console.WriteLine("-------------------------------");
            Console.WriteLine($"Shuma e kredisë: {convertedAmount:N2} {currencySymbol}");
            Console.WriteLine($"Kësti mujor: {convertedInstallment:N2} {currencySymbol}");
            Console.WriteLine($"Shuma totale për t'u paguar: {convertedTotal:N2} {currencySymbol}");
            Console.WriteLine("-------------------------------");
        }

        public static double GetValidDoubleInput()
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

        public static int GetValidIntInput()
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
    }
}
