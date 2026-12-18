using Bk.Termdat.Common.Utilities;
using NUnit.Framework;

namespace Bk.Termdat.Common.Tests.Utilities;

[TestFixture]
[SetCulture("en-US")]
internal sealed class SizeExtensionTests
{
    [TestCase(0L, SizeExtension.SizeUnits.Byte, "0.00 Byte")]
    [TestCase(512L, SizeExtension.SizeUnits.Byte, "512.00 Byte")]
    [TestCase(1024L, SizeExtension.SizeUnits.KB, "1.00 KB")]
    [TestCase(1536L, SizeExtension.SizeUnits.KB, "1.50 KB")]
    [TestCase(1048576L, SizeExtension.SizeUnits.MB, "1.00 MB")]
    [TestCase(1073741824L, SizeExtension.SizeUnits.GB, "1.00 GB")]
    public void ToSize_WithUnit_FormatsValueInRequestedUnit(long bytes, SizeExtension.SizeUnits unit, string expected)
    {
        var formatted = bytes.ToSize(unit);

        Assert.That(formatted, Is.EqualTo(expected));
    }
}
