using global::OpenPCR.PrefabExtractor;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Pcr.Prefab;

int assertions = 0;
void Check(bool condition, string message) { assertions++; if (!condition) throw new Exception(message); }
void Reject(Action action, string message)
{
	try { action(); } catch (Exception ex) when (ex is InvalidDataException or ArgumentException or OverflowException or SqliteException) { assertions++; return; }
	throw new Exception("Accepted invalid input: " + message);
}
var legacy = ManifestBuilder.ParseLine("a/test.unity3d,0123456789abcdef0123456789abcdef,asset,123,0")!;
Check(legacy.PoolKey == legacy.Md5 && legacy.Size == 123, "legacy manifest address");
var extended = ManifestBuilder.ParseLine("a/test.unity3d,0123456789abcdef0123456789abcdef,abcd0123456789ef,asset,123,0")!;
Check(extended.PoolKey == "abcd0123456789ef", "short pool key must not use MD5");
var listed = ManifestBuilder.ParseLine("a/test.unity3d,abcd0123456789ef,asset,123,")!;
Check(listed.Md5 == null && listed.PoolKey == "abcd0123456789ef" && listed.Size == 123, "short listing row has a pool key and no MD5");
Reject(() => ManifestBuilder.ParseLine("a/test.unity3d,0123456789abcdef,abcd0123456789ef,asset,123,0"), "extended row with a short MD5");
Check(ManifestBuilder.ParseLine("  ") == null, "blank manifest line");
Reject(() => ManifestBuilder.ParseLine("bad,row"), "short manifest row");
Reject(() => ManifestBuilder.ParseLine("../escape,0123456789abcdef0123456789abcdef,asset,1,0"), "manifest traversal");
Reject(() => ManifestBuilder.ParseLine("a/test,0123456789abcdef0123456789abcdef,asset,-1,0"), "negative size");
string[] syncArgs = ["sync", "--resources", "r", "--version", "202601010000"];
Check(Request.Parse(syncArgs) is { Server: null, Rebuild: false, Sources.Count: 0 } && Request.Parse(syncArgs).Jobs is >= 1 and <= 8, "a sync names no server and every source by default");
Check(Request.Parse([.. syncArgs, "--server", "https://fixture.invalid/"]).Server == "https://fixture.invalid", "explicit server");
Check(Request.Parse(["extract", "--resources", "r", "--manifest", "m", "--source", "unit_prefab", "--keys", "100101", "103301"]).Keys.Count == 2, "extract keys of one source");
Check(Request.Parse([.. syncArgs, "--source", "unit_prefab", "spine", "--source", "cysp"]).Sources.SequenceEqual(["unit_prefab", "spine", "cysp"]), "sources accumulate across occurrences");
Reject(() => Request.Parse(["sync", "--resources", "r"]), "sync without a version or manifest");
Reject(() => Request.Parse([.. syncArgs, "--manifest", "m"]), "both a version and a manifest");
Reject(() => Request.Parse(["sync", "--version", "202601010000"]), "sync without a deployment root");
Reject(() => Request.Parse(["sync", "--resources", "r", "--version", "latest"]), "non-numeric version");
Reject(() => Request.Parse([.. syncArgs, "--server", "http://fixture.invalid"]), "non-HTTPS server");
Reject(() => Request.Parse([.. syncArgs, "--jobs", "0"]), "invalid concurrency");
Reject(() => Request.Parse([.. syncArgs, "--source", "unknown"]), "unknown source");
Reject(() => Request.Parse([.. syncArgs, "--source", "spine", "--source", "spine"]), "repeated source");
Reject(() => Request.Parse([.. syncArgs, "--rebuild", "--source", "spine"]), "partial rebuild");
Reject(() => Request.Parse([.. syncArgs, "--keys", "100101"]), "sync does not take keys");
Reject(() => Request.Parse([.. syncArgs, "--version", "202601010001"]), "repeated option");
Reject(() => Request.Parse([.. syncArgs, "--cache"]), "option without its value");
Reject(() => Request.Parse([.. syncArgs, "stray"]), "stray argument");
Reject(() => Request.Parse(["extract", "--resources", "r", "--manifest", "m"]), "extract without a source");
Reject(() => Request.Parse(["extract", "--resources", "r", "--manifest", "m", "--source", "spine", "cysp", "--keys", "k"]), "keys for two sources");
Reject(() => new Resources("absent.db", "b", "http://fixture.invalid"), "resources reject a non-HTTPS server");
foreach (string[] usage in new string[][] { [], ["unknown"], ["sync"], ["status"], ["status", "--resources", "r"], ["status", "--resources", "r", "--version", "latest"], ["compare", "one"], ["sources", "extra"], ["sync", "--resources", "r", "--version", "1", "--output", "o"] })
	Check(await OpenPCR.PrefabExtractor.Program.Main(usage) == 2, "usage error exits 2: " + string.Join(' ', usage));
