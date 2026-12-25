using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SplitBill.Api.Filters;
using SplitBill.Business.Dtos;
using SplitBill.Business.Exceptions;
using SplitBill.Business.Interfaces;

namespace SplitBill.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/expenses/{id:int}/receipt")]
public class ReceiptsController : BaseController
{
    private const long MaxRequestSize = 6 * 1024 * 1024;

    private readonly IReceiptService _receiptService;

    public ReceiptsController(IReceiptService receiptService)
    {
        _receiptService = receiptService;
    }

    [HttpPut]
    [ReadForm]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<ActionResult<ReceiptDto>> Upload(int id, IFormFile? file)
    {
        if (file == null)
        {
            throw new BadRequestException("File is required.");
        }

        await using Stream content = file.OpenReadStream();
        return Ok(await _receiptService.UploadAsync(CurrentUserId, id, content, file.FileName));
    }

    [HttpGet]
    public async Task<ActionResult<ReceiptDto>> Get(int id)
    {
        return Ok(await _receiptService.GetAsync(CurrentUserId, id));
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(int id)
    {
        await _receiptService.DeleteAsync(CurrentUserId, id);
        return NoContent();
    }
}
