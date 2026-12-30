#:package Npgsql@10.0.3
// Drops the measurement database explorer_perf after the measurements.
using Npgsql;
await using var c = new NpgsqlConnection("Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=admin");
await c.OpenAsync();
await using var cmd = new NpgsqlCommand("drop database if exists explorer_perf with (force)", c);
await cmd.ExecuteNonQueryAsync();
await using var q = new NpgsqlCommand("select string_agg(datname, ', ') from pg_database where datname like 'explorer%'", c);
Console.WriteLine(await q.ExecuteScalarAsync());
