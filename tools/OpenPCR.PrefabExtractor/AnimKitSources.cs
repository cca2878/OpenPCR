using global::OpenPCR.PrefabExtractor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AssetsTools.NET.Extra;

namespace OpenPCR.PrefabExtractor;

internal static class AnimKitSources
{
	public static void Setup(string key, UnityBundle bundle, Rows rows)
	{
		byte[] raw = bundle.OfType(AssetClassID.TextAsset).First().TextBytes(); var segments = AnimKitBinary.Segments(raw);
		if (segments.Length != 1) throw new InvalidDataException("Embedded CYSP animations require extraction: " + segments.Length);
		var segment = segments[0]; var skeleton = AnimKitBinary.Skeleton(raw.AsSpan(segment.Offset, segment.Size).ToArray()); skeleton["cysp_body_count"] = 1;
		rows.AddRow("skeleton", 1, key, Products.Setup(Products.Json(Tree.Json(skeleton)), true));
	}
	public static void Cysp(string key, string[] names, Resources resources, Rows rows)
	{
		foreach (string name in names)
		{
			using var bundle = new UnityBundle(resources.Fetch(name), name);
			byte[] raw = bundle.OfType(AssetClassID.TextAsset).First().TextBytes();
			foreach (var (segment, index) in AnimKitBinary.Segments(raw).Select((s, i) => (s, i)))
			{
				byte[] body = raw.AsSpan(segment.Offset, segment.Size).ToArray(); AnimKitReader r = new AnimKitReader(body); string anim = r.String() ?? throw new InvalidDataException("Null animation name");
				AnimKitAnimation animation = AnimKitAnimation.Read(r);
				if (r.Position != r.Length) throw new InvalidDataException(name + "/" + anim + ": animation extent mismatch");
				rows.AddRow("animation", name, anim, index, Products.Animation(animation.Timelines, animation.Duration));
			}
		}
	}
	public static void Standalone(string source, string key, string name, UnityBundle bundle, Rows rows)
	{
		bool mode = source == "mode_spine";
		Tree asset;
		if (mode)
		{
			var (kind, skin) = Sources.ModeSpineIdentity(key);
			asset = bundle.Container[$"assets/_elementsresources/resources/spine/{kind}/spine_{skin}_1/{skin}_1_skeletondata.asset"].Tree;
		}
		else asset = bundle.OfType(AssetClassID.MonoBehaviour).Single(o => o.Tree.ContainsKey("skeletonJSON")).Tree;
		var reference = asset.Node("skeletonJSON");
		if (reference.Int("m_FileID") != 0 || reference.Long("m_PathID") == 0) throw new InvalidDataException("Unresolved skeletonJSON PPtr");
		var obj = mode ? bundle.OfType(AssetClassID.TextAsset).Single(o => o.Id == reference.Long("m_PathID")) : bundle.OfType(AssetClassID.TextAsset).Single(o => o.Tree.Text("m_Name").EndsWith(".skel", StringComparison.Ordinal));
		byte[] raw = obj.TextBytes(); var skeleton = AnimKitBinary.Skeleton(raw); AnimKitReader r = new AnimKitReader(raw, skeleton.Int("_bytes_consumed"));
		if (mode) rows.AddRow("skeleton", 2, name, Products.Setup(Products.Json(Tree.Json(skeleton)), false));
		for (int i = 0, n = r.Var(); i < n; i++) { r.String(); r.Var(false); r.Float(); r.String(); }
		for (int i = 0, n = r.Var(); i < n; i++)
		{
			string anim = r.String() ?? throw new InvalidDataException("Null animation name"); AnimKitAnimation animation = AnimKitAnimation.Read(r);
			rows.AddRow("animation", name, anim, i, mode ? Products.Animation(animation.Timelines, animation.Duration) : Products.EffectAnimation(Products.Json(Tree.Json(animation.Properties)), animation.Duration));
		}
		if (r.Position != r.Length) throw new InvalidDataException(name + ": skeleton animation extent mismatch");
		rows.AddRow("spine_asset", name, mode ? 3 : 4, null, Products.Mix(Products.Json(Tree.Json(asset))));
	}
}
