using AutoTJ.DTOs.Contacts;
using AutoTJ.Services.Contacts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AutoTJ.Controllers;

[ApiController]
[Route("api/contact")]
public class ContactController : ControllerBase
{
    private readonly IContactService _contactService;

    public ContactController(IContactService contactService)
    {
        _contactService = contactService;
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("contact")]
    public async Task<ActionResult<ContactMessageResponseDto>> Create(
        CreateContactMessageDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)
            || string.IsNullOrWhiteSpace(dto.Email)
            || string.IsNullOrWhiteSpace(dto.Subject)
            || string.IsNullOrWhiteSpace(dto.Text))
        {
            return BadRequest(new { message = "Заполните все обязательные поля обращения." });
        }

        if (!string.IsNullOrEmpty(dto.Website))
        {
            // Honeypot-поле заполнено — это бот. Отвечаем "успехом", ничего не сохраняя
            // и не отправляя, чтобы не подсказывать боту, что его распознали.
            return StatusCode(StatusCodes.Status201Created);
        }

        var result = await _contactService.CreateAsync(dto, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyCollection<ContactMessageResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _contactService.GetAllAsync(cancellationToken));
    }

    [HttpPut("{id:guid}/read")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        var found = await _contactService.MarkAsReadAsync(id, cancellationToken);
        return found ? NoContent() : NotFound();
    }
}
