using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Cut.Data.Sheets
{
    public class RowContainer: ContainerBase
    {
        public RowContainer(SheetContainer parent, int height): base() {
            this.ParentSheet = parent;
            this.BladeWidth = parent.BladeWidth;
            this.Size.Height = height;
            this.Size.Width = parent.Size.Width;
        }

        [JsonIgnore]
        public SheetContainer ParentSheet { get; }

        public IList<ContainerBase> Containers { get; } = new List<ContainerBase>();

        public CutContainer Add(SheetCut cut) {
            CutContainer container = new CutContainer(this, cut);
            this.Containers.Add(container);
            return container;
        }

        public SheetContainer Add(int width) {
            var sheet = new SheetContainer(this, width);
            this.Containers.Add(sheet);
            return sheet;
        }

        public Size FreeSize {
            get {
                return new Size(this.FreeWidth, this.Size.Height);
            }
        }

        public int FreeWidth {
            get {
                return this.Size.Width - this.UsedWidth;
            }
        }

        public int UsedWidth {
            get {
                return Containers.Sum(x => x.Size.Width + x.BladeWidth);
            }
        }

        public bool IsFull(int maxCutOff) {
            return this.FreeWidth <= maxCutOff;
        }
    }
}
