using System.Text.Json.Serialization;

namespace Cut.Data.Sheets
{
    public abstract class ContainerBase
    {
        public ContainerBase(){
        }

        public ContainerBase(Size size):this(){
            this.Size = size;
        }

        public ContainerBase(Size size, int bladeWidth):this(size){
            this.BladeWidth = bladeWidth;
        }

        [JsonPropertyName("size")]
        public Size Size { get; set; } = new Size();

        public int BladeWidth { get; protected set; }
    }
}
