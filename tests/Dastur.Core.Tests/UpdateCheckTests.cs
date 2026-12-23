using Dastur.Core.Updates;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// Whether a newer Dastur exists. The rules that matter are the quiet ones: a file that cannot be read, a version that
/// is not a version, and a version that is the same or older must all say nothing at all - a program that nags about an
/// update it cannot describe is worse than one that stays quiet.
/// </summary>
public class UpdateCheckTests
{
    [Theory]
    [InlineData("{\"version\":\"0.2.0\",\"download\":\"https://example.test/dastur\"}", "0.2.0", "https://example.test/dastur")]
    [InlineData("{ \"version\" : \" 1.0.0 \" , \"download\" : \"x\" }", "1.0.0", "x")]
    public void A_release_file_is_read(string json, string version, string download)
    {
        var release = UpdateCheck.Parse(json);

        Assert.NotNull(release);
        Assert.Equal(version, release!.Version);
        Assert.Equal(download, release.Download);
    }

    [Theory]
    // Not a release file at all, and each for its own reason: no version, not an object, not JSON, nothing.
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"download\":\"x\"}")]
    [InlineData("{\"version\":null}")]
    public void Anything_that_is_not_a_release_file_reads_as_nothing(string? json)
    {
        Assert.Null(UpdateCheck.Parse(json));
    }

    [Theory]
    [InlineData("0.2.0", "0.1.0", true)]
    [InlineData("0.1.1", "0.1.0", true)]
    [InlineData("1.0.0", "0.99.99", true)]
    [InlineData("0.1.0", "0.1.0", false)]
    [InlineData("0.1.0", "0.2.0", false)]
    [InlineData("0.2.0", "0.10.0", false)]
    // A suffix is read as far as the numbers: a person deciding whether to update cares about the numbers.
    [InlineData("0.2.0-beta", "0.1.0", true)]
    [InlineData("v0.2.0", "0.1.0", true)]
    // A version either side cannot parse is never "newer": a typo in a file must not make the window say an update
    // exists, and a build with no version must not be told it is out of date by every file.
    [InlineData("next", "0.1.0", false)]
    [InlineData("0.2.0", "whatever", false)]
    [InlineData("", "0.1.0", false)]
    [InlineData(null, "0.1.0", false)]
    public void Newer_means_newer_and_nothing_else(string? latest, string? current, bool expected)
    {
        Assert.Equal(expected, UpdateCheck.IsNewer(latest, current));
    }

    [Fact]
    public void The_release_file_is_a_plain_file_in_the_repository()
    {
        // No token, no API, no rate limit: the address has to be one a person could paste into a browser and read.
        Assert.StartsWith("https://raw.githubusercontent.com/", UpdateCheck.DefaultUrl);
        Assert.EndsWith("latest.json", UpdateCheck.DefaultUrl);
    }
}
