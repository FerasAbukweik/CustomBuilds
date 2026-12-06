using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Domain.Entities;

public sealed class PartOption
{
    private PartOption() { }

    public PartOption(
        Guid id,
        string name,
        decimal price,
        int stock,
        bool visible,
        string color,
        Image? thumbnail = null)
    {
        Id = id;
        Color = color;
        Update(name, price, stock, visible, thumbnail);
    }

    public Guid PartId { get; private set; }
    public ControllerPart Part { get; private set; } = null!;
    public Guid Id { get; private set; }
    public int Position { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public bool Visible { get; private set; }
    public string Color { get; private set; } = null!;
    public Guid? ThumbnailImageId { get; private set; }
    public Image? ThumbnailImage { get; private set; }
    public Guid? FrontImageId { get; private set; }
    public Image? FrontImage { get; private set; }
    public Guid? RearImageId { get; private set; }
    public Image? RearImage { get; private set; }

    public void SetLayerImages(Image? front, Image? rear)
    {
        FrontImage = front;
        FrontImageId = front?.Id;
        RearImage = rear;
        RearImageId = rear?.Id;
    }

    public void SetThumbnailImage(Image? image)
    {
        ThumbnailImageId = image?.Id;
        ThumbnailImage = image;
    }

    internal void Attach(
        ControllerPart part,
        int position)
    {
        Part = part;
        PartId = part.Id;
        Position = position;
    }

    internal void Update(
        string name,
        decimal price,
        int stock,
        bool visible,
        Image? thumbnail)
    {
        Name = name.Trim();
        Price = price;
        Stock = stock;
        Visible = visible;
        SetThumbnailImage(thumbnail);
    }

    internal void Reserve(int quantity)
    {
        if (!Visible || Stock < quantity)
            throw new DomainConflictException("A selected controller option is unavailable.");

        Stock -= quantity;
    }
}
