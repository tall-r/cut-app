using System;

namespace Cut.Data
{
	/// <summary>
	/// Description of Size.
	/// Размер доски, отрезка, когда стоит на ребре
	/// Например: Width=50, Height=150
	/// </summary>
	public class Size: IComparable, IComparable<Size>, IEquatable<Size>, ICloneable
	{
		public Size()
		{
		}
		
		public Size(int width, int height)
		{
			if (width <= 0)
				throw new ArgumentOutOfRangeException(nameof(width), width, "Value must be greater than 0");
			if (height <= 0)
				throw new ArgumentOutOfRangeException(nameof(height), height, "Value must be greater than 0");
			this.Width = width;
			this.Height = height;
		}
		
		public int Width { get; set; }
		public int Height { get; set; }

		public int Area {
			get { return this.Width * this.Height; }
		}

		public void Swap() {
			int w = this.Width;
			this.Width = this.Height;
			this.Height = w;
		}
		
		int IComparable.CompareTo(object obj){
			if (obj == null)
				return 1;
			if (obj is Size size)
				return CompareTo(size);

			throw new ArgumentException("Invalid object type.", nameof(obj));
		}

		public int CompareTo(Size size){
			if (size == null)
				return 1;

			int byArea = this.Area.CompareTo(size.Area);
			if (byArea != 0)
				return byArea;

			int byWidth = this.Width.CompareTo(size.Width);
			if (byWidth != 0)
				return byWidth;

			return this.Height.CompareTo(size.Height);
		}
		
		public bool Equals(Size size){
			if (ReferenceEquals(size, null))
				return false;
			return ((size.Width == this.Width) && (size.Height == this.Height));
		}

		public override bool Equals(object obj){
			return this.Equals(obj as Size);
		}

		public override int GetHashCode(){
			return HashCode.Combine(this.Width, this.Height);
		}

		public static bool operator ==(Size left, Size right){
			if (ReferenceEquals(left, right))
				return true;
			if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
				return false;
			return left.Equals(right);
		}

		public static bool operator !=(Size left, Size right){
			return !(left == right);
		}

		public override string ToString()
		{
			return string.Format("[Size Width={0}, Height={1}]", Width, Height);
		}

        public object Clone()
        {
			Size copy = new Size();
			copy.Width = this.Width;
			copy.Height = this.Height;
			return copy;
        }
    }

	public class Position {

		public Position(){
		}

		public Position(int x, int y){
			this.X = x;
			this.Y = y;
		}

		public int X { get; set; }
		public int Y { get; set; }

		public override string ToString(){
			return string.Format("{0}:{1}", this.X, this.Y);
		}

		public void MoveX(int deltaX) {
			this.X += deltaX;
		}

		public void MoveY(int deltaY) {
			this.Y += deltaY;
		}

		/// <summary>
		/// Смещает текущую точку
		/// </summary>
		/// <param name="s"></param>
		public void Move(Size s) {
			this.X += s.Width;
			this.Y += s.Height;
		}

		/// <summary>
		/// Возвращает новую точку, смещенную от текущей на указаный размер
		/// </summary>
		/// <param name="s">Размер, на который сместить</param>
		/// <returns></returns>
		public Position Shift(Size s) {
			Position p = new Position(this.X, this.Y);
			p.Move(s);
			return p;
		}
	}
}
