using System.ComponentModel.DataAnnotations;
using AutoTJ.DTOs.Messages;
using AutoTJ.Entities;

namespace AutoTJ.Tests;

public class SendMessageDtoValidationTests
{
    private static IList<ValidationResult> Validate(SendMessageDto dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }

    private static SendMessageDto CreateDto(int attachmentCount) => new()
    {
        CarId = Guid.NewGuid(),
        ReceiverId = Guid.NewGuid(),
        Type = MessageType.Image,
        AttachmentUrls = Enumerable.Range(0, attachmentCount)
            .Select(_ => $"/uploads/messages/images/{Guid.NewGuid()}.jpg")
            .ToList()
    };

    [Fact]
    public void AttachmentUrls_AllowsExactlyFiveAttachments()
    {
        var results = Validate(CreateDto(5));

        Assert.DoesNotContain(results, r => r.MemberNames.Contains(nameof(SendMessageDto.AttachmentUrls)));
    }

    [Fact]
    public void AttachmentUrls_RejectsMoreThanFiveAttachments()
    {
        var results = Validate(CreateDto(6));

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(SendMessageDto.AttachmentUrls)));
    }
}
