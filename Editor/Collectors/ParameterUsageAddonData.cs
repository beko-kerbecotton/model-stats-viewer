#if HAS_NDMF
using System.Collections.Generic;
using nadena.dev.ndmf;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// NDMFのParameterInfo APIから取得した、アバタールートのExpression Parameters一覧
	/// </summary>
	public class ParameterUsageAddonData : IAddonData
	{
		public bool HasData;
		public readonly List<ProvidedParameter> Parameters = new List<ProvidedParameter>();

		public void Merge(IAddonData other)
		{
			// パラメータ一覧はアバタールート自身でのみ計算する（ParameterInfoが子孫コンポーネントを含めて
			// 内部で再帰的に集計済みのため）。子ノードからの合算は行わない。
		}
	}
}
#endif
