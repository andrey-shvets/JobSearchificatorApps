using RestEase;
using ServicesTestFramework.WebAppTools.Exceptions;

namespace JobReviewer.Api.Tests.Infrastructure;

public static class TestSessionHooks
{
    [Before(TestSession)]
    public static void SessionSetup()
    {
        ExceptionInterceptor.InitializeExceptionCapture();
        TestDatabase.ResetFolder();
    }

    [AfterEvery(Test)]
    public static void PrintApiExceptionContent()
    {
        if (ExceptionInterceptor.LastCapturedException is ApiException apiException && !string.IsNullOrWhiteSpace(apiException.Content))
            Console.WriteLine($"ApiException content: {apiException.Content}");
    }
}