Check(await OpenPCR.PrefabExtractor.Program.Main(["--help"]) == 0 && await OpenPCR.PrefabExtractor.Program.Main(["sync", "--help"]) == 0 && await OpenPCR.PrefabExtractor.Program.Main(["sources"]) == 0, "help and source listing succeed");
Check(Sources.BundleNames("unit_spine", "106361", null).Single() == "spine_sdnormal_106361.unity3d", "existing normal unit-spine keys");
Check(Sources.BundleNames("unit_spine", "shadow_106361", null).Single() == "spine_sdshadow_106361.unity3d", "distinct shadow unit-spine keys");
Check(Tree.Json(-0.0) == "-0.0" && Tree.Json(-2.9802322387695312e-08) == "-2.9802322387695312E-08", "portable exact JSON doubles and negative zero");
Reject(() => Tree.Json(double.NaN), "nonfinite JSON resource input");
var signedKey = new CurveKey { InSlope = -0.0f, OutSlope = -0.0f };
Check(Convert.ToHexStringLower(PrefabSerialization.Encode(signedKey)) == "1d000000802500000080", "protobuf negative-zero presence and bits");
var transport = new UnitPrefab { PrefabId = 100101, Geometry = new Geometry { Scale = 1 }, Slots = { new SkillSlot { SlotName = SlotName.AttackDetail, Ordinal = -1, UseDefaultDelay = false, Effects = { new SkillEffect { ExecTimes = { -0.0f, 1.25f }, Prefab = new Pptr { PathId = -9007199254740993L } } } } } };
byte[] encoded = PrefabSerialization.Encode(transport);
var decoded = UnitPrefab.Parser.ParseFrom(encoded);
Check(encoded.SequenceEqual(PrefabSerialization.Encode(decoded)) && decoded.Slots[0].HasUseDefaultDelay && !decoded.Slots[0].UseDefaultDelay && BitConverter.SingleToInt32Bits(decoded.Slots[0].Effects[0].ExecTimes[0]) == int.MinValue, "protobuf nested, optional, zigzag and packed fields");
Tree SkillTree(Tree? zoom)
{
	var plual = Tree.Of(("StartDuration", 2.9), ("Duration", 0.3), ("To", 1.0), ("OffsetX", 0.0), ("OffsetY", 0.0), ("ZoomTarget", 0), ("StartEasingType", 1), ("UseYBottom", 0), ("BoneName", ""));
	zoom ??= Tree.Of(("Enable", 1), ("ConsiderScreenSize", 1), ("StartDelay", -0.0), ("StartDuration", 0.15), ("Duration", 1.55), ("EndDuration", 0.1), ("To", 0.8), ("ZoomTarget", 3), ("OffsetY", -1.5), ("OffsetX", 0.25), ("UseYBottom", 1), ("ZoomEffectList", new System.Collections.Generic.List<object?> { plual }), ("StartEasingType", 2), ("EndEasingType", 26), ("BoneName", "Head"));
	var tree = Tree.Of(("IsPrincessForm", 0), ("ParameterTarget", 0), ("SkillMotionType", 0), ("BlackOutTime", 4.6), ("BlackoutEndWithMotion", 1), ("CutInSkipTime", 0.0), ("ForceCutinOff", 1), ("ForcePlayNoTarget", 0), ("ForceComboDamage", 0), ("TrackDamageNum", 0), ("PauseStopState", 0),
		("ChangeSortDatas", new System.Collections.Generic.List<object?>()), ("BlurEffects", new System.Collections.Generic.List<object?>()),
		("SlowEffect", Tree.Of(("Enable", 0), ("StartDelay", 0.0), ("StartDuration", 0.0), ("Duration", 1.55), ("EndDuration", 0.1), ("To", 0.14))),
		("ScaleChangers", new System.Collections.Generic.List<object?> { Tree.Of(("Time", 0.0), ("Scale", 0.3), ("Duration", 0.0), ("Easing", 2)), Tree.Of(("Time", 1.1), ("Scale", 1.0), ("Duration", 0.5), ("Easing", 17)) }));
	if (zoom.Count != 0) tree.Add("ZoomEffect", zoom);
	return tree;
}
var authoredSkill = UnitPrefabBuilder.Skill(SkillTree(null), SlotName.UnionBurstList, 0);
var authoredZoom = authoredSkill.ZoomEffect;
Check(authoredSkill.BlackoutEndWithMotion && authoredSkill.ForceCutinOff, "authored BlackoutEndWithMotion and ForceCutinOff flags");
Check(authoredZoom.Enable && authoredZoom.ConsiderScreenSize && authoredZoom.UseYBottom && authoredZoom.ZoomTarget == 3 && authoredZoom.StartEasingType == 2 && authoredZoom.EndEasingType == 26 && authoredZoom.BoneName == "Head"
	&& BitConverter.SingleToInt32Bits(authoredZoom.StartDelay) == int.MinValue && authoredZoom.OffsetY == -1.5f && authoredZoom.ZoomEffectList.Single().StartEasingType == 1 && authoredZoom.ZoomEffectList.Single().StartDuration == 2.9f,
	"zoom effect fields, enum values, nested list and negative zero");
