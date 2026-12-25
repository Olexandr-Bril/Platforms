using Microsoft.AspNetCore.Mvc.Filters;

namespace SplitBill.Api.Filters;

// MVC сам ловить помилку читання форми і віддає 400,
// тому читаємо форму раніше, щоб завеликий запит дійшов до ErrorMiddleware як 413
public class ReadFormAttribute : Attribute, IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        HttpRequest request = context.HttpContext.Request;

        if (request.HasFormContentType)
        {
            try
            {
                await request.ReadFormAsync();
            }
            catch (IOException ex) when (ex is not BadHttpRequestException)
            {
                // форма пошкоджена, на це MVC сам поверне 400
            }
        }

        await next();
    }
}
