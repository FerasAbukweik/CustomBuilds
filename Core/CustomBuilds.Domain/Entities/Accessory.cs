using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Domain.Entities;

public sealed class Accessory
{
    private Accessory() { }

    public Accessory(
        Guid id,
        ControllerType controllerType,
        string name,
        AccessoryCategory category,
        decimal price,
        Image? image,
        string? description,
        string? contents = null)
    {
        Id = id;
        Contents = contents;
        Update(controllerType, name, category, price, image, description);
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public Guid CategoryId { get; private set; }
    public AccessoryCategory Category { get; private set; } = null!;
    public decimal Price { get; private set; }
    public Guid? ProductImageId { get; private set; }
    public Image? ProductImage { get; private set; }
    public ControllerType ControllerType { get; private set; }
    public string? Description { get; private set; }
    public string? Contents { get; private set; }
    public bool Enabled { get; private set; } = true;
    public Guid Version { get; private set; }

    public void Update(
        ControllerType controllerType,
        string name,
        AccessoryCategory category,
        decimal price,
        Image? image,
        string? description)
    {
        if (price < 0 || decimal.Round(price, 2) != price)
            throw new BusinessRuleException("The price must be non-negative and have at most two decimal places.");

        ControllerType = controllerType;
        ProductImage = image;
        ProductImageId = image?.Id;

        Name = name.Trim();
        Category = category;
        CategoryId = category.Id;
        Price = price;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Version = Guid.NewGuid();
    }

    public void SetAvailability(bool enabled)
    {
        Enabled = enabled;
        Version = Guid.NewGuid();
    }
}