Check(authoredSkill.ScaleChangersExtracted && authoredSkill.ScaleChangers.Select(s => (s.Time, s.Scale, s.Duration, s.Easing)).SequenceEqual([(0f, 0.3f, 0f, 2), (1.1f, 1f, 0.5f, 17)]), "ordered scale changers");
var reencoded = UnitPrefab.Parser.ParseFrom(PrefabSerialization.Encode(new UnitPrefab { Slots = { authoredSkill } })).Slots.Single();
Check(reencoded.BlackoutEndWithMotion && reencoded.ForceCutinOff, "BlackoutEndWithMotion and ForceCutinOff protobuf transport");
var missingBlackout = SkillTree(null); missingBlackout.Remove("BlackoutEndWithMotion");
Reject(() => UnitPrefabBuilder.Skill(missingBlackout, SlotName.UnionBurstList, 0), "missing BlackoutEndWithMotion");
var missingCutinOff = SkillTree(null); missingCutinOff.Remove("ForceCutinOff");
Reject(() => UnitPrefabBuilder.Skill(missingCutinOff, SlotName.UnionBurstList, 0), "missing ForceCutinOff");
Check(reencoded.SlowEffect.HasTo && reencoded.SlowEffect.To == 0.14f, "authored slow scale protobuf transport");
foreach (float target in new[] { 0f, -0.0f, 0.14f, 1f })
{
	var value = new SlowEffect { To = target };
	var slowDecoded = SlowEffect.Parser.ParseFrom(PrefabSerialization.Encode(value));
	Check(slowDecoded.HasTo && BitConverter.SingleToInt32Bits(slowDecoded.To) == BitConverter.SingleToInt32Bits(target), "slow target presence and Single bits");
}
var missingSlow = SkillTree(null); missingSlow.Node("SlowEffect").Remove("To");
Reject(() => UnitPrefabBuilder.Skill(missingSlow, SlotName.UnionBurstList, 0), "missing serialized slow target");
Check(reencoded.ZoomEffect.Equals(authoredZoom) && reencoded.ScaleChangers.SequenceEqual(authoredSkill.ScaleChangers), "zoom and scale changer protobuf transport");
Reject(() => UnitPrefabBuilder.Skill(SkillTree(new Tree()), SlotName.UnionBurstList, 0), "skill without serialized zoom effect");
AnimKitReader reader = new AnimKitReader([0x3f, 0x80, 0, 0, 1]);
Check(reader.Float() == 1 && reader.Bool(), "Spine big endian float and boolean");
Reject(() => reader.Byte(), "truncated Spine input");
Reject(() => new AnimKitReader([128, 128, 128, 128, 128]).Var(), "unterminated varint");
Reject(() => AnimKitBinary.Segments(new byte[32]), "bad CYSP magic");
var cysp = new byte[65]; "cysp"u8.CopyTo(cysp); BinaryPrimitives.WriteInt32LittleEndian(cysp.AsSpan(12), 1); BinaryPrimitives.WriteUInt64LittleEndian(cysp.AsSpan(40), 1);
Check(AnimKitBinary.Segments(cysp).Single() == (64, 1), "CYSP directory extent");
BinaryPrimitives.WriteUInt64LittleEndian(cysp.AsSpan(40), 2); Reject(() => AnimKitBinary.Segments(cysp), "CYSP size overflow");
AnimKitReader animationReader = new AnimKitReader([0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 230, 255, 255, 255, 15, 0]);
AnimKitAnimation drawAnimation = AnimKitAnimation.Read(animationReader);
Check(animationReader.Position == animationReader.Length && drawAnimation.Timelines.Single().DrawOffsets.SequenceEqual(new uint[] { 0, 4294967270 }), "uint32 draw offset transport");
{
	// One slot with an Attachment timeline (a null name, then "a"); one bone with a Rotate timeline (-0 with a bezier, then 90).
	byte[] F(float value) { var bytes = new byte[4]; BinaryPrimitives.WriteSingleBigEndian(bytes, value); return bytes; }
	byte[] authored = new byte[] { 1, 2, 1, 0, 2 }.Concat(F(0)).Append((byte)0).Concat(F(0.5f)).Concat(new byte[] { 2, (byte)'a' })
		.Concat(new byte[] { 1, 3, 1, 0, 2 }).Concat(F(0)).Concat(F(-0f)).Append((byte)2).Concat(F(0.25f)).Concat(F(0)).Concat(F(0.75f)).Concat(F(1))
		.Concat(F(1)).Concat(F(90)).Concat(new byte[6]).ToArray();
	var authoredReader = new AnimKitReader(authored); var animation = AnimKitAnimation.Read(authoredReader);
	Check(authoredReader.Position == authoredReader.Length && animation.Duration == 1 && Tree.Json(animation.Properties) == "[[\"Attachment\",2],[\"Rotate\",3]]", "animation extent, duration and property identities");
	var stored = SpineAnimation.Parser.ParseFrom(Lz4Proto.Unpack(Lz4Proto.Pack(Google.Protobuf.MessageExtensions.ToByteArray(Products.Animation(animation.Timelines, animation.Duration)))));
	Check(stored.FormatVersion == 2 && stored.Duration == 1 && stored.Entries.SequenceEqual([(int)SpineTimelineKind.Attachment, 2, 2, (int)SpineTimelineStorage.Message, (int)SpineTimelineKind.Rotate, 3, 2, (int)SpineTimelineStorage.Pose]), "animation format version, duration and timeline order");
	var names = SpineTimeline.Parser.ParseFrom(stored.MessageEntries.Single());
	Check(names.Kind == SpineTimelineKind.Attachment && names.Index == 2 && names.Names.SequenceEqual(new[] { "", "a" }) && names.NamesAbsent.SequenceEqual(new[] { true, false }) && names.CurveTypes.IsEmpty, "null attachment name stays distinct from an empty one");
	Check(stored.PoseFrames.SequenceEqual(new[] { 0f, -0f, 1f, 90f }) && BitConverter.SingleToInt32Bits(stored.PoseFrames[1]) == BitConverter.SingleToInt32Bits(-0f), "bone timeline frames keep time order and negative zero");
	Check(stored.PoseCurveTypes.ToByteArray().SequenceEqual(new byte[] { 2 }) && stored.PoseCurveParams.SequenceEqual(new[] { 0.25f, 0f, 0.75f, 1f }), "last frame has no curve; bezier parameters follow their frame");
	// A pose timeline the host reader would reject keeps its message, so the host rejects it where the frames are read.
	var shortRotate = new SpineTimeline { Kind = SpineTimelineKind.Rotate, Index = 1, Times = { 0f, 1f }, Values = { 1f } };
	var kept = Products.Animation([shortRotate], 1);
	Check(kept.Entries[3] == (int)SpineTimelineStorage.Message && kept.PoseFrames.Count == 0 && SpineTimeline.Parser.ParseFrom(kept.MessageEntries.Single()).Equals(shortRotate), "invalid pose frames stay a message");
	var colors = Products.Animation([new SpineTimeline { Kind = SpineTimelineKind.Color, Index = 4, Times = { 0f } }, new SpineTimeline { Kind = SpineTimelineKind.Color, Index = 5 }], 1);
	Check(colors.Entries.SequenceEqual([(int)SpineTimelineKind.Color, 4, 1, (int)SpineTimelineStorage.Identity, (int)SpineTimelineKind.Color, 5, 0, (int)SpineTimelineStorage.Message]), "render-only identities; a frameless color timeline stays a message");
	authored[18] = 9; Reject(() => AnimKitAnimation.Read(new AnimKitReader(authored)), "unknown curve type");
}
{
	JsonElement Json(string text) => Products.Json(text);
	var effect = Products.EffectAnimation(Json("[[\"Rotate\",3],[\"Deform\",0,1,\"a\"],[\"TwoColor\",2]]"), 0.5);
	Check(effect.Entries.SequenceEqual([(int)SpineTimelineKind.Rotate, 3, 0, (int)SpineTimelineStorage.Identity, (int)SpineTimelineKind.Deform, 0, 0, (int)SpineTimelineStorage.Message, (int)SpineTimelineKind.TwoColor, 2, 0, (int)SpineTimelineStorage.Identity])
		&& SpineTimeline.Parser.ParseFrom(effect.MessageEntries.Single()) is { DeformSlot: 1, DeformAttachment: "a" } && effect.Duration == 0.5, "effect property identities and Deform identity");
	Reject(() => Products.EffectAnimation(Json("[[\"Deform\",0,1,\"\"]]"), 0), "Deform without an attachment name");
	Reject(() => Products.EffectAnimation(Json("[[\"Unknown\",0]]"), 0), "unknown effect property");
	string Setup(string constraint, string attachment) => "{\"cysp_body_count\":1,\"bones\":[{\"name\":\"root\",\"parent\":-1,\"rotation\":0,\"x\":-0.0,\"y\":0,\"scaleX\":1,\"scaleY\":1,\"shearX\":0,\"shearY\":0,\"length\":0,\"transform_mode\":0}]," +
		"\"slots\":[{\"name\":\"s\",\"bone\":0,\"attachmentName\":null}],\"constraints\":[" + constraint + "],\"default_skin\":{\"name\":\"default\",\"slots\":[{\"slot_index\":0,\"attachments\":[" + attachment + "]}]},\"named_skins\":[null]}";
	const string path = "{\"kind\":\"Path\",\"name\":\"p\",\"order\":0,\"bones\":[0],\"target\":0,\"positionMode\":0,\"spacingMode\":1,\"rotateMode\":0,\"offsetRotation\":0,\"position\":2,\"spacing\":3,\"rotateMix\":1,\"translateMix\":1}";
	const string box = "{\"type\":\"BoundingBox\",\"name\":\"b\",\"key\":\"b\",\"bones\":null,\"vertex_count\":1,\"vertices\":[1,2]}";
	var setup = Products.Setup(Json(Setup(path, box)), true);
	Check(setup.CyspBodyCount == 1 && !setup.Slots[0].HasAttachmentName && setup.Constraints[0].Path.Spacing == 3 && setup.DefaultSkin.Slots[0].Attachments[0] is { Type: SpineAttachmentType.BoundingBox, Weighted: false, VertexCount: 1 }
		&& setup.NamedSkins.Count == 0 && BitConverter.SingleToInt32Bits(setup.Bones[0].X) == int.MinValue, "skeleton setup: null attachment name, constraint, unweighted box, skipped null skin, negative zero");
	Reject(() => Products.Setup(Json(Setup(path.Replace(",\"translateMix\":1", ""), box)), true), "incomplete path constraint fields");
	Reject(() => Products.Setup(Json(Setup(path.Replace("\"position\":2", "\"extra\":2"), box)), true), "unknown constraint field");
	Reject(() => Products.Setup(Json(Setup("", box.Replace("BoundingBox", "Sprite"))), true), "unknown attachment type");
	Reject(() => Products.Mix(Json("{\"defaultMix\":0,\"fromAnimation\":[\"a\"],\"toAnimation\":[],\"duration\":[0]}")), "mix arrays of different lengths");
	const string component = "{\"m_Enabled\":1,\"TweenerList\":[{\"m_FileID\":0,\"m_PathID\":5}],\"TweenRotList\":[],\"isCommon\":1,\"seType\":3";
	var parents = new System.Collections.Generic.Dictionary<long, long> { [1] = 0, [2] = 1, [3] = 2, [4] = 3 };
	var mesh = Sources.MeshRoots([4], parents, id => id != 2);
	Check(mesh.SetEquals([2, 3, 4]), "an inactive mesh ancestor is searched as a root, never from above");
	Check(Sources.MeshRoots([2, 4], parents, _ => true).SetEquals([1, 2, 3, 4]), "active mesh descendants propagate to both roots");
	var row = new EffectComponentRow("a/test", 3, 7, "SkillEffectCtrl", "fx_test", false, 0, [], [], [], component + "}");
	var v2 = (EffectComponent)EffectComponentRow.Effects([row], new System.Collections.Generic.HashSet<long> { 3 }, mesh).Single()[12]!;
	Check(v2 is { FormatVersion: 2, IgnoreUbSkip: true, HasSkinnedMesh: true }, "UB skip and mesh markers belong to the referenced prefab");
	var other = (EffectComponent)EffectComponentRow.Effects([row with { PathId = 1 }], new System.Collections.Generic.HashSet<long> { 3 }, mesh).Single()[12]!;
	Check(other is { FormatVersion: 2, IgnoreUbSkip: false, HasSkinnedMesh: false }, "sibling prefabs must not inherit markers");
	var legacyComponent = (EffectComponent)EffectComponentRow.Effects([row]).Single()[12]!;
	Check(legacyComponent.FormatVersion == 1, "unobserved components in legacy inputs cannot be stamped current");
	var plain = Products.Component("SkillEffectCtrl", Json(component + "}"));
	Check(plain is { Enabled: 1, IsCommon: 1, SeType: 3, TweenRotCount: 0, Firearm: null, Normal: null } && plain.Tweeners.Single().PathId == 5, "effect component base fields and absent blocks");
	Reject(() => Products.Component("FirearmCtrl", Json(component + ",\"HitDelay\":1}")), "partial effect component block");
	Check(Products.Component(Products.BoneTimeLineClass, Json("{}")).Enabled == 0, "a bone timeline component carries no fields");
	Reject(() => Products.Equipment(Json("{\"EffectType\":1,\"EffectType\":0}")), "duplicate equipment properties");
}

