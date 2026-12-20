using System.Text.Json.Serialization;

namespace Cut.Data.Sheets
{
    public class CutContainer: ContainerBase
    {
        public CutContainer(RowContainer parent, SheetCut cut)
            : base((Size)cut.Size.Clone(), parent.BladeWidth) {
            this.ParentRow = parent;
            this.Cut = cut;
            // Если высота ряда не совпадает с высотой детали, значит деталь повёрнута.
            // Меняем размеры только у копии, исходный SheetCut не трогаем.
            if (parent.Size.Height != this.Size.Height) {
                this.Size.Swap();
            }
        }

        [JsonIgnore]
        public RowContainer ParentRow { get; }
        public SheetCut Cut { get; }

        public override string ToString()
        {
            return (this.Cut != null) ? this.Cut.Name : base.ToString();
        }
    }
}
