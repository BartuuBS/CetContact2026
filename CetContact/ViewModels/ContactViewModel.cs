using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CetContact.Data;
using CetContact.Models;

namespace CetContact.ViewModels;

public partial class ContactViewModel : ObservableObject
{
    private readonly CetContactDatabase _database;

    public ContactViewModel(CetContactDatabase database) {
        _database = database;
        LoadContacts();
    }

    public ObservableCollection<PhoneContact> Contacts { get; } = [];
    public ObservableCollection<contactPhone> PhoneNumbers { get; } = [];

    [ObservableProperty]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial string Phone { get; set; } = "";

    [ObservableProperty]
    public partial string PhoneDraft { get; set; } = "";

    [ObservableProperty]
    public partial string Email { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    [NotifyPropertyChangedFor(nameof(HasSelectedContact))]
    public partial PhoneContact? SelectedContact { get; set; }

    public string SaveButtonText => SelectedContact == null ? "Add" : "Update";
    public bool HasSelectedContact => SelectedContact != null;

    partial void OnSelectedContactChanged(PhoneContact? value) {
        try {
            Name = value?.Name ?? "";
            Phone = value?.PhoneNumber ?? "";
            Email = value?.Email ?? "";

            PhoneDraft = "";
            PhoneNumbers.Clear();

            if (value != null) {
                foreach (var phone in _database.GetPhoneNumbers(value.Id)) {
                    PhoneNumbers.Add(phone);
                }
            }
        }
        catch (Exception ex) {
            _ = Shell.Current.DisplayAlert(
                "Error",
                "Could not load phone numbers: " + ex.Message,
                "OK");
        }
    }

private void LoadContacts() {
    try {
        Contacts.Clear();

        foreach (var contact in _database.GetAll()) {
            contact.phone_numbers.Clear();

            foreach (var phone in _database.GetPhoneNumbers(contact.Id)) {
                contact.phone_numbers.Add(phone);
            }

            Contacts.Add(contact);
        }
    }
    catch (Exception ex) {
        _ = Shell.Current.DisplayAlert(
            "Error",
            "Could not load contacts and phone numbers: " + ex.Message,
            "OK");
    }
}

    [RelayCommand]
    private async Task SaveAsync() {
        try {
            if (string.IsNullOrWhiteSpace(Name)) {
                await Shell.Current.DisplayAlert(
                    "Name required",
                    "Enter a name for the contact.",
                    "OK");
                return;
            }

            if (SelectedContact == null) {
                _database.AddContact(new PhoneContact {
                    Name = Name,
                    PhoneNumber = Phone,
                    Email = Email
                });
            }
            else {
                _database.Update(new PhoneContact {
                    Id = SelectedContact.Id,
                    Name = Name,
                    PhoneNumber = Phone,
                    Email = Email
                });
            }

            LoadContacts();
            Clear();
        }
        catch (Exception ex) {
            await Shell.Current.DisplayAlert(
                "Error",
                "Could not save the contact: " + ex.Message,
                "OK");
        }
    }

    [RelayCommand]
    private async Task AddPhoneNumberAsync() {
        try {
            if (SelectedContact == null) {
                await Shell.Current.DisplayAlert(
                    "Select a contact",
                    "Save the contact first, then select it from the list.",
                    "OK");
                return;
            }

            if (string.IsNullOrWhiteSpace(PhoneDraft)) {
                await Shell.Current.DisplayAlert(
                    "Phone number required",
                    "Enter a phone number to add.",
                    "OK");
                return;
            }

            if (!PhoneDraft.All(char.IsDigit)) {
                await Shell.Current.DisplayAlert(
                    "Invalid phone number",
                    "Phone numbers must contain digits only.",
                    "OK");
                return;
            }

            if (PhoneNumbers.Any(phone => phone.number == PhoneDraft)) {
                await Shell.Current.DisplayAlert(
                    "Duplicate number",
                    "This phone number is already saved for this contact.",
                    "OK");
                return;
            }

            var phone = new contactPhone {
                contact_id = SelectedContact.Id,
                number = PhoneDraft
            };

            _database.AddPhoneNumber(phone);
            SelectedContact.phone_numbers.Add(phone);
            PhoneNumbers.Add(phone);
            PhoneDraft = "";
        }
        catch (Exception ex) {
            await Shell.Current.DisplayAlert(
                "Error",
                "Could not add the phone number: " + ex.Message,
                "OK");
        }
    }

    [RelayCommand]
    private async Task RemovePhoneNumberAsync(contactPhone phone) {
        try {
            _database.DeletePhoneNumber(phone.id);
            SelectedContact?.phone_numbers.Remove(phone);
            PhoneNumbers.Remove(phone);
        }
        catch (Exception ex) {
            await Shell.Current.DisplayAlert(
                "Error",
                "Could not delete the phone number: " + ex.Message,
                "OK");
        }
    }

    [RelayCommand]
    private async Task DeleteAsync() {
        try {
            if (SelectedContact == null) {
                await Shell.Current.DisplayAlert(
                    "Select a contact",
                    "Choose a contact to delete.",
                    "OK");
                return;
            }

            _database.Delete(SelectedContact.Id);
            LoadContacts();
            Clear();
        }
        catch (Exception ex) {
            await Shell.Current.DisplayAlert(
                "Error",
                "Could not delete the contact: " + ex.Message,
                "OK");
        }
    }

    [RelayCommand]
    private void Clear() {
        try {
            SelectedContact = null;
            Name = "";
            Phone = "";
            PhoneDraft = "";
            Email = "";
            PhoneNumbers.Clear();
        }
        catch (Exception ex) {
            _ = Shell.Current.DisplayAlert(
                "Error",
                "Could not clear the form: " + ex.Message,
                "OK");
        }
    }
}