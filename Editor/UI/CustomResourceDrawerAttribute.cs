using System;

namespace net.bekobeko.modelstatsviewer.editor.ui
{
	/// <summary>
	/// ResourceItemDrawerがどの型を担当するかを指定するための属性です。
	/// </summary>
	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
	public class CustomResourceDrawerAttribute : Attribute
	{
		public Type TargetType { get; }
		public CustomResourceDrawerAttribute(Type targetType) => TargetType = targetType;
	}
}
