using System.Text;
using Cut.Data;
using Xunit;

namespace Cut.Tests
{
    public class CsvTests
    {
        private static MemoryStream ToStream(string text, bool withBom = false)
        {
            string content = withBom ? "\uFEFF" + text : text;
            return new MemoryStream(Encoding.UTF8.GetBytes(content));
        }

        [Fact]
        public void SheetCut_LoadCuts_SupportsQuotedHeadersBomBlankLinesAndCommasInNames()
        {
            string csv = "\r\n\"Width\",\"Length\",\"Name\",\"Qty\"\r\n\r\n800,600,\"Боковая, стенка\",2\r\n400,300,Полка,1\r\n";
            using var stream = ToStream(csv, withBom: true);

            var cuts = SheetCut.LoadCuts(stream);

            Assert.Equal(3, cuts.Count);
            Assert.Equal(2, cuts.Count(c => c.Name == "Боковая, стенка"));
            Assert.Contains(cuts, c => c.Name == "Полка" && c.Width == 400 && c.Height == 300);
        }

        [Fact]
        public void SheetCut_LoadCuts_SupportsSemicolonDelimiter()
        {
            string csv = "Width;Length;Name;Qty\n800;600;Деталь;2\n";
            using var stream = ToStream(csv);

            var cuts = SheetCut.LoadCuts(stream);

            Assert.Equal(2, cuts.Count);
            Assert.All(cuts, c => { Assert.Equal(800, c.Width); Assert.Equal(600, c.Height); });
        }

        [Fact]
        public void SheetCut_LoadCuts_ReportsLineErrors()
        {
            string csv = "Width,Length,Name,Qty\n800,600,Ok,1\nabc,600,Bad,1\n400,-5,Bad2,1\n";
            using var stream = ToStream(csv);

            var ex = Assert.Throws<CsvDataException>(() => SheetCut.LoadCuts(stream));

            Assert.Contains("Строка 3", ex.GetUserMessage());
            Assert.Contains("Строка 4", ex.GetUserMessage());
        }

        [Fact]
        public void SheetCut_LoadCuts_EmptyStreamReturnsEmptyList()
        {
            using var stream = new MemoryStream();

            var cuts = SheetCut.LoadCuts(stream);

            Assert.Empty(cuts);
        }

        [Fact]
        public void SheetCut_ParameterlessConstructor_DoesNotThrow()
        {
            var cut = new SheetCut();

            Assert.NotNull(cut.Size);
            Assert.Equal("", cut.Name);
        }

        [Fact]
        public void PlankUtils_LoadCuts_ParsesQuotedCsv()
        {
            string csv = "\"Width\",\"Height\",\"Name\",\"Length\",\"Qty\"\r\n\"50\",\"150\",\"Стойка\",\"2400\",\"3\"\r\n";
            using var stream = ToStream(csv);

            var cuts = PlankUtils.LoadCuts(stream).ToList();

            Assert.Equal(3, cuts.Count);
            Assert.All(cuts, c =>
            {
                Assert.Equal(50, c.PlankSize.Width);
                Assert.Equal(150, c.PlankSize.Height);
                Assert.Equal(2400, c.Length);
                Assert.Equal("Стойка", c.Name);
            });
        }

        [Fact]
        public void PlankUtils_LoadCuts_ReportsInvalidNumbers()
        {
            string csv = "Width,Height,Name,Length,Qty\n50,150,Стойка,2400,2\n50,150,Плохая,abc,1\n";
            using var stream = ToStream(csv);

            var ex = Assert.Throws<CsvDataException>(() => PlankUtils.LoadCuts(stream));

            Assert.Contains("Строка 3", ex.GetUserMessage());
        }
    }
}
