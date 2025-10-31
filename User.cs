using System;

namespace pz4
{
    public class User
    {
        public string Name { get; set; }
        public int Age { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }

        // ПОВТОРЯЮЩИЙСЯ КОД: дублирование логики статуса в двух методах
        public string GetInfo()
        {
            string status = IsActive ? "Active" : "Inactive";
            return $"{Name} ({Age}) - {Email} - {status}";
        }

        // ПОВТОРЯЮЩИЙСЯ КОД: та же логика статуса, но в другом формате
        public string GetShortInfo()
        {
            string status = IsActive ? "A" : "I";
            return $"{Name} - {status}";
        }

        // МАГИЧЕСКИЕ ЧИСЛА: 0 и 150 без пояснений
        // НАРУШЕНИЕ SOLID: валидация размазана по классам
        public bool IsValid()
        {
            if (string.IsNullOrEmpty(Name)) return false;
            if (Age < 0 || Age > 150) return false;  // МАГИЧЕСКИЕ ЧИСЛА
            if (string.IsNullOrEmpty(Email) || !Email.Contains("@")) return false;
            return true;
        }
    }
}