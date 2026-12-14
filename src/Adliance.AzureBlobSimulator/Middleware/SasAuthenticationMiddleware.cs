using Adliance.AzureBlobSimulator.Services;

namespace Adliance.AzureBlobSimulator.Middleware;

public class SasAuthenticationMiddleware(RequestDelegate next, SasValidatorService validator)
{
    public async Task Invoke(HttpContext context)
    {
        // Validate SAS token if present
        if (context.Request.Query.ContainsKey("sig"))
        {
            // the first segment is the account, save it in HttpContext
            var account = RequestPaths.RemoveAccountSegment(context.Request);
            if (account != null)
            {
                context.Items["account"] = account;
            }

            var result = validator.Validate(context.Request);

            if (!result.IsSuccess)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/xml";

                await context.Response.WriteAsync($"""
                                                   <?xml version="1.0" encoding="utf-8"?>
                                                   <Error>
                                                     <Code>{result.ErrorCode}</Code>
                                                     <Message>{result.ErrorMessage}</Message>
                                                   </Error>
                                                   """);
                return;
            }
        }

        await next(context);
    }
}
