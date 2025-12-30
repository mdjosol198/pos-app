namespace PosApp.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty; // e.g. pcs, box, kg
    public decimal Price { get; set; }
    public int Stock { get; set; }
}


