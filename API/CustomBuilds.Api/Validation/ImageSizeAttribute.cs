using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class ImageSizeAttribute : ValidationAttribute
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const long MaxRequestBytes = 5_300_000;

    public override bool IsValid(object? value)
    {
        return value is null || value is IFormFile { Length: > 0 and <= MaxBytes } image
            && image.ContentType is "image/webp" or "image/jpeg" or "image/png";
    }

    public override string FormatErrorMessage(string name)
    {
        return "Choose a non-empty WebP, JPEG or PNG image of up to 5 MB.";
    }
}
