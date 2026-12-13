using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace OpenPCR.PrefabExtractor;

internal static class DatabaseComparison
{
	public static int Compare(string actualPath, string expectedPath)
	{
		using var actual = Open(actualPath); using var expected = Open(expectedPath);
		long checkedRows = 0, differences = 0;
		foreach (var table in Table.All)
		{
			using var a = actual.CreateCommand(); using var b = expected.CreateCommand();
			string sql = "SELECT " + string.Join(",", table.Columns.Select(c => Table.Quote(c.Name))) + " FROM " + Table.Quote(table.Name) + " ORDER BY " + string.Join(",", table.PrimaryKey.Select(Table.Quote));
			a.CommandText = sql; b.CommandText = sql; using var ar = a.ExecuteReader(); using var br = b.ExecuteReader();
			long rows = 0, failed = 0;
			bool hasA = ar.Read(), hasB = br.Read();
			int[] keys = table.PrimaryKey.Select(name => Array.FindIndex(table.Columns, c => c.Name == name)).ToArray();
			while (hasA || hasB)
			{
				rows++; int order = hasA ? (hasB ? 0 : -1) : 1;
				if (hasA && hasB)
					foreach (int key in keys)
					{
						object av = ar.GetValue(key), bv = br.GetValue(key);
						order = av is string astr && bv is string bstr ? string.CompareOrdinal(astr, bstr) : ((IComparable)av).CompareTo(bv);
						if (order != 0) break;
					}
				if (order != 0)
				{
					if (differences + failed < 10) Console.Error.WriteLine(table.Name + ": key missing from " + (order < 0 ? "reference" : "extraction"));
					failed++;
					if (order < 0) hasA = ar.Read(); else hasB = br.Read();
					continue;
				}
				for (int i = 0; i < table.Columns.Length; i++)
				{
					object av = ar.GetValue(i), bv = br.GetValue(i);
					bool equal = av is byte[] ab && bv is byte[] bb ? ab.AsSpan().SequenceEqual(bb) : Equals(av, bv);
					if (table.Columns[i].Kind == "lz4proto")
						equal = av is byte[] amessage && bv is byte[] bmessage && Lz4Proto.Unpack(amessage).AsSpan().SequenceEqual(Lz4Proto.Unpack(bmessage));
					if (equal) continue;
					if (differences + failed < 10) Console.Error.WriteLine(table.Name + " row " + rows + " column " + table.Columns[i].Name + " differs");
					failed++; break;
				}
				hasA = ar.Read(); hasB = br.Read();
			}
			checkedRows += rows; differences += failed; Console.WriteLine(table.Name + ": " + rows + " rows, " + failed + " differences");
		}
		if (checkedRows == 0) throw new InvalidDataException("Comparison denominator is zero");
		Console.WriteLine("Compared " + checkedRows + " rows; differences=" + differences); return differences == 0 ? 0 : 1;
	}
	private static SqliteConnection Open(string path)
	{
		var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()); connection.Open(); return connection;
	}
}
