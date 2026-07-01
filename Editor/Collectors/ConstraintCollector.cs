using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using VRC.Dynamics;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// VRC Constraint(VRCConstraintBase派生)とUnity純正Constraint(IConstraint)の両方をカウントするコレクター。
	/// VRChat SDKはビルド時にUnity純正ConstraintをVRC版へ自動変換するため、アバター制作では両方が使われうる。
	/// </summary>
	public class ConstraintCollector : IModelStatCollector
	{
		public int Priority => 0;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			var data = stats.GetAddonData<ConstraintAddonData>();

			foreach (var c in go.GetComponents<VRCConstraintBase>())
			{
				if (c == null) continue;
				data.ConstraintCount++;
				data.Constraints.Add(BuildInfo(c, GetVrcSources(c)));
			}

			foreach (var c in go.GetComponents<IConstraint>())
			{
				if (!(c is Component comp) || comp == null) continue;
				data.ConstraintCount++;
				data.Constraints.Add(BuildInfo(comp, GetUnitySources(c)));
			}

			data.HasConstraintAncestor = HasConstraintAncestor(go);
		}

		private static ConstraintInfo BuildInfo(Component constraint, List<Transform> sources)
		{
			var info = new ConstraintInfo { Constraint = constraint };
			info.Sources.AddRange(sources);
			return info;
		}

		private static List<Transform> GetVrcSources(VRCConstraintBase constraint)
		{
			var result = new List<Transform>();
			foreach (var source in constraint.Sources)
			{
				if (source.SourceTransform != null) result.Add(source.SourceTransform);
			}
			return result;
		}

		private static List<Transform> GetUnitySources(IConstraint constraint)
		{
			var result = new List<Transform>();
			var sources = new List<ConstraintSource>();
			constraint.GetSources(sources);
			foreach (var source in sources)
			{
				if (source.sourceTransform != null) result.Add(source.sourceTransform);
			}
			return result;
		}

		/// <summary>
		/// 祖先(親より上)のいずれかにConstraintが付いているかを判定する。
		/// 付いている場合、その配下は追従して動くため手動での位置合わせが無意味になる。
		/// </summary>
		private static bool HasConstraintAncestor(GameObject go)
		{
			var parent = go.transform.parent;
			if (parent == null) return false;

			if (parent.GetComponentsInParent<VRCConstraintBase>(true).Length > 0) return true;
			if (parent.GetComponentsInParent<IConstraint>(true).Length > 0) return true;
			return false;
		}
	}
}
