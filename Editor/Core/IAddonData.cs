namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// 各アドオン固有の統計データを保持するためのインターフェース
	/// </summary>
	public interface IAddonData
	{
		/// <summary>
		/// 子ノードのデータを親ノードへ合算(マージ)する際のロジック
		/// </summary>
		void Merge(IAddonData other);
	}
}