#:package Npgsql@10.0.3
// Runs the SQL statements of a file, separated by a line with ";;", against the measurement database and prints every row and the time.
// Usage: dotnet run sql.cs <file.sql>
using Npgsql;
using System.Diagnostics;
await using var c = new NpgsqlConnection("Host=localhost;Port=5432;Database=explorer_perf;Username=postgres;Password=admin;Command Timeout=0");
await c.OpenAsync();
foreach (var sql in File.ReadAllText(args[0]).Split("\n;;\n", StringSplitOptions.RemoveEmptyEntries))
{
  var sw = Stopwatch.StartNew();
  await using var cmd = new NpgsqlCommand(sql, c);
  await using var r = await cmd.ExecuteReaderAsync();
  var rows = 0;
  do { while (await r.ReadAsync()) { rows++; Console.WriteLine("   " + r.GetValue(0)); } } while (await r.NextResultAsync());
  Console.WriteLine($"[{sw.ElapsedMilliseconds} ms, {rows} rows] {sql.Trim().Split('\n')[0]}");
}
