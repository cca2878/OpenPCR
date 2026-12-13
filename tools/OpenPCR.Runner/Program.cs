using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenPCR.Host;

const string usage = """
OpenPCR.Runner - runs openpcr-battle/v2 requests.
  run --resources <root> --request <battle.json> --max-engine-frames <int> [--csv-dir <directory>] [--clock <clock.json>]
      Runs every battle of the request; stdout is the openpcr-battle-result/v2 result, stderr the progress.
      --csv-dir writes battle-<index>.csv for each battle.
      Exit 0 = completed, 1 = failed, 3 = a battle used up its frame budget.
  worker
      JSON Lines on stdin/stdout.
  schema --write|--check <directory>
      JSON Schemas of the request and clock documents.
Exit 2 = the command line is not valid.
""";
if (args.Length == 0) { Console.Error.WriteLine(usage); return 2; }
if (args[0] == "help" || args.Contains("--help")) { Console.WriteLine(usage); return 0; }
if (args.Length == 1 && args[0] == "worker") return InteractiveWorker.Serve();
if (args[0] == "run") return Run(args[1..]);
if (args.Length == 3 && args[0] == "schema" && args[1] is "--write" or "--check") return Schemas(args[1] == "--write", args[2]);
return Invalid(args[0] is "worker" or "schema" ? "Unexpected arguments for " + args[0] : "Unknown command: " + args[0]);

static int Invalid(string message)
{
	Console.Error.WriteLine(message + "\nRun OpenPCR.Runner --help for the commands and their options.");
	return 2;
}

static int Run(string[] args)
{
	var values = new Dictionary<string, string>();
	for (int i = 0; i < args.Length; i += 2)
		if (i + 1 >= args.Length || args[i] is not ("--resources" or "--request" or "--max-engine-frames" or "--csv-dir" or "--clock") || !values.TryAdd(args[i], args[i + 1]))
			return Invalid("Unknown, repeated or incomplete option: " + args[i]);
	foreach (string name in new[] { "--resources", "--request", "--max-engine-frames" })
		if (!values.ContainsKey(name)) return Invalid("Required option: " + name);
	if (!int.TryParse(values["--max-engine-frames"], NumberStyles.None, CultureInfo.InvariantCulture, out int frames)) return Invalid("--max-engine-frames takes a whole number");
	try
	{
		var request = BattleRequest.Read(values["--request"]);
		var options = new BattleRunOptions(values["--resources"], frames);
		var clock = values.TryGetValue("--clock", out var clockPath) ? BattleClockInput.Read(clockPath).Prepare() : null;
		var result = BattleRunner.Run(request, options, progress => Console.Error.WriteLine(JsonSerializer.Serialize(progress)), clock);
		if (values.TryGetValue("--csv-dir", out var directory))
		{
			Directory.CreateDirectory(directory);
			foreach (var battle in result.Battles)
				File.WriteAllText(Path.Combine(directory, "battle-" + battle.Index.ToString(CultureInfo.InvariantCulture) + ".csv"), battle.Battle.Csv);
		}
		Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { IncludeFields = true, WriteIndented = true }));
		return result.Completed ? 0 : 3;
	}
	// A rejected request or deployment is explained by its message. Anything else is a defect and keeps its stack trace.
	catch (Exception exception) when (exception is InvalidDataException or NotSupportedException or ArgumentException or IOException or JsonException or UnauthorizedAccessException or System.Data.Common.DbException)
	{
		Console.Error.WriteLine(exception.Message); return 1;
	}
	catch (Exception exception) { Console.Error.WriteLine(exception); return 1; }
}

static int Schemas(bool write, string directory)
{
	var options = new JsonSerializerOptions { WriteIndented = true };
	int stale = 0;
	if (write) Directory.CreateDirectory(directory);
	foreach (var (name, schema) in InputSchemas.Export())
	{
		string path = Path.Combine(directory, name), text = schema.ToJsonString(options) + "\n";
		if (write) File.WriteAllText(path, text);
		else if (!File.Exists(path) || File.ReadAllText(path) != text) { stale++; Console.Error.WriteLine("Schema differs from the code: " + path); }
	}
	if (!write && Directory.Exists(directory))
		foreach (string path in Directory.GetFiles(directory, "*.schema.json").Where(path => !InputSchemas.Export().ContainsKey(Path.GetFileName(path))))
		{ stale++; Console.Error.WriteLine("Schema file has no source: " + path); }
	return stale == 0 ? 0 : 1;
}
