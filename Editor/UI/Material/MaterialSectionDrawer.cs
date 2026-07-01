using System.Collections.Generic;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.ui.material
{
	public class MaterialSectionDrawer : ResourceSectionDrawer<Material>
	{
		public override int Priority => 10;
		protected override string PrefsKey => "msv_mat_fold";
		protected override string LabelKey => "Material.MaterialList";
		protected override IResourceDrawer ItemDrawer { get; } = new MaterialItemDrawer();

		protected override HashSet<Material> GetResourceSet(NodeStats stats) => stats.SharedMaterials;
	}
}
