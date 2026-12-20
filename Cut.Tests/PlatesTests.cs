using Cut.Data;
using Xunit;

namespace Cut.Tests
{
    public class PlatesTests
    {
        private static Cut.Data.Cut MakeCut(int w, int h, int length, string name = "p")
        {
            return new Cut.Data.Cut
            {
                Name = name,
                Length = length,
                PlankSize = new Size(w, h)
            };
        }

        [Fact]
        public void EmptyPlank_HasZeroUsedAndFullUnusedLength()
        {
            var set = new PlankSet(new Size(50, 150), 100);
            var plank = set.AddPlank();

            Assert.Equal(0, plank.GetUsedLength(3));
            Assert.Equal(100, plank.GetUnusedLength(3));
            Assert.Equal(100, plank.GetAvailableLength(3));
        }

        [Fact]
        public void TwoCutsThatExceedBoardWithKerf_GoToDifferentPlanks()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 10, DefaultPlankLength = 100 };
            var cuts = new[] { MakeCut(50, 100, 50, "a"), MakeCut(50, 100, 50, "b") };

            var result = PlankUtils.GenerateCutList(cfg, new PlankLib(), cuts, out var invalid).ToList();

            Assert.Empty(invalid);
            var set = Assert.Single(result);
            Assert.Equal(2, set.Planks.Count);
            Assert.All(set.Planks, p => Assert.Single(p.Cuts));
        }

        [Fact]
        public void TwoCutsThatFitExactlyWithKerf_GoToSamePlank()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 10, DefaultPlankLength = 100 };
            var cuts = new[] { MakeCut(50, 100, 50, "a"), MakeCut(50, 100, 47, "b") };

            var result = PlankUtils.GenerateCutList(cfg, new PlankLib(), cuts, out _).ToList();

            var plank = Assert.Single(result).Planks.Single();
            Assert.Equal(2, plank.Cuts.Count);
            Assert.Equal(100, plank.GetUsedLength(3));
            Assert.Equal(0, plank.GetUnusedLength(3));
        }

        [Fact]
        public void MaxCutOffLargerThanPlank_DoesNotLoopForever()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 1000, DefaultPlankLength = 100 };
            var cuts = new[] { MakeCut(50, 100, 50, "a") };

            var result = PlankUtils.GenerateCutList(cfg, new PlankLib(), cuts, out var invalid).ToList();

            Assert.Empty(invalid);
            var plank = Assert.Single(Assert.Single(result).Planks);
            Assert.Single(plank.Cuts);
        }

        [Fact]
        public void CutsLongerThanPlank_AreReportedAsInvalid_AndNotSilentlyLost()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 10, DefaultPlankLength = 100 };
            var cuts = new[]
            {
                MakeCut(50, 100, 50, "ok"),
                MakeCut(50, 100, 150, "too-long")
            };

            var result = PlankUtils.GenerateCutList(cfg, new PlankLib(), cuts, out var invalid).ToList();

            Assert.Single(invalid);
            Assert.Equal("too-long", invalid[0].Name);
            Assert.Equal("ok", Assert.Single(Assert.Single(result).Planks.Single().Cuts).Name);
        }

        [Fact]
        public void LibraryLength_IsUsedForValidationAndLayout()
        {
            var cfg = new Settings { BladeWidth = 0, MaxCutOff = 0, DefaultPlankLength = 6000 };
            var lib = new PlankLib();
            lib.Items.Add(new PlankLibItem { Name = "Брусок", Width = 50, Height = 50, Length = 100, AWidth = 50, AHeight = 50 });
            var cuts = new[] { MakeCut(50, 50, 60, "a"), MakeCut(50, 50, 60, "b") };

            var result = PlankUtils.GenerateCutList(cfg, lib, cuts, out var invalid).ToList();

            Assert.Empty(invalid);
            var set = Assert.Single(result);
            Assert.Equal(100, set.PlankLength);
            Assert.Equal(2, set.Planks.Count);
        }

        [Fact]
        public void NullLibrary_DoesNotThrow()
        {
            var cfg = new Settings { BladeWidth = 3, MaxCutOff = 10, DefaultPlankLength = 100 };
            var cuts = new[] { MakeCut(50, 100, 50, "a") };

            var result = PlankUtils.GenerateCutList(cfg, null, cuts, out var invalid).ToList();

            Assert.Empty(invalid);
            Assert.Single(result);
        }
    }
}
