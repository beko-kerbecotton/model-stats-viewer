using System.Text;
using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// アバターの構成（GameObjectの有効状態・コンポーネント構成・階層構造）から軽量な指紋(フィンガープリント)を計算する。
	/// NDMFビルド時点の指紋と現在の指紋を比較することで、ビルド後に構成が変わった(Dirty)かどうかを検知できる。
	/// 値の変化（例: PhysBoneのstiffnessを変えただけ等）までは検知できず、コンポーネントの追加/削除や
	/// 階層構造の変化のみを対象とする軽量版であることに注意。
	/// </summary>
	public static class DirtyCheckUtility
	{
		public static string ComputeFingerprint(GameObject avatarRoot)
		{
			if (avatarRoot == null) return string.Empty;

			var sb = new StringBuilder();
			AppendNode(avatarRoot.transform, sb);
			return sb.ToString().GetHashCode().ToString("X8");
		}

		private static void AppendNode(Transform t, StringBuilder sb)
		{
			sb.Append(t.gameObject.activeSelf ? '1' : '0');

			foreach (var c in t.GetComponents<Component>())
			{
				sb.Append(c == null ? "null" : c.GetType().Name);
				sb.Append(';');
			}

			foreach (Transform child in t)
			{
				AppendNode(child, sb);
			}
		}
	}
}
