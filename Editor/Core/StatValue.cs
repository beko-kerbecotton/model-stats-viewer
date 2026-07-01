namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// 生の値(Default)と、アドオン適用後の予測値(Modified)を保持する構造体
	/// </summary>
	public struct StatValue<T> where T : struct
	{
		public T Default;
		public T Modified;

		public StatValue(T value)
		{
			Default = value;
			Modified = value;
		}

		// 値に変更があるかどうか
		public bool IsChanged => !Default.Equals(Modified);
	}
}