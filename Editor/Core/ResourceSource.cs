namespace net.bekobeko.modelstatsviewer.editor.core
{
	public struct ResourceSource
	{
		public readonly string Id;
		public readonly string DisplayName;

		public ResourceSource(string id, string displayName)
		{
			Id = id;
			DisplayName = displayName;
		}

		public static readonly ResourceSource Static = new ResourceSource("core.static", "Static");
		public static readonly ResourceSource Animation = new ResourceSource("core.animation", "Animation");

		public override bool Equals(object obj) => obj is ResourceSource other && Id == other.Id;
		public override int GetHashCode() => Id.GetHashCode();
		public static bool operator ==(ResourceSource a, ResourceSource b) => a.Id == b.Id;
		public static bool operator !=(ResourceSource a, ResourceSource b) => a.Id != b.Id;
	}
}