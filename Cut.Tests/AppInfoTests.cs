using System.Text.RegularExpressions;
using Cut.Data;
using Xunit;

namespace Cut.Tests
{
    public class AppInfoTests
    {
        [Fact]
        public void Version_IsNotEmptyAndLooksLikeSemVer()
        {
            Assert.False(string.IsNullOrWhiteSpace(AppInfo.Version));
            Assert.Matches(new Regex(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$"), AppInfo.Version);
        }
    }
}
