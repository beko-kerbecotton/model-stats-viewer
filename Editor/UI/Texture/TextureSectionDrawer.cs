using System.Collections.Generic;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.ui.texture
{
	public class TextureSectionDrawer : ResourceSectionDrawer<Texture>
	{
		public override int Priority => 20;
		public override string SectionId => "Texture";
		public override string SectionNameKey => "Prefs.Section.Texture";
		protected override string PrefsKey => "msv_tex_fold";
		protected override string LabelKey => "Texture.TextureList";
		protected override IResourceDrawer ItemDrawer { get; } = new TextureItemDrawer();

		protected override HashSet<Texture> GetResourceSet(NodeStats stats) => stats.SharedTextures;
	}
}
