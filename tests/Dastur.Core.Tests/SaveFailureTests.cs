using System.IO;
using Dastur.Core.Library;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The sentence a person reads when a save is refused. It may only say what the app can tell apart: the four codes are
/// the four situations Windows names, and everything else is the one that claims nothing.
/// </summary>
public class SaveFailureTests
{
    [Fact]
    public void Permission_is_named_as_permission()
    {
        Assert.Equal(SaveFailure.Denied, SaveFailure.Code(new UnauthorizedAccessException("Access to the path is denied.")));
    }

    [Theory]
    [InlineData(32)]  // ERROR_SHARING_VIOLATION: the file is open somewhere else
    [InlineData(33)]  // ERROR_LOCK_VIOLATION
    public void A_file_in_another_program_is_named_as_that(int error)
    {
        var ex = new IOException("The process cannot access the file because it is being used by another process.",
            unchecked((int)(0x80070000 | (uint)error)));
        Assert.Equal(SaveFailure.InUse, SaveFailure.Code(ex));
    }

    [Theory]
    [InlineData(39)]
    [InlineData(112)]
    public void A_full_disk_is_named_as_a_full_disk(int error)
    {
        var ex = new IOException("There is not enough space on the disk.", unchecked((int)(0x80070000 | (uint)error)));
        Assert.Equal(SaveFailure.Full, SaveFailure.Code(ex));
    }

    [Fact]
    public void An_io_failure_with_no_known_reason_claims_nothing()
    {
        var ex = new IOException("The device is not ready.", unchecked((int)0x80070015));
        Assert.Equal(SaveFailure.Unknown, SaveFailure.Code(ex));
    }

    [Fact]
    public void Anything_else_claims_nothing()
    {
        Assert.Equal(SaveFailure.Unknown, SaveFailure.Code(new InvalidOperationException("no")));
    }
}
