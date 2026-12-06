namespace CustomBuilds.Domain.Entities;

public sealed class ControllerDesign
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid ControllerId { get; init; }
    public Controller Controller { get; init; } = null!;
    public required string Name { get; set; }
    public required string Description { get; set; }
    public List<PartOption> PartOptions { get; private set; } = [];
    public int Position { get; init; }
    public bool Published { get; set; } = true;
    public bool IsCartBuild { get; private set; }
    public Guid Version { get; set; } = Guid.NewGuid();

    public static ControllerDesign CreateCartBuild(Controller controller, IEnumerable<PartOption> options)
    {
        var design = new ControllerDesign
        {
            ControllerId = controller.Id,
            Controller = controller,
            Name = controller.Type.DisplayName(),
            Description = "",
            Published = false,
            IsCartBuild = true
        };
        design.SelectOptions(options);
        return design;
    }

    public void SelectOptions(IEnumerable<PartOption> options)
    {
        PartOptions = options.ToList();
    }
}
