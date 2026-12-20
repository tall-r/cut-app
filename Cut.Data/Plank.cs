using System;
using System.Collections.Generic;

namespace Cut.Data
{
	/// <summary>
	/// Доска, из которой делают отрезки.
	/// </summary>
	public class Plank
	{
		public Plank(PlankSet plankSet)
		{
			if (plankSet == null)
				throw new ArgumentNullException(nameof(plankSet));
			
			this.PlankSet = plankSet;
			this.Length = plankSet.PlankLength;
			this.Cuts = new List<Cut>();
		}
		
		/// <summary>
		/// Набор досок одного размера
		/// </summary>
		public PlankSet PlankSet { get; private set; }
		
		/// <summary>
		/// Длина доски
		/// </summary>
		public int Length { get; set; }
		
		public long Volume {
			get { return (long)this.Length * this.PlankSet.PlankSize.Width * this.PlankSet.PlankSize.Height; }
		}

		public long AVolume {
			get { return (this.PlankSet.LibItem != null ? (long)this.Length * this.PlankSet.LibItem.AWidth * this.PlankSet.LibItem.AHeight : 0); }
		}
		
		/// <summary>
		/// Список отрезков
		/// </summary>
		public List<Cut> Cuts { get; private set; }
		
		public void AddCut(Cut cut){
			if (cut == null)
				throw new ArgumentNullException(nameof(cut));
			cut.Plank = this;
			this.Cuts.Add(cut);
		}

		/// <summary>
		/// Занятая длина: сумма длин отрезков и пропилов между ними.
		/// Для пустой доски — 0.
		/// </summary>
		public int GetUsedLength(int bladeWidth) {
			if (this.Cuts.Count == 0)
				return 0;

			int res = 0;
			foreach(Cut c in this.Cuts){
				res += c.Length + bladeWidth;
			}
			
			return res - bladeWidth;
		}

		/// <summary>
		/// Сколько полезной длины доски реально осталось после размещённых отрезков
		/// с учётом пропила, который потребуется для отделения следующего отрезка.
		/// </summary>
		public int GetUnusedLength(int bladeWidth) {
			if (this.Cuts.Count == 0)
				return this.Length;
			int unused = this.Length - this.GetUsedLength(bladeWidth) - bladeWidth;
			return Math.Max(0, unused);
		}

		/// <summary>
		/// Максимальная длина следующего отрезка, который можно разместить.
		/// </summary>
		public int GetAvailableLength(int bladeWidth) {
			return this.GetUnusedLength(bladeWidth);
		}
	}
}
