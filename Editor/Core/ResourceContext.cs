using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	public class ResourceContext
	{
		public Object Owner;          // Renderer, AnimationClip 等
		public string PropertyPath;   // "m_Materials.Array.data[0]" 等
		public ResourceSource Source; // どこ由来か

		public ResourceContext(Object owner, string propertyPath, ResourceSource source)
		{
			Owner = owner;
			PropertyPath = propertyPath;
			Source = source;
		}
	}
}