string scratch = Path.Combine(Path.GetTempPath(), "openpcr-prefab-tests-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(scratch);
try
{
	SchemaUpgradeTests.Run(scratch, Check, Reject);
	await MasterDataTests.Run(scratch, Check, Reject);
	string packedPath = Path.Combine(scratch, "packed.db"), rawPath = Path.Combine(scratch, "raw.db"), otherPath = Path.Combine(scratch, "other.db");
	var animationMessage = new SpineAnimation { FormatVersion = 2, Duration = 1 };
	using (var packed = new Database(packedPath))
	{
		var setup = new Rows("spine"); setup.AddRow("skeleton", 1, "fixture", new SkeletonSetup { FormatVersion = 1 }); packed.Write("spine", "fixture", setup);
		Reject(() => { var wrong = new Rows("spine"); wrong.AddRow("skeleton", 1, "fixture", 1); packed.Write("spine", "fixture", wrong); }, "lz4proto column requires a message");
		Check(packed.Keys("skeleton", "key").Count == 1, "a rejected value leaves the scope intact");
		var animations = new Rows("cysp"); animations.AddRow("animation", "spine_fixture_battle.cysp.unity3d", "idle", 0, animationMessage); animations.Pack("cysp");
		Check(animations["animation"][0][3] is PackedProto, "lz4proto message packed on the parsing side");
		packed.Write("cysp", "fixture", animations);
		Reject(() => { var wrong = new Rows("cysp"); wrong.AddRow("animation", "spine_fixture_battle.cysp.unity3d", "idle", 0, "[]"); packed.Write("cysp", "fixture", wrong); }, "lz4proto column requires a serialized message");
		Reject(() => { var wrong = new Rows("unit_spine"); wrong.AddRow("spine_asset", 1, 1, "fixture", new SpineMix()); packed.Write("unit_spine", "fixture", wrong); }, "bundle column requires a bundle name");
		using (var command = packed.Connection.CreateCommand())
		{
			command.CommandText = "SELECT typeof(timelines), timelines, b.name FROM animation JOIN bundle b USING(bundle_id)";
			using var values = command.ExecuteReader(); values.Read();
			Check(values.GetString(0) == "blob" && Lz4Proto.Unpack((byte[])values.GetValue(1)).AsSpan().SequenceEqual(Google.Protobuf.MessageExtensions.ToByteArray(animationMessage)) && values.GetString(2) == "spine_fixture_battle.cysp.unity3d", "lz4proto column stored as an LZ4 pickle; bundle stored by ID");
		}
		packed.Commit();
	}
	File.Copy(packedPath, rawPath); File.Copy(packedPath, otherPath);
	void SetTimelines(string target, byte[] value)
	{
		using var connection = new SqliteConnection("Data Source=" + target + ";Pooling=False");
		connection.Open(); using var command = connection.CreateCommand(); command.CommandText = "UPDATE animation SET timelines=$data"; command.Parameters.AddWithValue("$data", value); command.ExecuteNonQuery();
	}
	SetTimelines(rawPath, Google.Protobuf.MessageExtensions.ToByteArray(animationMessage));
	SetTimelines(otherPath, Lz4Proto.Pack(Google.Protobuf.MessageExtensions.ToByteArray(new SpineAnimation { FormatVersion = 2, Duration = 2 })));
	Check(DatabaseComparison.Compare(packedPath, packedPath) == 0, "comparison reads the compressed message");
	Check(DatabaseComparison.Compare(otherPath, packedPath) == 1, "a different compressed message differs");
	Check(DatabaseComparison.Compare(rawPath, packedPath) == 1, "an uncompressed message in an lz4proto column differs");
	string generatedManifest = Path.Combine(scratch, "generated.db");
	string Row(string name, int size) => name + ",0123456789abcdef0123456789abcdef,abcd0123456789ef,asset," + size + ",0";
	await ManifestBuilder.Build("123", generatedManifest, "https://fixture.invalid", url => Task.FromResult(url.EndsWith("manifest_assetmanifest", StringComparison.Ordinal) ? Row("manifest/child", 0) + "\n" + Row("a/repeated.unity3d", 1) : Row("a/repeated.unity3d", 2)));
	using (var connection = new SqliteConnection("Data Source=" + generatedManifest + ";Mode=ReadOnly;Pooling=False"))
	{
		connection.Open(); using var command = connection.CreateCommand(); command.CommandText = "SELECT size FROM manifest_entries WHERE url='a/repeated.unity3d'";
		Check((long)command.ExecuteScalar()! == 2, "manifest depth first overwrite");
		command.CommandText = "SELECT ver FROM manifest_meta"; Check((string)command.ExecuteScalar()! == "123", "explicit manifest version metadata");
	}
	// Each listing has a *_s twin without MD5s; whichever is read first, the row with the MD5 is the one kept.
	string Short(string name, int size) => name + ",abcd0123456789ef,asset," + size + ",";
	foreach (string order in new[] { "manifest/x\nmanifest/x_s", "manifest/x_s\nmanifest/x" })
	{
		string listing = string.Join('\n', order.Split('\n').Select(name => Row(name, 0)));
		await ManifestBuilder.Build("124", generatedManifest, "https://fixture.invalid", url => Task.FromResult(url.EndsWith("manifest_assetmanifest", StringComparison.Ordinal) ? listing : url.EndsWith("_s", StringComparison.Ordinal) ? Short("a/twin.unity3d", 7) : Row("a/twin.unity3d", 7)));
		using var connection = new SqliteConnection("Data Source=" + generatedManifest + ";Mode=ReadOnly;Pooling=False");
		connection.Open(); using var command = connection.CreateCommand(); command.CommandText = "SELECT md5||'/'||parent_url FROM manifest_entries WHERE url='a/twin.unity3d'";
		Check((string)command.ExecuteScalar()! == "0123456789abcdef0123456789abcdef/manifest/x", "short listing does not displace the MD5 row: " + order);
	}
	try { await ManifestBuilder.Build("124", generatedManifest, "https://fixture.invalid", url => Task.FromResult(url.EndsWith("manifest_assetmanifest", StringComparison.Ordinal) ? Row("manifest/x_s", 0) : Short("a/only-short.unity3d", 7))); throw new Exception("Accepted a bundle without an MD5"); }
	catch (InvalidDataException) { assertions++; }
	await ManifestBuilder.Build("123", generatedManifest, "https://fixture.invalid", url => Task.FromResult(url.EndsWith("manifest_assetmanifest", StringComparison.Ordinal) ? Row("manifest/child", 0) + "\n" + Row("a/repeated.unity3d", 1) : Row("a/repeated.unity3d", 2)));
	byte[] manifestDigest = SHA256.HashData(File.ReadAllBytes(generatedManifest));
	try { await ManifestBuilder.Build("123", generatedManifest, "https://fixture.invalid", _ => Task.FromResult(Row("manifest/manifest_assetmanifest", 0))); throw new Exception("Accepted manifest cycle"); }
	catch (InvalidDataException) { assertions++; }
	Check(SHA256.HashData(File.ReadAllBytes(generatedManifest)).SequenceEqual(manifestDigest), "failed manifest refresh preserves existing file");
	Reject(() => { using var unknown = new Database(generatedManifest); }, "existing database without prefab deployment metadata");
	string root = Path.Combine(scratch, "deployment"), databasePath = OpenPCR.PrefabExtractor.Program.DatabasePath(root, "1");
	Check(databasePath == Path.Combine(root, "prefab_1.db"), "the database sits where the host opens it");
	Check(await OpenPCR.PrefabExtractor.Program.Main(["status", "--resources", root, "--version", "1"]) == 1, "status reports an absent database");
	Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
	using (var database = new Database(databasePath))
	{
		Check(database.Keys("prefab_meta", "value").SequenceEqual(new[] { "12", "6000.0.58f2" }), "Host schema/unity deployment metadata");
		Reject(database.RequireComplete, "a complete database needs its required tables");
		var rows = new Rows("circle_effect"); rows.AddRow("circle_effect_child", "bundle", "name", 0, -0.0, 1.25);
		database.Write("circle_effect", "bundle", rows);
		Check(database.Keys("circle_effect_child", "prefab_name").Count == 1, "insert scope");
		using (var command = database.Connection.CreateCommand())
		{
			command.CommandText = "SELECT hex(local_position_x),hex(start_pitch) FROM circle_effect_child";
			using var values = command.ExecuteReader(); values.Read(); Check(values.GetString(0) == "00000080" && values.GetString(1) == "0000A03F", "f32 width, byte order and negative zero");
		}
		rows["circle_effect_child"].Add(rows["circle_effect_child"][0]); Reject(() => database.Write("circle_effect", "bundle", rows), "duplicate output identities");
		Check(database.Keys("circle_effect_child", "prefab_name").Count == 1, "duplicate rejected before deletion");
		database.Write("circle_effect", "bundle", new Rows("circle_effect"));
		Check(database.Keys("circle_effect_child", "prefab_name").Count == 0, "successful empty scope removes stale rows");
		rows = new Rows("battle_manager"); rows.AddRow("battle_manager_transform", -9007199254740993L, "name", 1, -0.0, null); database.Write("battle_manager", "bdl_battlemanager.unity3d", rows);
		using (var command = database.Connection.CreateCommand())
		{
			command.CommandText = "SELECT path_id,hex(local_scale_x),father_path_id IS NULL FROM battle_manager_transform";
			using var values = command.ExecuteReader(); values.Read(); Check(values.GetInt64(0) == -9007199254740993L && values.GetString(1) == "0000000000000080" && values.GetInt64(2) == 1, "full PPtr identity, f64 bits and a null parent");
		}
		database.SetMeta(Database.ResourceVersion, "1");
		database.Commit();
	}
	string manifest = Path.Combine(scratch, "manifest_1.db"), bundles = Path.Combine(scratch, "bundles"); Directory.CreateDirectory(bundles);
	byte[] corrupt = [0, 1, 2, 3];
	using (var connection = new SqliteConnection("Data Source=" + manifest + ";Pooling=False"))
	{
		connection.Open(); using var command = connection.CreateCommand();
		command.CommandText = "CREATE TABLE manifest_entries(url TEXT,category TEXT,pool_key TEXT,md5 TEXT,size INTEGER,kind TEXT); INSERT INTO manifest_entries VALUES('a/all_battleunitprefab_100101.unity3d','AssetBundles/Android','abcd',$md5,4,'asset');";
		command.Parameters.AddWithValue("$md5", Convert.ToHexStringLower(MD5.HashData(corrupt))); command.ExecuteNonQuery();
		command.CommandText = "INSERT INTO manifest_entries VALUES('a/spine_sdnormal_106361.unity3d','AssetBundles/Android','abcd',$md5,4,'asset'),('a/spine_sdshadow_106361.unity3d','AssetBundles/Android','abcd',$md5,4,'asset');";
		command.ExecuteNonQuery();
		command.CommandText = "INSERT INTO manifest_entries VALUES('a/spine_sdmodechange_118631_1.unity3d','AssetBundles/Android','abcd',$md5,4,'asset'),('a/spine_sdshadowmodechange_118631_1.unity3d','AssetBundles/Android','abcd',$md5,4,'asset');";
		command.ExecuteNonQuery();
	}
	byte[] original = SHA256.HashData(File.ReadAllBytes(databasePath));
	Check(Sources.Keys("unit_spine", new Resources(manifest, bundles, null), null!).SequenceEqual(["106361", "shadow_106361"]), "manifest discovery retains distinct normal/shadow keys");
	var modeKeys = Sources.Keys("mode_spine", new Resources(manifest, bundles, null), null!).ToArray();
	Check(modeKeys.SequenceEqual(["118631", "shadow_118631"]) && modeKeys.SelectMany(key => Sources.BundleNames("mode_spine", key, null))
		.SequenceEqual(["spine_sdmodechange_118631_1.unity3d", "spine_sdshadowmodechange_118631_1.unity3d"]), "mode change discovery and resolution preserve shadow identity");
	string[] shadowCli = ["extract", "--resources", root, "--version", "1", "--cache", scratch, "--bundles", bundles, "--source", "unit_spine", "--keys", "shadow_106361"];
	Check(await OpenPCR.PrefabExtractor.Program.Main(shadowCli) == 1, "missing offline shadow bundle fails");
	File.WriteAllBytes(Path.Combine(bundles, "spine_sdshadow_106361.unity3d"), corrupt);
	Check(await OpenPCR.PrefabExtractor.Program.Main(shadowCli) == 1, "malformed shadow bundle fails");
	Check(SHA256.HashData(File.ReadAllBytes(databasePath)).SequenceEqual(original), "failed shadow extraction preserves the published output");
	string[] cli = ["extract", "--resources", root, "--version", "1", "--cache", scratch, "--bundles", bundles, "--source", "unit_prefab", "--keys", "100101"];
	Check(await OpenPCR.PrefabExtractor.Program.Main(cli) == 1, "missing offline bundle fails");
	Check(SHA256.HashData(File.ReadAllBytes(databasePath)).SequenceEqual(original), "failed extraction preserves published output");
	File.WriteAllBytes(Path.Combine(bundles, "all_battleunitprefab_100101.unity3d"), [1, 2, 3, 4]);
	Check(await OpenPCR.PrefabExtractor.Program.Main(cli) == 1, "bad MD5 fails");
	File.WriteAllBytes(Path.Combine(bundles, "all_battleunitprefab_100101.unity3d"), corrupt);
	Check(await OpenPCR.PrefabExtractor.Program.Main(cli) == 1, "malformed Unity bundle fails");
	Check(SHA256.HashData(File.ReadAllBytes(databasePath)).SequenceEqual(original), "parse failure preserves published output");
	Check(!Directory.EnumerateFiles(scratch, "*.part", SearchOption.AllDirectories).Any(), "temporary outputs removed on failure");
	Check(await OpenPCR.PrefabExtractor.Program.Main(["status", "--resources", root, "--version", "1"]) == 0, "status accepts a database of this build's schema and matching version");
	// sync: recorded scope sources against a manifest.
	string md5 = Convert.ToHexStringLower(MD5.HashData(corrupt));
	BundleEntry Recorded(string name) => new(name, "AssetBundles/Android", "abcd", md5, 4);
	// An unchanged manifest does not make the old component format usable.
	const string effectBundle = "all_battleunitprefab_100101.unity3d";
	const string effectKey = "a/" + effectBundle;
	foreach (bool current in new[] { false, true })
	{
		using (var database = new Database(databasePath))
		{
			var effect = new EffectComponentRow(effectKey, 1, 0, Products.BoneTimeLineClass, "test", false, 0,
				new byte[sizeof(double)], new byte[sizeof(double)], new byte[sizeof(double)], "{}");
			var markers = current ? new System.Collections.Generic.HashSet<long>() : null;
			var rows = new Rows("skill_effect");
			rows.AddRow("effect", EffectComponentRow.Effects([effect], markers, markers).Single());
			rows.Bundles.Add(Recorded(effectBundle));
			database.Write("skill_effect", effectKey, rows);
			var refresh = database.PlanUpdate("skill_effect", [effectKey], new Resources(manifest, bundles, null));
			Check(current ? refresh.Changed.Count == 0 : refresh.Changed.SequenceEqual([effectKey]), "sync must refresh exactly the outdated component format");
			database.Commit();
		}
		Check(await OpenPCR.PrefabExtractor.Program.Main(["status", "--resources", root, "--version", "1"]) == (current ? 0 : 1),
			"status must reject outdated effects even when schema and version match");
	}
	string updateRoot = Path.Combine(scratch, "update"), updatePath = OpenPCR.PrefabExtractor.Program.DatabasePath(updateRoot, "1");
	Directory.CreateDirectory(Path.GetDirectoryName(updatePath)!);
	using (var database = new Database(updatePath))
	{
		foreach (var (key, bundle) in new[] { ("106361", "spine_sdnormal_106361.unity3d"), ("shadow_106361", "spine_sdshadow_106361.unity3d"), ("999999", "spine_sdnormal_999999.unity3d") })
		{
			var rows = new Rows("unit_spine"); rows.AddRow("spine_asset", bundle, key.StartsWith("shadow_", StringComparison.Ordinal) ? 2 : 1, key, new SpineMix { FormatVersion = 1 }); rows.Bundles.Add(Recorded(bundle)); database.Write("unit_spine", key, rows);
		}
		var replaced = new Rows("unit_spine"); replaced.AddRow("spine_asset", "spine_sdnormal_999999.unity3d", 1, "999999", new SpineMix { FormatVersion = 1 }); replaced.Bundles.Add(Recorded("spine_sdnormal_999999.unity3d")); database.Write("unit_spine", "999999", replaced);
		Check(database.SourceBundles("unit_spine").Select(p => (p.Key, p.Value.Count)).SequenceEqual([("106361", 1), ("999999", 1), ("shadow_106361", 1)]), "source_bundle replaces each scope's records");
		var resources = new Resources(manifest, bundles, null);
		var plan = Update.For("unit_spine", ["106361", "shadow_106361", "777777"], database.SourceBundles("unit_spine"), resources);
		Check(plan.Changed.SequenceEqual(["777777"]) && plan.Removed.SequenceEqual(["999999"]), "update plan: unrecorded key changes, vanished key removed, matching records unchanged");
		var drifted = database.SourceBundles("unit_spine"); drifted["106361"] = [Recorded("spine_sdnormal_106361.unity3d") with { Md5 = new string('0', 32) }];
		drifted["shadow_106361"] = [Recorded("spine_sdshadow_106361.unity3d") with { Size = 5 }];
		Check(Update.For("unit_spine", ["106361", "shadow_106361"], drifted, resources).Changed.Count == 2, "update plan: MD5 or size drift changes the scope");
		Check(Update.For("unit_spine", ["106361"], new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<BundleEntry>> { ["106361"] = [Recorded("spine_sdshadow_106361.unity3d")] }, resources).Changed.Count == 1, "update plan: a named input missing from the records changes the scope");
		database.SetMeta(Database.ResourceVersion, "202601010000");
		database.Commit();
	}
	// The cached manifest of version 1 is scratch/manifest_1.db; no server is named.
	string[] updateCli = ["sync", "--resources", updateRoot, "--version", "1", "--cache", scratch, "--source", "unit_spine"];
	Check(await OpenPCR.PrefabExtractor.Program.Main(updateCli) == 0, "sync with unchanged records reads no bundle and succeeds");
	using (var check = new Database(updatePath))
	{
		Check(check.Keys("spine_asset", "skin_key").SequenceEqual(["106361", "shadow_106361"]) && !check.SourceBundles("unit_spine").ContainsKey("999999"), "sync removes the scope of a vanished key");
		Check(check.Meta(Database.ResourceVersion) == null, "a partial sync from another manifest drops the recorded resource version");
	}
	Check(await OpenPCR.PrefabExtractor.Program.Main(["status", "--resources", updateRoot, "--version", "1"]) == 1, "status rejects a database whose recorded resource_version is missing or mismatched");
	byte[] settled = SHA256.HashData(File.ReadAllBytes(updatePath));
	Check(await OpenPCR.PrefabExtractor.Program.Main(updateCli) == 0 && SHA256.HashData(File.ReadAllBytes(updatePath)).SequenceEqual(settled), "a sync with nothing to do leaves the database file as it is");
	Check(await OpenPCR.PrefabExtractor.Program.Main(["sync", "--resources", updateRoot, "--version", "7", "--cache", scratch, "--source", "unit_spine"]) == 1, "a version without a cached manifest needs a server");
	Check(await OpenPCR.PrefabExtractor.Program.Main(["sync", "--resources", updateRoot, "--manifest", manifest, "--bundles", bundles]) == 1, "a complete sync needs a manifest that records its version");
	string versioned = Path.Combine(scratch, "manifest_5.db"); File.Copy(manifest, versioned);
	using (var connection = new SqliteConnection("Data Source=" + versioned + ";Pooling=False"))
	{
		connection.Open(); using var command = connection.CreateCommand(); command.CommandText = "CREATE TABLE manifest_meta(ver TEXT); INSERT INTO manifest_meta VALUES('5')"; command.ExecuteNonQuery();
	}
	Check(new Resources(versioned, bundles, null).Version == "5" && new Resources(manifest, bundles, null).Version == null, "the manifest's recorded version");
	string updatePath5 = OpenPCR.PrefabExtractor.Program.DatabasePath(updateRoot, "5");
	File.Copy(updatePath, updatePath5);
	using (var database = new Database(updatePath5)) { database.SetMeta(Database.ResourceVersion, "5"); database.Commit(); }
	Check(await OpenPCR.PrefabExtractor.Program.Main(["sync", "--resources", updateRoot, "--version", "5", "--cache", scratch, "--source", "unit_spine"]) == 0, "partial sync from the recorded version");
	using (var check = new Database(updatePath5)) Check(check.Meta(Database.ResourceVersion) == "5", "a partial sync from the recorded version keeps the record");
	string absentRoot = Path.Combine(scratch, "absent");
	Check(await OpenPCR.PrefabExtractor.Program.Main(["sync", "--resources", absentRoot, "--manifest", versioned, "--bundles", bundles, "--source", "unit_spine"]) == 1 && !File.Exists(OpenPCR.PrefabExtractor.Program.DatabasePath(absentRoot, "5")), "a failed first sync publishes no database");
	string changedManifest = Path.Combine(scratch, "manifest_2.db"); File.Copy(versioned, changedManifest);
	using (var connection = new SqliteConnection("Data Source=" + changedManifest + ";Pooling=False"))
	{
		connection.Open(); using var command = connection.CreateCommand(); command.CommandText = "UPDATE manifest_meta SET ver='5'; UPDATE manifest_entries SET md5='" + new string('0', 32) + "' WHERE url='a/spine_sdnormal_106361.unity3d'"; command.ExecuteNonQuery();
	}
	byte[] updated = SHA256.HashData(File.ReadAllBytes(updatePath5));
	Check(await OpenPCR.PrefabExtractor.Program.Main(["sync", "--resources", updateRoot, "--manifest", changedManifest, "--bundles", bundles, "--source", "unit_spine"]) == 1, "sync re-extracts a scope whose bundle changed");
	Check(SHA256.HashData(File.ReadAllBytes(updatePath5)).SequenceEqual(updated), "failed sync preserves the published output");
	using (var connection = new SqliteConnection("Data Source=" + databasePath + ";Pooling=False"))
	{
		connection.Open(); using var command = connection.CreateCommand(); command.CommandText = "UPDATE prefab_meta SET value='6' WHERE key='schema_version'"; command.ExecuteNonQuery();
	}
	Reject(() => { using var incompatible = new Database(databasePath); }, "incompatible existing deployment schema");
	Check(await OpenPCR.PrefabExtractor.Program.Main(["status", "--resources", root, "--version", "1"]) == 1, "status rejects a schema this build cannot read");
}
finally { Directory.Delete(scratch, true); }
Console.WriteLine("Prefab extractor tests: " + assertions + " assertions passed");
