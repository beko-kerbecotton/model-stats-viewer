#if HAS_NDMF
using UnityEngine;
using nadena.dev.ndmf;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// NDMFのParameterInfo APIを使い、アバタールートで最終的に生成される見込みのExpression Parameters一覧を取得する。
	/// Modular Avatar/lilycalInventory等、NDMFの[ParameterProviderFor]に登録している全プラグインの申告値を
	/// フルビルドを実行せずに取得できる（VRC公式のPhysBone/Contact由来のパラメータも同様に含まれる）。
	/// </summary>
	public class ParameterUsageCollector : IModelStatCollector
	{
		public int Priority => 200;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			if (!stats.IsAvatarRoot) return;

			var data = stats.GetAddonData<ParameterUsageAddonData>();
			data.Parameters.Clear();
			data.Parameters.AddRange(ParameterInfo.ForUI.GetParametersForObject(go));
			data.HasData = true;
		}
	}
}
#endif
