using Cut.Data;
using Cut.Data.Sheets;
using Xunit;

namespace Cut.Tests
{
    public class SheetLayoutTests
    {
        private sealed class PlacedRect
        {
            public SheetCut Cut { get; set; }
            public int X { get; set; }
            public int Y { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
        }

        private static List<PlacedRect> Collect(SheetContainer sheet, int x0 = 0, int y0 = 0)
        {
            var result = new List<PlacedRect>();
            CollectInto(sheet, x0, y0, result);
            return result;
        }

        private static void CollectInto(SheetContainer sheet, int x0, int y0, List<PlacedRect> result)
        {
            int y = y0;
            foreach (var row in sheet.Rows)
            {
                int x = x0;
                foreach (var container in row.Containers)
                {
                    if (container is CutContainer cut)
                    {
                        result.Add(new PlacedRect
                        {
                            Cut = cut.Cut,
                            X = x,
                            Y = y,
                            Width = cut.Size.Width,
                            Height = cut.Size.Height
                        });
                    }
                    else if (container is SheetContainer sub)
                    {
                        CollectInto(sub, x, y, result);
                    }
                    x += container.Size.Width + sheet.BladeWidth;
                }
                y += row.Size.Height + sheet.BladeWidth;
            }
        }

        private static void AssertLayoutInvariants(IList<SheetCut> allCuts, IList<SheetContainer> sheets, Size sheetSize, Settings cfg, bool allowRotation)
        {
            var invalid = CutWorker.InvalidCuts(allCuts, sheetSize, allowRotation).ToList();
            var valid = allCuts.Where(c => !invalid.Contains(c)).ToList();

            var placed = new List<PlacedRect>();
            foreach (var sheet in sheets)
            {
                var rects = Collect(sheet);
                foreach (var r in rects)
                {
                    Assert.True(r.X >= 0 && r.Y >= 0, "negative position");
                    Assert.True(r.X + r.Width <= sheetSize.Width, $"cut exceeds width: {r.X}+{r.Width}>{sheetSize.Width}");
                    Assert.True(r.Y + r.Height <= sheetSize.Height, $"cut exceeds height: {r.Y}+{r.Height}>{sheetSize.Height}");
                }

                // Детали на одном листе не пересекаются и между соседними деталями соблюдён пропил.
                for (int i = 0; i < rects.Count; i++)
                {
                    for (int j = i + 1; j < rects.Count; j++)
                    {
                        var a = rects[i];
                        var b = rects[j];

                        bool overlapX = a.X < b.X + b.Width && b.X < a.X + a.Width;
                        bool overlapY = a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
                        Assert.False(overlapX && overlapY, $"overlap between {a.Cut} and {b.Cut}");

                        if (cfg.BladeWidth > 0)
                        {
                            // Если проекции пересекаются по Y, между прямоугольниками должен быть пропил по X.
                            if (a.Y < b.Y + b.Height && b.Y < a.Y + a.Height)
                            {
                                int gap = a.X + a.Width <= b.X ? b.X - (a.X + a.Width) : a.X - (b.X + b.Width);
                                Assert.True(gap >= cfg.BladeWidth, $"horizontal kerf violated: gap {gap} between {a.Cut} and {b.Cut}");
                            }
                            // Если проекции пересекаются по X — пропил по Y.
                            if (a.X < b.X + b.Width && b.X < a.X + a.Width)
                            {
                                int gap = a.Y + a.Height <= b.Y ? b.Y - (a.Y + a.Height) : a.Y - (b.Y + b.Height);
                                Assert.True(gap >= cfg.BladeWidth, $"vertical kerf violated: gap {gap} between {a.Cut} and {b.Cut}");
                            }
                        }
                    }
                }

                placed.AddRange(rects);
            }

            // Каждая допустимая деталь размещена ровно один раз, недопустимые не размещены.
            foreach (var cut in valid)
            {
                Assert.Equal(1, placed.Count(p => ReferenceEquals(p.Cut, cut)));
            }
            Assert.DoesNotContain(placed, p => invalid.Contains(p.Cut));
        }

