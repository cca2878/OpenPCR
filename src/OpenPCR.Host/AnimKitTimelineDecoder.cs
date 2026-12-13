using global::OpenPCR.AnimKit;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using Pcr.Prefab;

namespace OpenPCR.Host;

/// <summary>
/// Reads extracted SpineAnimation blobs without materializing every timeline message. Render-only timelines
/// keep their identity without frame arrays, and kept Rotate／Translate／Scale／Shear frames are written from the
/// packed fields. Other kinds, and every encoding the scan does not fully validate, go through the standard
/// parser and <see cref="BuildTimeline"/>, so results and failures match <see cref="ReadAnimation"/>.
/// </summary>
internal sealed partial class AnimKitInputs
{
	private static ExposedList<Timeline> ReadTimelines(object value, SkeletonData data, (bool[] Bones, bool[] Slots) keep)
	{
		byte[] buffer;
		using (var zlib = new System.IO.Compression.ZLibStream(new MemoryStream(value as byte[] ?? throw new InvalidDataException("Prefab timeline column must be a zlib blob.")), System.IO.Compression.CompressionMode.Decompress))
		using (var inflated = new MemoryStream()) { zlib.CopyTo(inflated); buffer = inflated.ToArray(); }
		var scanned = Scan(buffer);
		if (scanned is null)
		{
			var animation = SpineAnimation.Parser.ParseFrom(buffer);
			if (animation.FormatVersion != 1) throw new InvalidDataException("Unsupported spine animation format version: " + animation.FormatVersion);
			return ReadAnimation(animation, data, keep);
		}
		var result = new ExposedList<Timeline>();
		foreach (var item in scanned)
			result.Add(Direct(buffer, item, keep) ?? BuildTimeline(SpineTimeline.Parser.ParseFrom(buffer, item.Offset, item.Length), data, keep));
		return result;
	}

	private struct Field { public int Offset, Length, Seen; }
	private sealed class EncodedTimeline
	{
		public int Offset, Length;
		public long Kind, Index;
		public int KindSeen, IndexSeen;
		public Field Times, CurveTypes, CurveParams, Values;
		/// <summary>A field the direct reader does not decode.</summary>
		public bool Other;
	}

	private static bool Varint(byte[] buffer, ref int position, int end, out ulong value)
	{
		value = 0;
		for (int shift = 0; shift < 64; shift += 7)
		{
			if (position >= end) return false;
			byte next = buffer[position++];
			value |= (ulong)(next & 0x7F) << shift;
			if ((next & 0x80) == 0) return true;
		}
		return false;
	}

	/// <summary>Validates the whole message before any timeline is built; null selects the standard parser.</summary>
	private static List<EncodedTimeline>? Scan(byte[] buffer)
	{
		int position = 0, end = buffer.Length; ulong version = 0; var timelines = new List<EncodedTimeline>();
		while (position < end)
		{
			if (!Varint(buffer, ref position, end, out ulong tag)) return null;
			ulong field = tag >> 3, wire = tag & 7;
			if (field == 1 && wire == 0) { if (!Varint(buffer, ref position, end, out version)) return null; }
			else if (field == 2 && wire == 2)
			{
				if (!Varint(buffer, ref position, end, out ulong length) || length > (ulong)(end - position)) return null;
				var timeline = ScanTimeline(buffer, position, (int)length);
				if (timeline is null) return null;
				timelines.Add(timeline); position += (int)length;
			}
			else return null;
		}
		return (uint)version == 1 ? timelines : null;
	}

	private static EncodedTimeline? ScanTimeline(byte[] buffer, int offset, int length)
	{
		var timeline = new EncodedTimeline { Offset = offset, Length = length };
		int position = offset, end = offset + length;
		while (position < end)
		{
			if (!Varint(buffer, ref position, end, out ulong tag)) return null;
			ulong field = tag >> 3, wire = tag & 7;
			switch (field)
			{
				case 1 or 2 or 11 when wire == 0:
					if (!Varint(buffer, ref position, end, out ulong value)) return null;
					if (field == 1) { timeline.Kind = (long)value; timeline.KindSeen++; }
					else if (field == 2) { timeline.Index = (long)value; timeline.IndexSeen++; }
					else timeline.Other = true;
					break;
				case >= 3 and <= 15 when field != 11 && wire == 2:
					{
						if (!Varint(buffer, ref position, end, out ulong size) || size > (ulong)(end - position)) return null;
						int start = position, stop = position + (int)size;
						// Packed fixed-width fields must be whole, packed varints must end exactly, and strings must be UTF-8.
						if (field is 3 or 5 or 6 or 7 or 14 && size % 4 != 0) return null;
						if (field is 8 or 10 or 13 or 15) { int next = start; while (next < stop) if (!Varint(buffer, ref next, stop, out _)) return null; }
						if (field is 9 or 12 && !System.Text.Unicode.Utf8.IsValid(buffer.AsSpan(start, (int)size))) return null;
						position = stop;
						if (field is 3 or 4 or 5 or 6)
						{
							ref Field target = ref field == 3 ? ref timeline.Times : ref field == 4 ? ref timeline.CurveTypes : ref field == 5 ? ref timeline.CurveParams : ref timeline.Values;
							target.Offset = start; target.Length = (int)size; target.Seen++;
						}
						else timeline.Other = true;
						break;
					}
				// Unpacked repeated scalars and unknown fields or wire types use the standard parser for the whole message.
				default: return null;
			}
		}
		return timeline;
	}

