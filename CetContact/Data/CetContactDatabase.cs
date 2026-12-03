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
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Veritabanı oluşturulamadı.", ex);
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
                "Kişiler getirilemedi.", ex);
        }
    }

    public void AddContact(PhoneContact contact) {
        try {
            db.Insert(contact);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Kişi kaydedilemedi.", ex);
        }
    }

    public void AddPhoneNumber(contactPhone phone) {
        try {
            db.Insert(phone);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Telefon numarası kaydedilemedi.", ex);
        }
    }

    public List<contactPhone> GetPhoneNumbers(int contact_id) {
        try {
            return db.Table<contactPhone>()
                .Where(phone => phone.contact_id == contact_id)
                .ToList();
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Telefon numaraları getirilemedi.", ex);
        }
    }
    public void DeletePhoneNumber(int phone_id) {
        try {
            db.Delete<contactPhone>(phone_id);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Telefon numarası silinemedi.", ex);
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
            "Kişinin telefon numaraları silinemedi.", ex);
    }
}
    public void Update(PhoneContact contact) {
        try {
            db.Update(contact);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Kişi güncellenemedi.", ex);
        }
    }

    public void Delete(int id) {
        try {
            DeletePhoneNumbers(id);
            db.Delete<PhoneContact>(id);
        }
        catch (Exception ex) {
            throw new InvalidOperationException(
                "Kişi silinemedi.", ex);
        }
    }
}