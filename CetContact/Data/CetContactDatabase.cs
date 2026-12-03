using CetContact.Models;
using SQLite;

namespace CetContact.Data;

public class CetContactDatabase
{
    private SQLiteConnection db = null!;

    private void CreateDatabase() {
        try {
            var path = Path.Combine(FileSystem.AppDataDirectory, "contacts.db3");

            db = new SQLiteConnection(path);
            db.CreateTable<PhoneContact>();
            db.CreateTable<contactPhone>();

            var contacts = db.Table<PhoneContact>().ToList();

            foreach (var contact in contacts) {
                if (string.IsNullOrWhiteSpace(contact.PhoneNumber)) {
                    continue;
                }

                var phone_exists = db.Table<contactPhone>().Any(phone =>
                    phone.contact_id == contact.Id &&
                    phone.number == contact.PhoneNumber);

                if (!phone_exists) {
                    db.Insert(new contactPhone {
                        contact_id = contact.Id,
                        number = contact.PhoneNumber
                    });
                }

                contact.PhoneNumber = null;
                db.Update(contact);
            }
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "The contacts database could not be initialized.", ex);
        }
    }

    public CetContactDatabase() {
        CreateDatabase();
    }

    public List<PhoneContact> GetAll() {
        try {
            return db.Table<PhoneContact>()
                .OrderBy(person => person.Name)
                .ToList();
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Contacts could not be loaded.", ex);
        }
    }

    public int AddContact(PhoneContact contact) {
        try {
            db.Insert(contact);
            return contact.Id;
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "The contact could not be saved.", ex);
        }
    }

    public void AddPhoneNumber(contactPhone phone) {
        try {
            db.Insert(phone);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "The phone number could not be saved.", ex);
        }
    }

    public List<contactPhone> GetPhoneNumbers(int contact_id) {
        try {
            return db.Table<contactPhone>()
                .Where(phone => phone.contact_id == contact_id)
                .OrderBy(phone => phone.id)
                .ToList();
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Phone numbers could not be loaded.", ex);
        }
    }

    public void DeletePhoneNumber(int phone_id) {
        try {
            db.Delete<contactPhone>(phone_id);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "The phone number could not be deleted.", ex);
        }
    }

    public void DeletePhoneNumbers(int contact_id) {
        try {
            var phone_list = db.Table<contactPhone>()
                .Where(phone => phone.contact_id == contact_id)
                .ToList();

            foreach (var phone in phone_list) {
                db.Delete(phone);
            }
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "The contact's phone numbers could not be deleted.", ex);
        }
    }

    public void Update(PhoneContact contact) {
        try {
            db.Update(contact);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "The contact could not be updated.", ex);
        }
    }

    public void Delete(int id) {
        try {
            DeletePhoneNumbers(id);
            db.Delete<PhoneContact>(id);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "The contact could not be deleted.", ex);
        }
    }
}