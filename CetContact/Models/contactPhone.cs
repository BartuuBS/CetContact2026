using SQLite;

namespace CetContact.Models;

[Table("contactPhone")]
public class contactPhone
{
    [PrimaryKey, AutoIncrement]
    public int id { get; set; }

    [Indexed]
    public int contact_id { get; set; }

    [MaxLength(30)]
    public string? number { get; set; }
}