// MedicineManagementAndTrackingSystem.cs
// Complete code with improved password masking and aligned tables

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HealthManagementSystem
{
    // ---------- ENUM ----------
    public enum CategoryType { Senior = 1, PWD = 2, Maintenance = 3 }

    // ---------- BASE MODELS ----------
    public abstract class RecordBase
    {
        public DateTime DateCreated { get; set; } = DateTime.Now;
        public abstract void Display();
    }

    public class Medicine : RecordBase
    {
        public string Name { get; set; } = "";
        public string Dosage { get; set; } = "";
        public List<TimeSpan> Times { get; set; } = new();
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public override void Display()
        {
            // display times with AM/PM for readability, split into up to2 per line
            var timeStrs = Times.Any()
                ? Times.Select(t => DateTime.Today.Add(t).ToString("h:mm tt")).ToList()
                : new List<string> { "-" };

            string duration = $"{StartDate:yyyy-MM-dd} -> {EndDate:yyyy-MM-dd}";

            // prepare lines with up to2 times per line
            var lines = new List<string>();
            for (int i = 0; i < timeStrs.Count; i += 2)
            {
                if (i + 1 < timeStrs.Count)
                    lines.Add(timeStrs[i] + ", " + timeStrs[i + 1]);
                else
                    lines.Add(timeStrs[i]);
            }

            // print first line with name/dosage/duration
            UI.PrintTableRow(new[] { Name, Dosage, lines[0], duration }, new[] { 28, 12, 21, 23 }, ConsoleColor.Cyan);

            // print remaining lines (times only)
            for (int i = 1; i < lines.Count; i++)
            {
                UI.PrintTableRow(new[] { "", "", lines[i], "" }, new[] { 28, 12, 21, 23 }, ConsoleColor.Cyan);
            }
        }
    }

    public class HealthRecord : RecordBase
    {
        public string Doctor { get; set; } = "";
        public string Hospital { get; set; } = "";
        public string Diagnosis { get; set; } = "";
        public DateTime Date { get; set; }

        public override void Display()
        {
            UI.PrintTableRow(new[] { Date.ToString("yyyy-MM-dd"), Doctor, Hospital, Diagnosis }, new[] { 12, 22, 22, 30 }, ConsoleColor.Cyan);
        }
    }

    public class DailyVitals : RecordBase
    {
        public DateTime Date { get; set; } = DateTime.Now.Date;
        public int Systolic { get; set; }
        public int Diastolic { get; set; }
        public double BloodSugar { get; set; }

        public override void Display()
        {
            // determine separate statuses for BP and Sugar, always provide a status
            string bpStatus;
            if (Systolic < 90 || Diastolic < 60) bpStatus = "Low BP";
            else if (Systolic > 140 || Diastolic > 90) bpStatus = "High BP";
            else bpStatus = "Normal";

            // More granular sugar categories:
            // <70 = Low Blood Sugar (hypoglycemia)
            //70-139 = Normal
            //140-199 = Prediabetes
            // >=200 = Diabetes
            string sugarStatus;
            if (BloodSugar < 70) sugarStatus = "Low Blood Sugar";
            else if (BloodSugar < 140) sugarStatus = "Normal";
            else if (BloodSugar <= 199) sugarStatus = "Prediabetes";
            else sugarStatus = "Diabetes";

            var bp = $"{Systolic}/{Diastolic}";
            var sugar = BloodSugar.ToString("F2");
            var color = (bpStatus == "Normal" && sugarStatus == "Normal") ? ConsoleColor.Green : ConsoleColor.Red;
            UI.PrintTableRow(new[] { Date.ToString("yyyy-MM-dd"), bp, bpStatus, sugar, sugarStatus }, new[] { 12, 9, 12, 10, 16 }, color);
        }
    }

    // ---------- PATIENT ----------
    public class Patient
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string Name { get; set; } = "";
        public int Age { get; set; }
        public string Gender { get; set; } = "";
        public CategoryType Category { get; set; }

        public List<Medicine> Medicines { get; set; } = new();
        public List<HealthRecord> HealthRecords { get; set; } = new();

        // Senior
        public List<DailyVitals> VitalsLog { get; set; } = new();

        // PWD
        public string CaregiverName { get; set; } = "";
        public string CaregiverContact { get; set; } = "";

        // Intake log for maintenance: medicine name -> timestamps when doses were taken
        public Dictionary<string, List<DateTime>> IntakeLog { get; set; } = new();

        // Display helpers (table-style)
        public void DisplayProfile()
        {
            UI.CenterHeader("PROFILE");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"Name     : {Name}");
            Console.WriteLine($"Age      : {Age}");
            Console.WriteLine($"Gender   : {(Gender == "M" ? "Male" : "Female")}");
            Console.WriteLine($"Category : {Category}");
            if (Category == CategoryType.PWD && !string.IsNullOrWhiteSpace(CaregiverName))
                Console.WriteLine($"Caregiver: {CaregiverName} ({CaregiverContact})");
            Console.ResetColor();
        }

        public void DisplayRecords()
        {
            UI.CenterHeader("HEALTH RECORDS");

            if (Medicines.Any())
            {
                UI.PrintTableHeader(new[] { "Name", "Dosage", "Times", "Duration" }, new[] { 28, 12, 21, 23 });
                foreach (var m in Medicines) m.Display();
            }
            else
            {
                UI.Error("No medicines yet.\n");
            }

            if (HealthRecords.Any())
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("\n--- DOCTOR RECORDS ---");
                Console.ResetColor();
                UI.PrintTableHeader(new[] { "Date", "Doctor", "Hospital", "Diagnosis" }, new[] { 12, 22, 22, 30 });
                foreach (var r in HealthRecords) r.Display();
            }
            else
            {
                UI.Error("\nNo health records yet.\n");
            }

            Console.WriteLine();
        }

        public void DisplayVitals()
        {
            if (!VitalsLog.Any())
            {
                UI.Error("No vitals logged yet.");
                return;
            }

            UI.CenterHeader("DAILY VITALS");
            // show separate status columns for BP and Sugar
            UI.PrintTableHeader(new[] { "Date", "BP", "BP Status", "Sugar", "Sugar Status" }, new[] { 12, 9, 12, 10, 16 });
            foreach (var v in VitalsLog)
            {
                string bpStatus;
                if (v.Systolic < 90 || v.Diastolic < 60) bpStatus = "Low BP";
                else if (v.Systolic > 140 || v.Diastolic > 90) bpStatus = "High BP";
                else bpStatus = "Normal";

                string sugarStatus;
                if (v.BloodSugar < 70) sugarStatus = "Low Blood Sugar";
                else if (v.BloodSugar < 140) sugarStatus = "Normal";
                else if (v.BloodSugar <= 199) sugarStatus = "Prediabetes";
                else sugarStatus = "Diabetes";

                var bp = $"{v.Systolic}/{v.Diastolic}";
                var sugar = v.BloodSugar.ToString("F2");
                var color = (bpStatus == "Normal" && sugarStatus == "Normal") ? ConsoleColor.Green : ConsoleColor.Red;
                UI.PrintTableRow(new[] { v.Date.ToString("yyyy-MM-dd"), bp, bpStatus, sugar, sugarStatus }, new[] { 12, 9, 12, 10, 16 }, color);
            }
        }

        public void DisplayIntakeLog()
        {
            if (IntakeLog == null || IntakeLog.Count == 0)
            {
                UI.Error("No intake log yet.");
                return;
            }

            UI.CenterHeader("INTAKE LOG");
            UI.PrintTableHeader(new[] { "Medicine", "Last Taken", "Times Today" }, new[] { 28, 22, 12 });
            var today = DateTime.Now.Date;
            foreach (var kv in IntakeLog)
            {
                var times = kv.Value.OrderByDescending(t => t).ToList();
                string last = times.Any() ? times.First().ToString("yyyy-MM-dd HH:mm") : "-";
                int todayCount = times.Count(t => t.Date == today);
                UI.PrintTableRow(new[] { kv.Key, last, todayCount.ToString() }, new[] { 28, 22, 12 });
            }
        }
    }

    // ---------- UI HELPERS ----------
    public static class UI
    {
        public static void CenterHeader(string title)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            int width = Math.Max(Console.WindowWidth, 60);
            string line = new string('=', Math.Min(width - 1, 80));
            Console.WriteLine(line);
            Console.WriteLine(title.PadLeft((Math.Min(width, 80) + title.Length) / 2));
            Console.WriteLine(line);
            Console.WriteLine();
            Console.ResetColor();
        }

        // Simple table printing helpers to keep columns aligned and consistent
        public static void PrintTableRow(string[] columns, int[] widths, ConsoleColor? color = null)
        {
            if (columns == null) return;
            var sb = new StringBuilder();
            for (int i = 0; i < columns.Length; i++)
            {
                var text = columns[i] ?? string.Empty;
                int w = (widths != null && i < widths.Length) ? widths[i] : Math.Max(10, text.Length + 1);
                // ensure we don't overflow a single cell too much
                if (text.Length > w) text = text.Substring(0, w - 3) + "...";
                sb.Append(text.PadRight(w));
                if (i < columns.Length - 1) sb.Append(' ');
            }

            if (color.HasValue) Console.ForegroundColor = color.Value;
            Console.WriteLine(sb.ToString());
            Console.ResetColor();
        }

        public static void PrintTableHeader(string[] headers, int[] widths)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            PrintTableRow(headers, widths, ConsoleColor.Yellow);
            // print underline
            var sb = new StringBuilder();
            for (int i = 0; i < headers.Length; i++)
            {
                int w = (widths != null && i < widths.Length) ? widths[i] : Math.Max(10, headers[i]?.Length ?? 10);
                sb.Append(new string('-', w));
                if (i < headers.Length - 1) sb.Append(' ');
            }
            Console.WriteLine(sb.ToString());
            Console.ResetColor();
        }

        // Input with password masking + Tab toggle to show/hide
        public static string Input(string prompt, bool isPassword = false)
        {
            Console.ForegroundColor = ConsoleColor.White;
            if (isPassword)
                Console.Write(prompt + " (press Tab to toggle): ");
            else
                Console.Write(prompt + ": ");
            Console.ResetColor();

            if (!isPassword)
                return Console.ReadLine() ?? "";

            var sb = new StringBuilder();
            bool show = false;

            // Print initial prompt position
            while (true)
            {
                var key = Console.ReadKey(intercept: true);

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    break;
                }

                // Toggle visibility on Tab
                if (key.Key == ConsoleKey.Tab)
                {
                    show = !show;
                    // redraw current input
                    Console.Write('\r');
                    // clear line after prompt
                    Console.Write(new string(' ', Console.WindowWidth - 1));
                    Console.Write('\r');
                    Console.Write(prompt + " (press Tab to toggle): ");
                    if (show) Console.Write(sb.ToString());
                    else Console.Write(new string('*', sb.Length));
                    continue;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (sb.Length > 0)
                    {
                        sb.Length--;
                        // move cursor back, overwrite with space, move back again
                        Console.Write("\b \b");
                    }
                    continue;
                }

                // ignore other control characters
                if (char.IsControl(key.KeyChar))
                    continue;

                // append and display
                sb.Append(key.KeyChar);
                Console.Write(show ? key.KeyChar : '*');
            }

            return sb.ToString();
        }

        public static void Success(string msg)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(msg);
            Console.ResetColor();
        }

        public static void Error(string msg)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(msg);
            Console.ResetColor();
        }

        public static void Pause()
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("\nPress Enter to continue...");
            Console.ResetColor();
            Console.ReadLine();
        }
    }

    // ---------- INPUT HELPERS (wrapping UI) ----------
    public static class InputHelper
    {
        public static string ReadNonEmpty(string prompt)
        {
            while (true)
            {
                var s = UI.Input(prompt);
                if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
                UI.Error("Invalid input. Please enter a value.");
            }
        }

        public static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
        {
            while (true)
            {
                var s = UI.Input(prompt);
                if (int.TryParse(s, out int v) && v >= min && v <= max) return v;
                UI.Error($"Invalid input. Enter a number between {min} and {max}.");
            }
        }

        public static double ReadDouble(string prompt, double min = double.MinValue, double max = double.MaxValue)
        {
            while (true)
            {
                var s = UI.Input(prompt);
                if (double.TryParse(s, out double v) && v >= min && v <= max) return v;
                UI.Error($"Invalid input. Enter a number between {min} and {max}.");
            }
        }

        public static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                var s = UI.Input(prompt + " (yyyy-mm-dd)");
                if (DateTime.TryParse(s, out DateTime d)) return d.Date;
                UI.Error("Invalid date format. Use yyyy-mm-dd.");
            }
        }

        public static TimeSpan ReadTime(string prompt)
        {
            while (true)
            {
                // Allow both24-hour (HH:mm) and12-hour with AM/PM (h:mm tt)
                var s = UI.Input(prompt + " (e.g.08:30 or8:30 PM)");

                // Try parse as TimeSpan (24-hour hh:mm)
                if (TimeSpan.TryParseExact(s, @"hh\:mm", null, out TimeSpan t))
                    return t;

                // Try parse as DateTime to support AM/PM formats
                if (DateTime.TryParse(s, out DateTime dt))
                    return dt.TimeOfDay;

                UI.Error("Invalid time format. Use HH:mm or h:mm AM/PM.");
            }
        }
    }

    // ---------- DATA SERVICE ----------
    public class DataService
    {
        private readonly string _baseFolder;
        public DataService(string folderName = "HealthSystemData")
        {
            _baseFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), folderName);
            if (!Directory.Exists(_baseFolder)) Directory.CreateDirectory(_baseFolder);
        }

        public void EnsureCategoryFolder(CategoryType category)
        {
            string catFolder = Path.Combine(_baseFolder, category.ToString());
            if (!Directory.Exists(catFolder)) Directory.CreateDirectory(catFolder);
        }

        public string GetFilePathFor(Patient p)
        {
            EnsureCategoryFolder(p.Category);
            return Path.Combine(_baseFolder, p.Category.ToString(), p.Username + ".txt");
        }

        public void SavePatient(Patient p)
        {
            EnsureCategoryFolder(p.Category);
            string file = GetFilePathFor(p);

            using var sw = new StreamWriter(file, false, Encoding.UTF8);
            sw.WriteLine($"Username:{p.Username}");
            sw.WriteLine($"Password:{p.Password}");
            sw.WriteLine($"Name:{p.Name}");
            sw.WriteLine($"Age:{p.Age}");
            sw.WriteLine($"Gender:{p.Gender}");
            sw.WriteLine($"Category:{p.Category}");

            // Medicines (always)
            sw.WriteLine("===MEDICINES===");
            foreach (var m in p.Medicines)
            {
                string times = string.Join(",", m.Times.Select(t => t.ToString(@"hh\:mm")));
                sw.WriteLine($"{m.Name}|{m.Dosage}|{times}|{m.StartDate:yyyy-MM-dd}|{m.EndDate:yyyy-MM-dd}");
            }

            // Health records (always)
            sw.WriteLine("===HEALTHRECORDS===");
            foreach (var r in p.HealthRecords)
                sw.WriteLine($"{r.Doctor}|{r.Hospital}|{r.Diagnosis}|{r.Date:yyyy-MM-dd}");

            // Vitals (only for Senior)
            if (p.Category == CategoryType.Senior)
            {
                sw.WriteLine("===VITALS===");
                foreach (var v in p.VitalsLog)
                    sw.WriteLine($"{v.Date:yyyy-MM-dd}|{v.Systolic}|{v.Diastolic}|{v.BloodSugar}");
            }

            // Caregiver (only for PWD)
            if (p.Category == CategoryType.PWD)
            {
                sw.WriteLine("===CAREGIVER===");
                sw.WriteLine($"{p.CaregiverName}|{p.CaregiverContact}");
            }

            // Intake log (only for Maintenance)
            if (p.Category == CategoryType.Maintenance)
            {
                sw.WriteLine("===INTAKELOG===");
                if (p.IntakeLog != null)
                {
                    foreach (var kv in p.IntakeLog)
                    {
                        // Use a readable datetime format instead of the round-trip "o" format to avoid long timezone/fractional parts
                        var times = string.Join(",", kv.Value.Select(dt => dt.ToString("yyyy-MM-dd HH:mm")));
                        sw.WriteLine($"{kv.Key}|{times}");
                    }
                }
            }
        }

        private static string ReadValue(string line)
            => line.Contains(":") ? line.Substring(line.IndexOf(":") + 1) : "";

        // This method completes loading all patient data from files.
        public List<Patient> LoadAll()
        {
            var result = new List<Patient>();
            if (!Directory.Exists(_baseFolder)) return result;

            foreach (var catFolder in Directory.GetDirectories(_baseFolder))
            {
                foreach (var file in Directory.GetFiles(catFolder, "*.txt"))
                {
                    try
                    {
                        var lines = File.ReadAllLines(file);
                        if (lines.Length < 6) continue;

                        var p = new Patient
                        {
                            Username = ReadValue(lines[0]),
                            Password = ReadValue(lines[1]),
                            Name = ReadValue(lines[2]),
                            Age = int.Parse(ReadValue(lines[3])),
                            Gender = ReadValue(lines[4]),
                            Category = Enum.Parse<CategoryType>(ReadValue(lines[5]))
                        };

                        int idx = 6;

                        // MEDICINES
                        while (idx < lines.Length && lines[idx].Trim() != "===MEDICINES===") idx++;
                        if (idx < lines.Length && lines[idx].Trim() == "===MEDICINES===") idx++;
                        while (idx < lines.Length && lines[idx].Trim() != "===HEALTHRECORDS===")
                        {
                            var line = lines[idx].Trim();
                            if (!string.IsNullOrWhiteSpace(line) && line.Contains("|"))
                            {
                                var parts = line.Split('|');
                                if (parts.Length >= 5)
                                {
                                    var med = new Medicine
                                    {
                                        Name = parts[0],
                                        Dosage = parts[1],
                                        Times = parts[2].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ts => TimeSpan.ParseExact(ts.Trim(), @"hh\:mm", null)).ToList(),
                                        StartDate = DateTime.Parse(parts[3]),
                                        EndDate = DateTime.Parse(parts[4])
                                    };
                                    p.Medicines.Add(med);
                                }
                            }
                            idx++;
                        }

                        // HEALTH RECORDS
                        while (idx < lines.Length && lines[idx].Trim() != "===HEALTHRECORDS===") idx++;
                        if (idx < lines.Length && lines[idx].Trim() == "===HEALTHRECORDS===") idx++;
                        while (idx < lines.Length && lines[idx].Trim() != "===VITALS===" && lines[idx].Trim() != "===CAREGIVER===" && lines[idx].Trim() != "===INTAKELOG===")
                        {
                            var line = lines[idx].Trim();
                            if (!string.IsNullOrWhiteSpace(line) && line.Contains("|"))
                            {
                                var parts = line.Split('|');
                                if (parts.Length >= 4)
                                {
                                    p.HealthRecords.Add(new HealthRecord
                                    {
                                        Doctor = parts[0],
                                        Hospital = parts[1],
                                        Diagnosis = parts[2],
                                        Date = DateTime.Parse(parts[3])
                                    });
                                }
                            }
                            idx++;
                        }

                        // VITALS (only load if category is Senior)
                        if (p.Category == CategoryType.Senior)
                        {
                            while (idx < lines.Length && lines[idx].Trim() != "===VITALS===") idx++;
                            if (idx < lines.Length && lines[idx].Trim() == "===VITALS===") idx++;
                            while (idx < lines.Length && lines[idx].Trim() != "===CAREGIVER===" && lines[idx].Trim() != "===INTAKELOG===")
                            {
                                var line = lines[idx].Trim();
                                if (!string.IsNullOrWhiteSpace(line) && line.Contains("|"))
                                {
                                    var parts = line.Split('|');
                                    if (parts.Length >= 4)
                                    {
                                        p.VitalsLog.Add(new DailyVitals
                                        {
                                            Date = DateTime.Parse(parts[0]),
                                            Systolic = int.Parse(parts[1]),
                                            Diastolic = int.Parse(parts[2]),
                                            BloodSugar = double.Parse(parts[3])
                                        });
                                    }
                                }
                                idx++;
                            }
                        }
                        else
                        {
                            // skip any VITALS section if present
                            while (idx < lines.Length && lines[idx].Trim() != "===CAREGIVER===" && lines[idx].Trim() != "===INTAKELOG===") idx++;
                        }

                        // CAREGIVER (only for PWD)
                        if (p.Category == CategoryType.PWD)
                        {
                            while (idx < lines.Length && lines[idx].Trim() != "===CAREGIVER===") idx++;
                            if (idx < lines.Length && lines[idx].Trim() == "===CAREGIVER===") idx++;
                            if (idx < lines.Length && lines[idx].Contains("|"))
                            {
                                var parts = lines[idx].Split('|');
                                if (parts.Length >= 2)
                                {
                                    p.CaregiverName = parts[0];
                                    p.CaregiverContact = parts[1];
                                    idx++;
                                }
                            }
                        }
                        else
                        {
                            // skip caregiver section if present
                            while (idx < lines.Length && lines[idx].Trim() != "===INTAKELOG===") idx++;
                        }

                        // INTAKE LOG (only for Maintenance)
                        if (p.Category == CategoryType.Maintenance)
                        {
                            while (idx < lines.Length && lines[idx].Trim() != "===INTAKELOG===") idx++;
                            if (idx < lines.Length && lines[idx].Trim() == "===INTAKELOG===") idx++;
                            while (idx < lines.Length && !string.IsNullOrWhiteSpace(lines[idx]))
                            {
                                var line = lines[idx].Trim();
                                if (line.Contains("|"))
                                {
                                    var parts = line.Split('|');
                                    var medName = parts[0];
                                    var times = parts.Length > 1 ? parts[1] : "";
                                    if (!string.IsNullOrWhiteSpace(times))
                                    {
                                        p.IntakeLog[medName] = new List<DateTime>();
                                        foreach (var ts in times.Split(',', StringSplitOptions.RemoveEmptyEntries))
                                        {
                                            if (DateTime.TryParse(ts, out var dt)) p.IntakeLog[medName].Add(dt);
                                        }
                                    }
                                }
                                idx++;
                            }
                        }

                        result.Add(p);
                    }
                    catch
                    {
                        // skip malformed files
                    }
                }
            }

            return result;
        }
    }

    // ---------- REMINDERS ----------
    public static class ReminderService
    {
        public static void ShowReminders(Patient p)
        {
            UI.CenterHeader("TODAY'S REMINDERS");
            bool any = false;
            var today = DateTime.Now.Date;

            // Prepare list of medicines for today
            var todays = p.Medicines.Where(m => today >= m.StartDate.Date && today <= m.EndDate.Date).ToList();

            if (todays.Any())
            {
                UI.PrintTableHeader(new[] { "Name", "Dosage", "Times" }, new[] { 28, 12, 30 });
                foreach (var med in todays)
                {
                    if (today < med.StartDate.Date || today > med.EndDate.Date) continue;
                    // display times with AM/PM
                    string times = med.Times.Any() ? string.Join(", ", med.Times.Select(t => DateTime.Today.Add(t).ToString("h:mm tt"))) : "-";
                    UI.PrintTableRow(new[] { med.Name, med.Dosage, times }, new[] { 28, 12, 30 }, ConsoleColor.Yellow);
                    any = true;
                }
            }

            if (!any)
                UI.Error("No reminders for today.");

            Console.WriteLine();
            UI.Pause();
        }
    }

    // ---------- HEALTH MANAGER ----------
    public class HealthManager
    {
        private readonly DataService _ds;
        public List<Patient> Patients { get; private set; } = new();

        public HealthManager()
        {
            _ds = new DataService();
            Patients = _ds.LoadAll();
        }

        // Username checks are now case-sensitive (exact match)
        public bool UsernameExists(string username)
            => Patients.Any(p => p.Username.Equals(username, StringComparison.Ordinal));

        public void Register()
        {
            Console.Clear();
            UI.CenterHeader("REGISTRATION");

            string username;
            while (true)
            {
                username = InputHelper.ReadNonEmpty("Username");
                if (!UsernameExists(username)) break;
                UI.Error("Username already exists. Try another.");
            }

            string password = UI.Input("Password", true);
            string name = InputHelper.ReadNonEmpty("Full name");
            int age = InputHelper.ReadInt("Age", 0, 150);
            string gender;
            while (true)
            {
                gender = UI.Input("Gender (M/F)").Trim().ToUpper();
                if (gender == "M" || gender == "F") break;
                UI.Error("Invalid input. Enter M or F.");
            }

            Console.WriteLine("Select category: [1] Senior  [2] PWD  [3] Maintenance");
            int cat = InputHelper.ReadInt("Enter 1, 2, or 3", 1, 3);

            var newPatient = new Patient
            {
                Username = username,
                Password = password,
                Name = name,
                Age = age,
                Gender = gender,
                Category = (CategoryType)cat
            };

            Patients.Add(newPatient);
            _ds.SavePatient(newPatient);

            UI.Success("\nRegistration successful!");
            UI.Pause();
        }

        public Patient? Login()
        {
            Console.Clear();
            UI.CenterHeader("LOGIN");

            string username = InputHelper.ReadNonEmpty("Username");
            string password = UI.Input("Password", true);

            // Username lookup is case-sensitive now
            var user = Patients.FirstOrDefault(p => p.Username.Equals(username, StringComparison.Ordinal));

            if (user == null)
            {
                UI.Error("\nUser not found.");
                UI.Pause();
                return null;
            }

            if (user.Password != password)
            {
                UI.Error("\nIncorrect password.");
                UI.Pause();
                return null;
            }

            UI.Success($"\nWelcome back, {user.Name}!");
            UI.Pause();
            return user;
        }

        public void SavePatient(Patient p) => _ds.SavePatient(p);
    }

    // ---------- PROGRAM ----------
    public class Program
    {
        private static readonly HealthManager Manager = new();

        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;

            while (true)
            {
                Console.Clear();
                UI.CenterHeader("MEDICINE MANAGEMENT AND TRACKING SYSTEM");

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("[1] Login");
                Console.WriteLine("[2] Register");
                Console.WriteLine("[3] Exit\n");
                Console.ResetColor();

                string choice = InputHelper.ReadNonEmpty("Choice");

                if (choice == "1")
                {
                    var user = Manager.Login();
                    if (user != null) UserSession(user);
                }
                else if (choice == "2")
                {
                    Manager.Register();
                }
                else if (choice == "3")
                {
                    UI.Success("\nThank you for using the Medicine Management and Tracking System!");
                    break;
                }
                else
                {
                    UI.Error("\nInvalid choice.");
                    UI.Pause();
                }
            }
        }

        private static void UserSession(Patient user)
        {
            bool stay = true;

            while (stay)
            {
                Console.Clear();
                UI.CenterHeader($"{user.Category} DASHBOARD");

                // Build dynamic menu including category-specific options
                var menu = new List<string>
                {
                    "View Profile",
                    "View Health Records",
                    "Add Medicine",
                    "Edit Medicine",
                    "Delete Medicine",
                    "Add Health Record",
                    "Check Reminders"
                };

                if (user.Category == CategoryType.Senior)
                {
                    menu.Add("Log Vitals");
                    menu.Add("View Vitals");
                }
                else if (user.Category == CategoryType.PWD)
                {
                    menu.Add("Update Caregiver");
                }
                else if (user.Category == CategoryType.Maintenance)
                {
                    menu.Add("Log Dose Taken");
                    menu.Add("View Intake Log");
                }

                menu.Add("Logout");

                Console.ForegroundColor = ConsoleColor.Yellow;
                for (int i = 0; i < menu.Count; i++)
                {
                    Console.WriteLine($"[{i + 1}] {menu[i]}");
                }
                Console.ResetColor();

                int choice = InputHelper.ReadInt("Choice", 1, menu.Count);
                string selected = menu[choice - 1];

                switch (selected)
                {
                    case "View Profile":
                        Console.Clear();
                        user.DisplayProfile();
                        UI.Pause();
                        break;

                    case "View Health Records":
                        Console.Clear();
                        user.DisplayRecords();
                        UI.Pause();
                        break;

                    case "Add Medicine":
                        AddMedicine(user);
                        break;

                    case "Edit Medicine":
                        EditMedicine(user);
                        break;

                    case "Delete Medicine":
                        DeleteMedicine(user);
                        break;

                    case "Add Health Record":
                        AddHealthRecord(user);
                        break;

                    case "Check Reminders":
                        Console.Clear();
                        ReminderService.ShowReminders(user);
                        break;

                    case "Log Vitals":
                        Console.Clear();
                        int sys = InputHelper.ReadInt("Systolic BP", 50, 250);
                        int dia = InputHelper.ReadInt("Diastolic BP", 30, 150);
                        double sugar = InputHelper.ReadDouble("Blood Sugar (mg/dL)", 20, 800);
                        user.VitalsLog.Add(new DailyVitals { Date = DateTime.Now, Systolic = sys, Diastolic = dia, BloodSugar = sugar });
                        UI.Success("Vitals logged.");
                        UI.Pause();
                        break;

                    case "View Vitals":
                        Console.Clear();
                        user.DisplayVitals();
                        UI.Pause();
                        break;

                    case "Update Caregiver":
                        Console.Clear();
                        string cgName = InputHelper.ReadNonEmpty("Caregiver Name");
                        string cgContact = InputHelper.ReadNonEmpty("Caregiver Contact");
                        user.CaregiverName = cgName;
                        user.CaregiverContact = cgContact;
                        UI.Success("Caregiver updated.");
                        UI.Pause();
                        break;

                    case "Log Dose Taken":
                        Console.Clear();
                        UI.CenterHeader("LOG DOSE TAKEN");

                        if (!user.Medicines.Any()) { UI.Error("No medicines available to log."); UI.Pause(); break; }

                        var todayDate = DateTime.Now.Date;
                        var todaysMeds = user.Medicines.Where(m => todayDate >= m.StartDate.Date && todayDate <= m.EndDate.Date).ToList();

                        if (!todaysMeds.Any()) { UI.Error("No medicines scheduled for today."); UI.Pause(); break; }

                        // Print a clean table of today's medicines
                        UI.PrintTableHeader(new[] { "#", "Name", "Dosage", "Times/Day", "Scheduled Times" }, new[] { 3, 28, 12, 10, 30 });
                        for (int i = 0; i < todaysMeds.Count; i++)
                        {
                            var m = todaysMeds[i];
                            int timesPerDay = m.Times?.Count ?? 0;
                            var timesText = timesPerDay > 0 ? string.Join(", ", m.Times.Select(t => DateTime.Today.Add(t).ToString("h:mm tt"))) : "-";
                            UI.PrintTableRow(new[] { (i + 1).ToString(), m.Name, m.Dosage, timesPerDay.ToString(), timesText }, new[] { 3, 28, 12, 10, 30 }, ConsoleColor.Cyan);
                        }

                        int selIndex = InputHelper.ReadInt("Select medicine", 1, todaysMeds.Count);
                        var selectedMed = todaysMeds[selIndex - 1];

                        // show scheduled times for the medicine (AM/PM)
                        var scheduledDateTimes = (selectedMed.Times ?? new List<TimeSpan>()).Select(t => todayDate.Add(t)).OrderBy(d => d).ToList();

                        // get today's logged times for this medicine
                        var loggedTimes = user.IntakeLog.ContainsKey(selectedMed.Name)
                        ? user.IntakeLog[selectedMed.Name].Where(dt => dt.Date == todayDate).ToList()
                        : new List<DateTime>();

                        // determine which scheduled slots are still remaining (not already logged near their scheduled time)
                        var remainingSlots = new List<DateTime>();
                        foreach (var sdt in scheduledDateTimes)
                        {
                            bool slotTaken = loggedTimes.Any(lt => Math.Abs((lt - sdt).TotalMinutes) <= 30);
                            if (!slotTaken) remainingSlots.Add(sdt);
                        }

                        // prepare display with "(taken)" markers
                        var scheduledDisplay = scheduledDateTimes.Select(sdt =>
                        {
                            var taken = loggedTimes.Any(lt => Math.Abs((lt - sdt).TotalMinutes) <= 30);
                            return sdt.ToString("h:mm tt") + (taken ? " (taken)" : "");
                        }).ToList();

                        Console.WriteLine();
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine($"Scheduled time(s) for {selectedMed.Name} today: {(scheduledDisplay.Count > 0 ? string.Join(", ", scheduledDisplay) : "(no scheduled times)")}");
                        Console.ResetColor();

                        // check if current time is within ±30 minutes of any remaining scheduled slot
                        var now = DateTime.Now;
                        bool nearScheduled = remainingSlots.Any(sdt => Math.Abs((now - sdt).TotalMinutes) <= 30);

                        if (!nearScheduled)
                        {
                            // clearer confirmation sentence
                            string timesText = scheduledDisplay.Count > 0 ? string.Join(", ", scheduledDisplay) : "(no scheduled times)";
                            string confirmPrompt = $"Your scheduled time(s) for taking '{selectedMed.Name}' today are {timesText}.\nYou are not within ±30 minutes of any scheduled time. Do you still want to log this dose? (Y/N)";
                            var resp = UI.Input(confirmPrompt).Trim().ToUpper();
                            if (resp != "Y" && resp != "YES") { UI.Error("Dose not logged."); UI.Pause(); break; }
                        }

                        int allowedPerDay = selectedMed.Times?.Count ?? 1;
                        int takenTodayCount = 0;
                        if (user.IntakeLog.ContainsKey(selectedMed.Name))
                            takenTodayCount = user.IntakeLog[selectedMed.Name].Count(dt => dt.Date == todayDate);

                        if (takenTodayCount >= allowedPerDay)
                        {
                            UI.Error($"You have already logged the maximum ({allowedPerDay}) dose{(allowedPerDay == 1 ? "" : "s")} for {selectedMed.Name} today.");
                            UI.Pause();
                            break;
                        }

                        var logNow = DateTime.Now;
                        if (!user.IntakeLog.ContainsKey(selectedMed.Name)) user.IntakeLog[selectedMed.Name] = new List<DateTime>();
                        user.IntakeLog[selectedMed.Name].Add(logNow);

                        UI.Success($"\nSuccessfully logged dose for {selectedMed.Name} at {logNow:yyyy-MM-dd HH:mm}. ({takenTodayCount + 1}/{allowedPerDay} today)");
                        UI.Pause();
                        break;

                    case "View Intake Log":
                        Console.Clear();
                        user.DisplayIntakeLog();
                        UI.Pause();
                        break;

                    case "Logout":
                        stay = false;
                        break;

                    default:
                        UI.Error("\nInvalid choice.");
                        UI.Pause();
                        break;
                }

                Manager.SavePatient(user);
            }
        }

        private static void AddMedicine(Patient user)
        {
            Console.Clear();
            UI.CenterHeader("ADD MEDICINE");

            string name = InputHelper.ReadNonEmpty("Medicine Name");
            string dosage = InputHelper.ReadNonEmpty("Dosage");

            // limit frequency to5 times per day
            int timesCount = InputHelper.ReadInt("Number of times per day", 1, 5);
            var times = new List<TimeSpan>();
            for (int i = 0; i < timesCount; i++)
                times.Add(InputHelper.ReadTime($"Time #{i + 1}"));

            DateTime start = InputHelper.ReadDate("Start Date");
            DateTime end;
            while (true)
            {
                end = InputHelper.ReadDate("End Date");
                if (end >= start) break;
                UI.Error("End date must be after start date.");
            }

            user.Medicines.Add(new Medicine
            {
                Name = name,
                Dosage = dosage,
                Times = times,
                StartDate = start,
                EndDate = end
            });

            UI.Success("\nMedicine added successfully!");
            UI.Pause();
        }

        private static void EditMedicine(Patient user)
        {
            Console.Clear();
            UI.CenterHeader("EDIT MEDICINE");

            if (!user.Medicines.Any())
            {
                UI.Error("No medicines to edit.");
                UI.Pause();
                return;
            }

            for (int i = 0; i < user.Medicines.Count; i++)
                Console.WriteLine($"[{i + 1}] {user.Medicines[i].Name} ({user.Medicines[i].Dosage})");

            int choice = InputHelper.ReadInt("Select medicine to edit", 1, user.Medicines.Count);
            var med = user.Medicines[choice - 1];

            bool editing = true;
            while (editing)
            {
                Console.Clear();
                UI.CenterHeader("EDIT MEDICINE - " + med.Name);
                Console.WriteLine("[1] Edit Name");
                Console.WriteLine("[2] Edit Dosage");
                Console.WriteLine("[3] Edit Times");
                Console.WriteLine("[4] Edit Start Date");
                Console.WriteLine("[5] Edit End Date");
                Console.WriteLine("[6] Done");

                int opt = InputHelper.ReadInt("Choice", 1, 6);
                switch (opt)
                {
                    case 1:
                        med.Name = InputHelper.ReadNonEmpty($"Medicine Name ({med.Name})");
                        break;
                    case 2:
                        med.Dosage = InputHelper.ReadNonEmpty($"Dosage ({med.Dosage})");
                        break;
                    case 3:
                        // edit times (limit to5)
                        int timesCount = InputHelper.ReadInt("Number of times per day", 1, 5);
                        var times = new List<TimeSpan>();
                        for (int i = 0; i < timesCount; i++)
                            times.Add(InputHelper.ReadTime($"Time #{i + 1}"));
                        med.Times = times;
                        break;
                    case 4:
                        med.StartDate = InputHelper.ReadDate($"Start Date ({med.StartDate:yyyy-MM-dd})");
                        break;
                    case 5:
                        while (true)
                        {
                            var end = InputHelper.ReadDate($"End Date ({med.EndDate:yyyy-MM-dd})");
                            if (end >= med.StartDate)
                            {
                                med.EndDate = end;
                                break;
                            }
                            UI.Error("End date must be after start date.");
                        }
                        break;
                    case 6:
                        editing = false;
                        break;
                }
            }

            UI.Success("\nMedicine updated successfully!");
            UI.Pause();
        }

        private static void DeleteMedicine(Patient user)
        {
            Console.Clear();
            UI.CenterHeader("DELETE MEDICINE");

            if (!user.Medicines.Any())
            {
                UI.Error("No medicines to delete.");
                UI.Pause();
                return;
            }

            for (int i = 0; i < user.Medicines.Count; i++)
                Console.WriteLine($"[{i + 1}] {user.Medicines[i].Name} ({user.Medicines[i].Dosage})");

            int choice = InputHelper.ReadInt("Select medicine to delete", 1, user.Medicines.Count);

            user.Medicines.RemoveAt(choice - 1);

            UI.Success("\nMedicine deleted successfully!");
            UI.Pause();
        }

        private static void AddHealthRecord(Patient user)
        {
            Console.Clear();
            UI.CenterHeader("ADD HEALTH RECORD");

            string doctor = InputHelper.ReadNonEmpty("Doctor Name");
            string hospital = InputHelper.ReadNonEmpty("Hospital Name");
            string diagnosis = InputHelper.ReadNonEmpty("Diagnosis");
            DateTime date = InputHelper.ReadDate("Date");

            // Prevent adding duplicate health records (same doctor, hospital, diagnosis, and date)
            bool exists = user.HealthRecords.Any(hr =>
                string.Equals(hr.Doctor, doctor, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(hr.Hospital, hospital, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(hr.Diagnosis, diagnosis, StringComparison.OrdinalIgnoreCase) &&
                hr.Date.Date == date.Date);

            if (exists)
            {
                UI.Error("A matching health record already exists and will not be added.");
                UI.Pause();
                return;
            }

            user.HealthRecords.Add(new HealthRecord
            {
                Doctor = doctor,
                Hospital = hospital,
                Diagnosis = diagnosis,
                Date = date
            });

            UI.Success("\nHealth record added successfully!");
            UI.Pause();
        }
    }
}       