        [Fact]
        public void InvalidCuts_RotationAllowed_AcceptsPartThatFitsInAtLeastOneOrientation()
        {
            var sheet = new Size(1250, 2500);
            var normal = new SheetCut("normal", 1000, 2000);
            var rotatedOnly = new SheetCut("rotated", 2000, 1000);
            var tooBig = new SheetCut("big", 3000, 3000);
            var cuts = new[] { normal, rotatedOnly, tooBig };

            var invalidWithRotation = CutWorker.InvalidCuts(cuts, sheet, true).ToList();
            Assert.Equal(new[] { tooBig }, invalidWithRotation);

            var invalidWithoutRotation = CutWorker.InvalidCuts(cuts, sheet, false).ToList();
            Assert.DoesNotContain(normal, invalidWithoutRotation);
            Assert.Contains(rotatedOnly, invalidWithoutRotation);
            Assert.Contains(tooBig, invalidWithoutRotation);
            Assert.Equal(new[] { rotatedOnly, tooBig }, invalidWithoutRotation);
        }

        [Fact]
        public void PrepareSheets_WithOversizedCuts_DoesNotLoopForever_AndPlacesValidCuts()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 20 };
            var sheetSize = new Size(1000, 2000);
            var cuts = new List<SheetCut>
            {
                new SheetCut("ok1", 500, 400),
                new SheetCut("huge", 5000, 5000),
                new SheetCut("ok2", 300, 200),
            };

            var sheets = CutWorker.PrepareSheets(cuts, sheetSize, cfg, false);

            Assert.NotEmpty(sheets);
            AssertLayoutInvariants(cuts, sheets, sheetSize, cfg, false);
            var huge = cuts.Single(c => c.Name == "huge");
            Assert.DoesNotContain(sheets.SelectMany(s => Collect(s)), r => ReferenceEquals(r.Cut, huge));
        }

        [Fact]
        public void PrepareSheets_Rotation_DoesNotMutateOriginalCuts()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 20 };
            var sheetSize = new Size(1000, 2000);
            var cut = new SheetCut("rot", 1500, 400);
            var cuts = new List<SheetCut> { cut };

            var sheets = CutWorker.PrepareSheets(cuts, sheetSize, cfg, true);

            Assert.Single(sheets);
            Assert.Equal(1500, cut.Width);
            Assert.Equal(400, cut.Height);
            var rect = Assert.Single(Collect(sheets[0]));
            Assert.Equal(400, rect.Width);
            Assert.Equal(1500, rect.Height);
        }

        [Fact]
        public void PrepareSheets_AccountsForBladeWidthBetweenCutsInRow()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 20 };
            var sheetSize = new Size(1000, 1000);
            var cuts = new List<SheetCut>
            {
                new SheetCut("a", 500, 500),
                new SheetCut("b", 500, 500),
            };

            var sheets = CutWorker.PrepareSheets(cuts, sheetSize, cfg, false);

            // 500 + 3 + 500 = 1003 > 1000: в один ряд/лист по ширине не помещаются.
            Assert.Equal(2, sheets.Count);
            Assert.All(sheets, s => Assert.Single(Collect(s)));
            AssertLayoutInvariants(cuts, sheets, sheetSize, cfg, false);
        }

        [Fact]
        public void PrepareSheets_FillsLeftoverStripWithSubsheet_AndKeepsInvariants()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 20 };
            var sheetSize = new Size(1000, 1000);
            var cuts = new List<SheetCut>
            {
                new SheetCut("wide", 600, 400),
                new SheetCut("small1", 300, 200),
                new SheetCut("small2", 300, 200),
                new SheetCut("tall", 400, 700),
            };

            var sheets = CutWorker.PrepareSheets(cuts, sheetSize, cfg, false);

            Assert.NotEmpty(sheets);
            AssertLayoutInvariants(cuts, sheets, sheetSize, cfg, false);
        }

        [Fact]
        public void PrepareSheets_RandomSets_SatisfyLayoutInvariants()
        {
            var rng = new Random(12345);
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 20 };
            var sheetSize = new Size(1220, 2440);

            for (int iteration = 0; iteration < 30; iteration++)
            {
                var cuts = new List<SheetCut>();
                int count = rng.Next(3, 25);
                for (int i = 0; i < count; i++)
                {
                    int w = rng.Next(80, 1300);
                    int h = rng.Next(80, 2600);
                    cuts.Add(new SheetCut($"d{i}", w, h));
                }

                bool allowRotation = iteration % 2 == 0;
                var sheets = CutWorker.PrepareSheets(cuts, sheetSize, cfg, allowRotation);
                AssertLayoutInvariants(cuts, sheets, sheetSize, cfg, allowRotation);
            }
        }
    }
}
