using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Umbraco.Community.DocumentHub.Tests.TestDoubles;

internal sealed class FakeHostEnvironment(string contentRootPath) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Development";

    public string ApplicationName { get; set; } = "Tests";

    public string ContentRootPath { get; set; } = contentRootPath;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
