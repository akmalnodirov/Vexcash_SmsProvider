using System.Text.RegularExpressions;
using Vexcash.Domain.Common;

namespace Vexcash.Domain.SmsNotifications;

public sealed class SmsTemplate : BaseEntity
{
    public string Name { get; private set; }
    public string Body { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private SmsTemplate(string name, string body)
    {
        Name = name;
        Body = body;
    }

    public static Result<SmsTemplate> Create(string? name, string? body)
    {
        string trimmedName = (name ?? string.Empty).Trim();
        string templateBody = body ?? string.Empty;

        var validation = Validate(trimmedName, templateBody);
        if (!validation.IsSuccess)
            return Result<SmsTemplate>.Failure(validation.ErrorCode!);

        return Result<SmsTemplate>.Success(new SmsTemplate(trimmedName, templateBody));
    }

    public Result Update(string? name, string? body)
    {
        if (IsDeleted)
            return Result.Failure(ErrorCodes.SmsTemplate.Deleted);

        string trimmedName = (name ?? string.Empty).Trim();
        string templateBody = body ?? string.Empty;

        var validation = Validate(trimmedName, templateBody);
        if (!validation.IsSuccess)
            return validation;

        Name = trimmedName;
        Body = templateBody;
        return Result.Success();
    }

    private static Result Validate(string trimmedName, string body)
    {
        if (trimmedName.Length is 0 or > 100)
            return Result.Failure(ErrorCodes.SmsTemplate.InvalidName);

        if (string.IsNullOrWhiteSpace(body))
            return Result.Failure(ErrorCodes.SmsTemplate.InvalidBody);

        const string supportedPlaceholders = @"\{(?:Name|CreditNumber|Amount|DueDate)\}";
        string remainingText = Regex.Replace(body, supportedPlaceholders, "");

        if (remainingText.Contains('{') || remainingText.Contains('}'))
            return Result.Failure(ErrorCodes.SmsTemplate.InvalidPlaceholder);

        return Result.Success();
    }

    public Result SetActive(bool isActive)
    {
        if (IsDeleted)
            return Result.Failure(ErrorCodes.SmsTemplate.Deleted);

        IsActive = isActive;
        return Result.Success();
    }

    public void SoftDelete(DateTime deletedAt)
    {
        if (IsDeleted)
            return;

        if (deletedAt.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Deletion time must be UTC.", nameof(deletedAt));

        IsDeleted = true;
        IsActive = false;
        DeletedAt = deletedAt;
    }
}
