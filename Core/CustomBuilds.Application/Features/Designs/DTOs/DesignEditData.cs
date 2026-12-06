using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Designs.DTOs;

public sealed record DesignEditData(ControllerDesign Design, SelectedDesign? Selected);
