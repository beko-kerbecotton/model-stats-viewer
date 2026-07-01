using UnityEngine;
using VRC.SDK3.Dynamics.Contact.Components;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// VRCContactSender / VRCContactReceiverをカウントするコレクター
	/// </summary>
	public class ContactCollector : IModelStatCollector
	{
		public int Priority => 0;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			var data = stats.GetAddonData<ContactAddonData>();

			if (go.TryGetComponent<VRCContactSender>(out var sender))
			{
				data.SenderCount++;
				data.Senders.Add(sender);
			}

			if (go.TryGetComponent<VRCContactReceiver>(out var receiver))
			{
				data.ReceiverCount++;
				data.Receivers.Add(receiver);
			}
		}
	}
}
