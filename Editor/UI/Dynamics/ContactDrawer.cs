using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.Contact.Components;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.collectors;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.dynamics
{
	/// <summary>
	/// Contact Sender/Receiverの集計と、同一アバター内での反応候補の表示を行うセクション
	/// </summary>
	public class ContactDrawer : IModelStatsDrawer
	{
		public int Priority => 55;
		public string SectionId => "Contact";
		public string SectionNameKey => "Prefs.Section.Contact";

		private const string FoldKey = "msv_contact_fold";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var cur = currentStats.GetAddonData<ContactAddonData>();
			var root = rootStats.GetAddonData<ContactAddonData>();

			if (root.SenderCount == 0 && root.ReceiverCount == 0) return;

			bool isFolded = EditorPrefs.GetBool(FoldKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded,
				$"{Localization.Get("Contact.Title")} ({cur.SenderCount + cur.ReceiverCount:N0} / {root.SenderCount + root.ReceiverCount:N0})", true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldKey, nextFolded);
			if (!nextFolded) return;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				EditorGUILayout.LabelField(Localization.Get("Contact.SenderCount"), $"{cur.SenderCount:N0} / {root.SenderCount:N0}");
				EditorGUILayout.LabelField(Localization.Get("Contact.ReceiverCount"), $"{cur.ReceiverCount:N0} / {root.ReceiverCount:N0}");

				foreach (var sender in cur.Senders)
				{
					if (sender != null) DrawSender(sender);
				}

				foreach (var receiver in cur.Receivers)
				{
					if (receiver != null) DrawReceiver(receiver, root);
				}

				if (cur.ReceiverCount > 0)
				{
					EditorGUILayout.HelpBox(Localization.Get("Contact.WorldGimmickNote"), MessageType.None);
				}
			}
		}

		private void DrawSender(VRCContactSender sender)
		{
			using (new EditorGUILayout.VerticalScope())
			{
				EditorGUILayout.ObjectField(sender, typeof(VRCContactSender), true);
				DrawTags(sender.collisionTags);
			}
		}

		private void DrawReceiver(VRCContactReceiver receiver, ContactAddonData rootData)
		{
			using (new EditorGUILayout.VerticalScope())
			{
				EditorGUILayout.ObjectField(receiver, typeof(VRCContactReceiver), true);

				using (new EditorGUI.IndentLevelScope())
				{
					EditorGUILayout.LabelField(Localization.Get("Contact.Parameter"), receiver.parameter);
					DrawTags(receiver.collisionTags);

					var candidates = FindCandidateSenders(receiver, rootData);
					if (candidates.Count > 0)
					{
						EditorGUILayout.LabelField($"{Localization.Get("Contact.Candidates")} ({candidates.Count})", EditorStyles.boldLabel);
						foreach (var s in candidates)
						{
							EditorGUILayout.ObjectField(s, typeof(VRCContactSender), true);
						}
					}
				}
			}
		}

		private List<VRCContactSender> FindCandidateSenders(VRCContactReceiver receiver, ContactAddonData rootData)
		{
			if (receiver.collisionTags == null || receiver.collisionTags.Count == 0) return new List<VRCContactSender>();

			return rootData.Senders.Where(s =>
				s != null &&
				s.collisionTags != null &&
				s.collisionTags.Intersect(receiver.collisionTags).Any()
			).ToList();
		}

		private void DrawTags(List<string> tags)
		{
			if (tags == null || tags.Count == 0) return;
			EditorGUILayout.LabelField($"{Localization.Get("Contact.Tags")}: {string.Join(", ", tags)}", EditorStyles.miniLabel);
		}
	}
}
