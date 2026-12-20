using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Cut.Data.Sheets
{
    public class SheetContainer: ContainerBase
    {
        public SheetContainer():base(){
        }

        public SheetContainer(Size size, int bladeWidth):base(size, bladeWidth){
        }

        public SheetContainer(int height, int width, int bladeWidth):this(new Size(width, height), bladeWidth){
        }

        public SheetContainer(RowContainer parent, int width): this(parent.Size.Height, width, parent.BladeWidth) {
            this.ParentRow = parent;
        }

        [JsonIgnore]
        public RowContainer ParentRow { get; } = null!;

        public IList<RowContainer> Rows { get; } = new List<RowContainer>();

        public Size FreeSize {
            get {
                return new Size(this.Size.Width, this.FreeHeight);
            }
        }

        public int UsedHeight {
            get {
                return this.Rows.Sum(x => x.Size.Height + x.BladeWidth);
            }
        }

        public int FreeHeight {
            get {
                if (this.Rows.Count > 0){
                    return this.Size.Height - this.UsedHeight;
                }
                else
                    return this.Size.Height;
            }
        }

        public RowContainer AddRow(int rowHeight){
            if (rowHeight <= 0)
                return null;

            if (rowHeight <= this.FreeHeight) {
                RowContainer row = new RowContainer(this, rowHeight);
                this.Rows.Add(row);
                return row;
            }
            else
                return null;
        }

        public bool IsFull(int maxCutOff) {
            return (this.FreeHeight <= maxCutOff);
        }

        public RowContainer LastRow {
            get {
                if (this.Rows.Count > 0)
                    return this.Rows.Last();
                else
                    return null;
            }
        }

        /// <summary>
        /// Все размещённые на листе (включая вложенные подлисты) детали.
        /// </summary>
        public IEnumerable<CutContainer> AllCuts()
        {
            foreach (var row in this.Rows)
            {
                foreach (var container in row.Containers)
                {
                    if (container is CutContainer cut)
                    {
                        yield return cut;
                    }
                    else if (container is SheetContainer subSheet)
                    {
                        foreach (var nested in subSheet.AllCuts())
                            yield return nested;
                    }
                }
            }
        }

        public int CutsCount => this.AllCuts().Count();

        public long CutsArea => this.AllCuts().Sum(c => (long)c.Size.Width * c.Size.Height);
    }
}
