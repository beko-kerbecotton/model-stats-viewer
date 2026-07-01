using System.Collections.Generic;
using VRC.SDK3.Dynamics.Contact.Components;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// VRCContactSender / VRCContactReceiverの集計データ
	/// </summary>
	public class ContactAddonData : IAddonData
	{
		public int SenderCount;
		public int ReceiverCount;

		public readonly List<VRCContactSender> Senders = new List<VRCContactSender>();
		public readonly List<VRCContactReceiver> Receivers = new List<VRCContactReceiver>();

		public void Merge(IAddonData other)
		{
			if (!(other is ContactAddonData o)) return;

			SenderCount += o.SenderCount;
			ReceiverCount += o.ReceiverCount;
			Senders.AddRange(o.Senders);
			Receivers.AddRange(o.Receivers);
		}
	}
}
