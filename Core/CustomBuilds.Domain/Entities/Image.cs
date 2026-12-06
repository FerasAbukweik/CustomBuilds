using System.Text.Json.Serialization;

namespace CustomBuilds.Domain.Entities;

public sealed class Image
{
    private Image() { }

    public Image(string publicId, string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(publicId);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        PublicId = publicId;
        Url = url;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    [JsonIgnore]
    public string PublicId { get; private set; } = null!;
    public string Url { get; private set; } = null!;
}
