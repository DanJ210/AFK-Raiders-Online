using System.Globalization;

namespace AFKRaiders.Server.Tests;

internal sealed class FingerprintCulture : IDisposable
{
    private readonly CultureInfo previous = CultureInfo.CurrentCulture;

    public FingerprintCulture() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

    public void Dispose() => CultureInfo.CurrentCulture = previous;
}

public sealed class FingerprintCultureTests
{
    [Theory]
    [InlineData("")]
    [InlineData("fr-FR")]
    public void BaselineCultureIsScopedAndRestored(string hostCulture)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(hostCulture);
            using (new FingerprintCulture())
                Assert.Equal("en-US", CultureInfo.CurrentCulture.Name);
            Assert.Equal(hostCulture, CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
