using System;
using System.ComponentModel.DataAnnotations;

namespace Cut.Data
{
	/// <summary>
	/// Общие настройки раскроя.
	/// </summary>
	public class Settings
	{
		public Settings()
		{
			this.BladeWidth = 3;
			this.MaxCutOff = 40;
			this.DefaultPlankLength = 6000;
		}

		[Range(0, 100, ErrorMessage = "Толщина пропила должна быть от 0 до 100 мм")]
		public int BladeWidth { get; set; }
		
		/// <summary>
		/// Максимально допустимый обрезок/остаток, мм
		/// </summary>
		[Range(0, 5000, ErrorMessage = "Допустимый остаток должен быть от 0 до 5000 мм")]
		public int MaxCutOff { get; set; }
		
		[Range(1, 50000, ErrorMessage = "Длина доски должна быть от 1 до 50000 мм")]
		public int DefaultPlankLength { get; set; }

		public bool IsValid(out string error)
		{
			if (this.BladeWidth < 0 || this.BladeWidth > 100)
			{
				error = "Толщина пропила должна быть от 0 до 100 мм.";
				return false;
			}
			if (this.MaxCutOff < 0 || this.MaxCutOff > 5000)
			{
				error = "Максимально допустимый остаток должен быть от 0 до 5000 мм.";
				return false;
			}
			if (this.DefaultPlankLength <= 0 || this.DefaultPlankLength > 50000)
			{
				error = "Стандартная длина доски должна быть от 1 до 50000 мм.";
				return false;
			}
			error = null;
			return true;
		}
	}
}
