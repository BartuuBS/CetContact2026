using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CetContact.Data;
using CetContact.Models;

namespace CetContact.ViewModels;

public partial class ContactViewModel : ObservableObject
{
    private readonly CetContactDatabase _database;
    private List<PhoneContact> _all_contacts = [];

    public ContactViewModel(CetContactDatabase database) {
        _database = database;
        LoadContacts();
    }

    public ObservableCollection<PhoneContact> Contacts { get; } = [];
    public ObservableCollection<contactPhone> PhoneNumbers { get; } = [];
    [ObservableProperty]
    public partial string Name { get; set; } = "";
    [ObservableProperty]
    public partial string PhoneDraft { get; set; } = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPhoneWarning))]
    public partial string PhoneWarning { get; set; } = "";
    [ObservableProperty]
    public partial string Email { get; set; } = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEmailWarning))]
    public partial string EmailWarning { get; set; } = "";
    [ObservableProperty]
    public partial string SearchText { get; set; } = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    public partial PhoneContact? SelectedContact { get; set; }

    public string SaveButtonText => SelectedContact == null ? "Add" : "Update";
    public bool HasPhoneWarning => !string.IsNullOrWhiteSpace(PhoneWarning);
    public bool HasEmailWarning => !string.IsNullOrWhiteSpace(EmailWarning);

    partial void OnPhoneDraftChanged(string value) {
        try {
            PhoneWarning = string.IsNullOrWhiteSpace(value) || value.All(char.IsDigit)
                ? ""
                : "Phone numbers must contain digits only.";
        }
        catch (Exception ex) {
            PhoneWarning = "Phone number could not be checked: " + ex.Message;
        }
    }
    partial void OnEmailChanged(string value) {
        try {
            EmailWarning = string.IsNullOrWhiteSpace(value) || IsValidEmail(value)
                ? ""
                : "Enter a valid email address, such as user@domain.com.";
        }
        catch (Exception ex) {
            EmailWarning = "Email could not be checked: " + ex.Message;
        }
    }
    partial void OnSearchTextChanged(string value) {
        try {
            ApplyFilter();
        }
        catch (Exception ex) {
            _ = ShowAlertAsync("Search error", "Could not filter contacts: " + ex.Message);
        }
    }
    partial void OnSelectedContactChanged(PhoneContact? value) {
        try {
            Name = value?.Name ?? "";
            Email = value?.Email ?? "";
            PhoneDraft = "";
            PhoneWarning = "";
            EmailWarning = "";
            PhoneNumbers.Clear();

            if (value != null) {
                foreach (var phone in value.phone_numbers) {
                    PhoneNumbers.Add(phone);
                }
            }
        }
        catch (Exception ex) {_ = ShowAlertAsync("Error", "Could not load the selected contact: " + ex.Message);
        }
    }
    private void LoadContacts() {
        try {
            _all_contacts = _database.GetAll();
            foreach (var contact in _all_contacts) {
                contact.phone_numbers.Clear();
                foreach (var phone in _database.GetPhoneNumbers(contact.Id)) {
                    contact.phone_numbers.Add(phone);
                }
            }

            ApplyFilter();
        }
        catch (Exception ex) {
            _ = ShowAlertAsync("Error", "Could not load contacts: " + ex.Message);
        }
    }
    private void ApplyFilter() {
        try {
            var query = (SearchText ?? "").Trim();
            var filtered_contacts = string.IsNullOrWhiteSpace(query)
                ? _all_contacts
                : _all_contacts.Where(contact =>
                    Matches(contact.Name, query) ||
                    Matches(contact.Email, query) ||
                    Matches(contact.PhoneNumber, query) ||
                    contact.phone_numbers.Any(phone => Matches(phone.number, query)))
                    .ToList();
            Contacts.Clear();
            foreach (var contact in filtered_contacts) {
                Contacts.Add(contact);
            }
        }
        catch (Exception ex) {
            throw new InvalidOperationException("Contact filtering failed.", ex);
        }
    }
    private static bool Matches(string? value, string query) {
        return !string.IsNullOrWhiteSpace(value) &&
               value.Contains(query, StringComparison.OrdinalIgnoreCase);
    }
 private static bool IsValidEmail(string email) {
    try {
        var clean_email = email.Trim();
        return System.Text.RegularExpressions.Regex.IsMatch(
            clean_email,
            @"^[^@\s]+@[^@\s.]+(?:\.[^@\s.]+)+$");
    }
    catch (Exception) {
        return false;
    }
}
    [RelayCommand]
    private async Task SaveAsync() {
        try {
            if (string.IsNullOrWhiteSpace(Name)) {
                await ShowAlertAsync("Name required", "Enter a name for the contact.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(PhoneDraft)) {
                if (!PhoneDraft.All(char.IsDigit)) {
                    await ShowAlertAsync(
                        "Invalid phone number",
                        "Phone numbers must contain digits only.");
                    return;
                }

                await ShowAlertAsync(
                    "Phone number not added",
                    "Tap Add phone number before saving the contact.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(Email) && !IsValidEmail(Email)) {
                EmailWarning = "Enter a valid email address, such as user@domain.com.";
                await ShowAlertAsync("Invalid email", EmailWarning);
                return;
            }

            if (PhoneNumbers.Count == 0) {
                await ShowAlertAsync(
                    "Phone number required",
                    "Add at least one phone number before saving.");
                return;
            }

            var contact = new PhoneContact {
                Id = SelectedContact?.Id ?? 0,
                Name = Name.Trim(),
                PhoneNumber = null,
                Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim()
            };

            if (SelectedContact == null) {
                contact.Id = _database.AddContact(contact);

                foreach (var phone in PhoneNumbers) {
                    phone.contact_id = contact.Id;
                    _database.AddPhoneNumber(phone);
                }
            }
            else {
                _database.Update(contact);
            }

            LoadContacts();
            Clear();
        }
        catch (Exception ex) {
            await ShowAlertAsync("Error", "Could not save the contact: " + ex.Message);
        }
    }
    [RelayCommand]
    private async Task AddPhoneNumberAsync() {
        try {
            if (string.IsNullOrWhiteSpace(PhoneDraft)) {
                await ShowAlertAsync("Phone number required", "Enter a phone number to add.");
                return;
            }

            if (!PhoneDraft.All(char.IsDigit)) {
                PhoneWarning = "Phone numbers must contain digits only.";
                await ShowAlertAsync("Invalid phone number", PhoneWarning);
                return;
            }

            if (PhoneNumbers.Any(phone => phone.number == PhoneDraft)) {
                await ShowAlertAsync(
                    "Duplicate number",
                    "This phone number is already in the list.");
                return;
            }

            var phone = new contactPhone {
                contact_id = SelectedContact?.Id ?? 0,
                number = PhoneDraft
            };

            if (SelectedContact != null) {
                _database.AddPhoneNumber(phone);
                SelectedContact.phone_numbers.Add(phone);
            }

            PhoneNumbers.Add(phone);
            PhoneDraft = "";
            PhoneWarning = "";
            ApplyFilter();
        }
        catch (Exception ex) {
            await ShowAlertAsync("Error", "Could not add the phone number: " + ex.Message);
        }
    }
    [RelayCommand]
    private async Task RemovePhoneNumberAsync(contactPhone phone) {
        try {
            if (phone.id != 0) {
                _database.DeletePhoneNumber(phone.id);
            }

            PhoneNumbers.Remove(phone);
            SelectedContact?.phone_numbers.Remove(phone);
            ApplyFilter();
        }
        catch (Exception ex) {
            await ShowAlertAsync("Error", "Could not delete the phone number: " + ex.Message);
        }
    }
    [RelayCommand]
    private async Task DeleteAsync() {
        try {
            if (SelectedContact == null) {
                await ShowAlertAsync("Select a contact", "Choose a contact to delete.");
                return;
            }

            _database.Delete(SelectedContact.Id);
            Clear();
            LoadContacts();
        }
        catch (Exception ex) {
            await ShowAlertAsync("Error", "Could not delete the contact: " + ex.Message);
        }
    }
    [RelayCommand]
    private void Clear() {
        try {
            SelectedContact = null;
            Name = "";
            PhoneDraft = "";
            PhoneWarning = "";
            Email = "";
            EmailWarning = "";
            PhoneNumbers.Clear();
        }
        catch (Exception ex) {
            _ = ShowAlertAsync("Error", "Could not clear the form: " + ex.Message);
        }
    }
    private static async Task ShowAlertAsync(string title, string message) {
        try {
            var shell = Shell.Current;
            if (shell != null) {
                await shell.DisplayAlertAsync(title, message, "OK");
            }
        }
        catch (Exception ex) {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}