	private static float Float(byte[] buffer, int offset) => BinaryPrimitives.ReadSingleLittleEndian(buffer.AsSpan(offset, 4));

	/// <summary>The timeline BuildTimeline would produce, or null when it must be parsed.</summary>
	private static Timeline? Direct(byte[] buffer, EncodedTimeline input, (bool[] Bones, bool[] Slots) keep)
	{
		if (input.KindSeen > 1 || input.IndexSeen > 1 || input.Times.Seen > 1 || input.CurveTypes.Seen > 1 || input.CurveParams.Seen > 1 || input.Values.Seen > 1) return null;
		var kind = (SpineTimelineKind)(int)input.Kind; int index = (int)input.Index, count = input.Times.Length / 4;
		bool pose = kind is SpineTimelineKind.Rotate or SpineTimelineKind.Translate or SpineTimelineKind.Scale or SpineTimelineKind.Shear;
		// PropertyId does not depend on the frame count; a count of 0 keeps the constructor failure.
		int identityFrames = count > 0 ? 1 : count;
		if (pose || kind == SpineTimelineKind.Attachment)
		{
			var mask = pose ? keep.Bones : keep.Slots;
			if ((uint)index >= (uint)mask.Length) return null;
			if (!mask[index])
				return kind switch
				{
					SpineTimelineKind.Attachment => new RenderAttachments(count, index),
					SpineTimelineKind.Rotate => new PropertyOnly(new RotateTimeline(identityFrames, index).PropertyId),
					SpineTimelineKind.Translate => new PropertyOnly(new TranslateTimeline(identityFrames, index).PropertyId),
					SpineTimelineKind.Scale => new PropertyOnly(new ScaleTimeline(identityFrames, index).PropertyId),
					_ => new PropertyOnly(new ShearTimeline(identityFrames, index).PropertyId),
				};
		}
		if (kind == SpineTimelineKind.Color) return new PropertyOnly(new ColorTimeline(identityFrames, index).PropertyId);
		if (kind == SpineTimelineKind.TwoColor) return new PropertyOnly(new TwoColorTimeline(identityFrames, index).PropertyId);
		if (kind == SpineTimelineKind.DrawOrder) return new RenderDrawOrder(count);
		if (input.Other || !pose || count <= 0) return null;
		// Kept frames: any input BuildTimeline would reject is parsed so it fails there.
		int width = kind == SpineTimelineKind.Rotate ? 1 : 2;
		if (input.Values.Length / 4 != count * width || input.CurveTypes.Length != count - 1) return null;
		int curves = 0;
		for (int i = 0; i < input.CurveTypes.Length; i++)
		{
			byte curveType = buffer[input.CurveTypes.Offset + i];
			if (curveType == 2) curves++;
			else if (curveType > 2) return null;
		}
		if (input.CurveParams.Length / 4 < curves * 4) return null;
		// Scale and Shear derive from TranslateTimeline and are written as two-value frames with scale 1.
		float scale = kind == SpineTimelineKind.Translate ? 0.5f : 1f;
		CurveTimeline timeline = kind switch
		{
			SpineTimelineKind.Rotate => new RotateTimeline(count, index),
			SpineTimelineKind.Translate => new TranslateTimeline(count, index),
			SpineTimelineKind.Scale => new ScaleTimeline(count, index),
			_ => new ShearTimeline(count, index),
		};
		int times = input.Times.Offset, values = input.Values.Offset, curveTypes = input.CurveTypes.Offset, parameter = input.CurveParams.Offset;
		for (int i = 0; i < count; i++)
		{
			float time = Float(buffer, times + i * 4); int frame = values + i * width * 4;
			if (timeline is RotateTimeline rotate) rotate.SetFrame(i, time, Float(buffer, frame) * scale);
			else ((TranslateTimeline)timeline).SetFrame(i, time, Float(buffer, frame) * scale, Float(buffer, frame + 4) * scale);
			if (i < count - 1)
			{
				int curveType = buffer[curveTypes + i];
				if (curveType == 1) timeline.SetStepped(i);
				else if (curveType == 2) { timeline.SetCurve(i, Float(buffer, parameter), Float(buffer, parameter + 4), Float(buffer, parameter + 8), Float(buffer, parameter + 12)); parameter += 16; }
			}
		}
		return timeline;
	}
}
