using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace pz4
{
    public partial class MainWindow : Window
    {
        private List<User> users = new List<User>();
        private string currentFile = "";
        private readonly IUserService userService;

        public MainWindow()
        {
            InitializeComponent();
            userService = new UserService();
            LoadDefaults();
        }

        private void LoadDefaults()
        {
            users.Add(new User("Admin", 30, "admin@test.com", true));
            users.Add(new User("User1", 25, "user1@test.com", true));
            RefreshGrid();
        }

        private void btnLoad_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";

            if (ofd.ShowDialog() == true)
            {
                currentFile = ofd.FileName;
                try
                {
                    var result = userService.LoadUsersFromFile(currentFile);
                    if (result.IsSuccess)
                    {
                        users = result.Data;
                        RefreshGrid();
                        MessageBox.Show("Users loaded successfully!");
                    }
                    else
                    {
                        MessageBox.Show($"Error loading users: {result.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            User newUser = new User("New User", 0, "email@test.com", true);
            users.Add(newUser);
            RefreshGrid();
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridUsers.SelectedItem is User selectedUser)
            {
                users.Remove(selectedUser);
                RefreshGrid();
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(currentFile))
            {
                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
                if (sfd.ShowDialog() == true)
                {
                    currentFile = sfd.FileName;
                }
                else
                {
                    return;
                }
            }

            try
            {
                var result = userService.SaveUsersToFile(users, currentFile);
                if (result.IsSuccess)
                {
                    MessageBox.Show("Saved successfully!");
                }
                else
                {
                    MessageBox.Show($"Save error: {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Save error: {ex.Message}");
            }
        }

        private void RefreshGrid()
        {
            dataGridUsers.ItemsSource = null;
            dataGridUsers.ItemsSource = users;
        }
    }
}

// User.cs
using System.Text.RegularExpressions;

namespace pz4
{
    public class User
    {
        private const int MIN_AGE = 0;
        private const int MAX_AGE = 150;
        private static readonly Regex EmailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        public string Name { get; set; }
        public int Age { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }

        public User(string name, int age, string email, bool isActive)
        {
            Name = name;
            Age = age;
            Email = email;
            IsActive = isActive;
        }

        public string Status => IsActive ? "Active" : "Inactive";
        public string ShortStatus => IsActive ? "A" : "I";

        public string GetInfo() => $"{Name} ({Age}) - {Email} - {Status}";
        public string GetShortInfo() => $"{Name} - {ShortStatus}";

        public bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(Name)) return false;
            if (Age < MIN_AGE || Age > MAX_AGE) return false;
            if (string.IsNullOrWhiteSpace(Email) || !EmailRegex.IsMatch(Email)) return false;
            return true;
        }
    }
}

// UserService.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace pz4
{
    public interface IUserService
    {
        OperationResult<List<User>> LoadUsersFromFile(string filePath);
        OperationResult<bool> SaveUsersToFile(List<User> users, string filePath);
        List<User> FindUsers(SearchCriteria criteria);
        OperationResult<List<User>> ProcessUsers(ProcessingOptions options);
    }

    public class UserService : IUserService
    {
        private List<User> allUsers = new List<User>();
        private const int REQUIRED_FIELD_COUNT = 4;

        public OperationResult<List<User>> LoadUsersFromFile(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                    return OperationResult<List<User>>.Failure("File not found");

                string[] lines = File.ReadAllLines(filePath);
                var users = new List<User>();

                foreach (string line in lines)
                {
                    var userResult = ParseUserFromLine(line);
                    if (userResult.IsSuccess)
                    {
                        users.Add(userResult.Data);
                    }
                }

                return OperationResult<List<User>>.Success(users);
            }
            catch (Exception ex)
            {
                return OperationResult<List<User>>.Failure($"Error loading file: {ex.Message}");
            }
        }

        public OperationResult<bool> SaveUsersToFile(List<User> users, string filePath)
        {
            try
            {
                var lines = users.Select(user =>
                    $"{user.Name},{user.Age},{user.Email},{user.IsActive}");

                File.WriteAllLines(filePath, lines);
                return OperationResult<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return OperationResult<bool>.Failure($"Error saving file: {ex.Message}");
            }
        }

        public List<User> FindUsers(SearchCriteria criteria)
        {
            var query = allUsers.AsEnumerable();

            if (!string.IsNullOrEmpty(criteria.SearchTerm))
            {
                if (criteria.SearchByName)
                    query = query.Where(user => user.Name.Contains(criteria.SearchTerm));

                if (criteria.SearchByEmail)
                    query = query.Where(user => user.Email.Contains(criteria.SearchTerm));
            }

            if (criteria.ActiveOnly)
                query = query.Where(user => user.IsActive);

            return query.ToList();
        }

        public OperationResult<List<User>> ProcessUsers(ProcessingOptions options)
        {
            var loadResult = LoadUsersFromFile(options.FilePath);
            if (!loadResult.IsSuccess)
                return loadResult;

            var users = loadResult.Data;

            if (options.Validate)
                users = users.Where(user => user.IsValid()).ToList();

            if (options.Sort)
                users = users.OrderBy(user => user.Name).ToList();

            if (options.CreateBackup)
                CreateBackup(options.FilePath);

            allUsers = users;
            return OperationResult<List<User>>.Success(users);
        }

        private OperationResult<User> ParseUserFromLine(string line)
        {
            string[] parts = line.Split(',');

            if (parts.Length != REQUIRED_FIELD_COUNT)
                return OperationResult<User>.Failure("Invalid field count");

            try
            {
                var user = new User(
                    name: parts[0].Trim(),
                    age: int.Parse(parts[1]),
                    email: parts[2].Trim(),
                    isActive: bool.Parse(parts[3])
                );

                return OperationResult<User>.Success(user);
            }
            catch (Exception ex)
            {
                return OperationResult<User>.Failure($"Error parsing user data: {ex.Message}");
            }
        }

        private void CreateBackup(string originalFilePath)
        {
            string backupPath = Path.Combine(
                Path.GetDirectoryName(originalFilePath),
                $"backup_{DateTime.Now:yyyyMMddHHmmss}.txt"
            );

            File.Copy(originalFilePath, backupPath);
        }
    }

    // Supporting classes
    public class OperationResult<T>
    {
        public bool IsSuccess { get; }
        public T Data { get; }
        public string ErrorMessage { get; }

        private OperationResult(bool isSuccess, T data, string errorMessage)
        {
            IsSuccess = isSuccess;
            Data = data;
            ErrorMessage = errorMessage;
        }

        public static OperationResult<T> Success(T data) => new OperationResult<T>(true, data, null);
        public static OperationResult<T> Failure(string error) => new OperationResult<T>(false, default(T), error);
    }

    public class SearchCriteria
    {
        public string SearchTerm { get; set; }
        public bool SearchByName { get; set; }
        public bool SearchByEmail { get; set; }
        public bool ActiveOnly { get; set; }
    }

    public class ProcessingOptions
    {
        public string FilePath { get; set; }
        public bool Validate { get; set; }
        public bool Sort { get; set; }
        public bool CreateBackup { get; set; }
    }
}