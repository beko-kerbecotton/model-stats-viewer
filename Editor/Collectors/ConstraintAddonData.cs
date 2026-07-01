using System.Collections.Generic;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// 1つのConstraint(VRC/Unity native問わず)とそのSource参照先
	/// </summary>
	public class ConstraintInfo
	{
		public Component Constraint;
		public readonly List<Transform> Sources = new List<Transform>();
	}

	/// <summary>
	/// Constraint(VRC/Unity native両対応)の集計データ
	/// </summary>
	public class ConstraintAddonData : IAddonData
	{
		public int ConstraintCount;

		/// <summary>このサブツリーに含まれるConstraint本体（Sourcesジャンプ表示用）</summary>
		public readonly List<ConstraintInfo> Constraints = new List<ConstraintInfo>();

		/// <summary>
		/// このノード自身の祖先(親より上)にConstraintが付いているかどうか。
		/// サブツリー集計ではなくノード固有の情報のため、Mergeでは合算しない。
		/// </summary>
		public bool HasConstraintAncestor;

		public void Merge(IAddonData other)
		{
			if (!(other is ConstraintAddonData o)) return;

			ConstraintCount += o.ConstraintCount;
			Constraints.AddRange(o.Constraints);
			// HasConstraintAncestor はノード固有の値なので、子のマージでは書き換えない
		}
	}
}
