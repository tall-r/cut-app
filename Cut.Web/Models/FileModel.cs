using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Cut.Data;
using Microsoft.AspNetCore.Http;

namespace Cut.Web.Models
{
    public class FileModel
    {
        [Required(ErrorMessage = "Выберите CSV-файл")]
        public IFormFile File { get; set; }
    }

    public class SheetFileModel
    {
        public const long MaxFileSize = 5 * 1024 * 1024;

        public SheetFileModel(bool allowRotation, int width, int height)
        {
            this.AllowRotation = allowRotation;
            this.SheetHeight = height;
            this.SheetWidth = width;
        }

        public SheetFileModel()
            : this(false, 1250, 2500)
        {
        }

        [Range(100, 5000, ErrorMessage = "Высота/длина листа должна быть от 100 до 5000 мм")]
        public int SheetHeight { get; set; }

        [Range(100, 5000, ErrorMessage = "Ширина листа должна быть от 100 до 5000 мм")]
        public int SheetWidth { get; set; }

        public Size SheetSize {
            get { return new Size(this.SheetWidth, this.SheetHeight); }
        }

        [DefaultValue(false)]
        public bool AllowRotation { get; set; }

        [Required(ErrorMessage = "Выберите CSV-файл")]
        public IFormFile File { get; set; }
    }
}
