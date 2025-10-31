using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace pz4
{
    // НАРУШЕНИЕ SOLID: класс нарушает SRP - делает всё: файлы, валидацию, поиск, сортировку
    public class UserService
    {
        private List<User> allUsers = new List<User>();

        // ДЛИННЫЙ МЕТОД: 30+ строк, делает 5 разных операций
        // НАРУШЕНИЕ SOLID: нарушение SRP - один метод делает всё
        public void ProcessUsers(string filePath, bool backup, bool validate, bool sort)
        {
            if (File.Exists(filePath))
            {
                string[] lines = File.ReadAllLines(filePath);
                foreach (string line in lines)
                {
                    string[] parts = line.Split(',');

                    // МАГИЧЕСКИЕ ЧИСЛА: 4, 0, 1, 2, 3 - индексы без констант
                    if (parts.Length >= 4)  // МАГИЧЕСКОЕ ЧИСЛО
                    {
                        // ПЛОХИЕ ИМЕНА ПЕРЕМЕННЫХ: "u" вместо "user"
                        User u = new User();  // ПЛОХОЕ ИМЯ
                        u.Name = parts[0];    // МАГИЧЕСКОЕ ЧИСЛО
                        u.Age = int.Parse(parts[1]);  // МАГИЧЕСКОЕ ЧИСЛО
                        u.Email = parts[2];   // МАГИЧЕСКОЕ ЧИСЛО
                        u.IsActive = bool.Parse(parts[3]);  // МАГИЧЕСКОЕ ЧИСЛО

                        if (validate)
                        {
                            if (u.IsValid())
                            {
                                allUsers.Add(u);
                            }
                        }
                        else
                        {
                            allUsers.Add(u);
                        }
                    }
                }

                if (sort)
                {
                    allUsers = allUsers.OrderBy(u => u.Name).ToList();
                }

                if (backup)
                {
                    string backupPath = Path.Combine(Path.GetDirectoryName(filePath),
                                                    "backup_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".txt");
                    File.WriteAllLines(backupPath, lines);
                }
            }
        }

        // ДЛИННЫЙ МЕТОД: сложная логика с множеством условий
        // НАРУШЕНИЕ SOLID: нарушение OCP - для нового критерия поиска нужно менять метод
        public List<User> FindUsers(string search, bool byName, bool byEmail, bool activeOnly)
        {
            List<User> result = new List<User>();

            foreach (User user in allUsers)
            {
                // ПЛОХИЕ ИМЕНА ПЕРЕМЕННЫХ: "matches" - неясно что означает
                bool matches = false;  // ПЛОХОЕ ИМЯ

                if (byName && user.Name.Contains(search))
                {
                    matches = true;
                }

                if (byEmail && user.Email.Contains(search))
                {
                    matches = true;
                }

                if (activeOnly && !user.IsActive)
                {
                    matches = false;
                }

                if (matches)
                {
                    result.Add(user);
                }
            }

            return result;
        }

        // ПОВТОРЯЮЩИЙСЯ КОД: дублирование логики сохранения из ProcessUsers
        public void ExportUsers(string filePath, bool activeOnly)
        {
            List<string> lines = new List<string>();
            foreach (User user in allUsers)
            {
                if (!activeOnly || user.IsActive)
                {
                    // ПОВТОРЯЮЩИЙСЯ КОД: та же логика форматирования что и в ProcessUsers
                    lines.Add($"{user.Name},{user.Age},{user.Email},{user.IsActive}");
                }
            }
            File.WriteAllLines(filePath, lines);
        }
    }
}