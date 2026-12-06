namespace CustomBuilds.Application.DTOs;

public record LazyResponseDTO<T>(
    int TotalCount,
    T[] Data);
