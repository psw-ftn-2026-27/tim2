#:package Npgsql@10.0.3
// Fills the measurement database explorer_perf with a large data volume; run it after the backend has applied the migrations to it.
using Npgsql;
using System.Diagnostics;
await using var c = new NpgsqlConnection("Host=localhost;Port=5432;Database=explorer_perf;Username=postgres;Password=admin;Command Timeout=0");
await c.OpenAsync();
const string A = "'20000000-0000-0000-0000-000000000001'::uuid"; // explorer1 author
const string T = "'20000000-0000-0000-0000-000000000002'::uuid"; // explorer2 tourist
string[] steps = {
// 20,000 published tours across Serbia; 300 belong to explorer1, 2,000 were created from a zone
$"""
insert into exploration."Tours"("Id","AuthorId","Name","Description","Difficulty","Tags","Status","PublishedAt","TransportTimes","Price","LengthKm","SourceZone_Row","SourceZone_Column")
select ('30000000-0000-0000-0000-'||lpad(g::text,12,'0'))::uuid,
  case when g<=300 then {A} else gen_random_uuid() end,
  'Perf tour '||g, 'Description of perf tour '||g,
  (array['Easy','Moderate','Hard'])[1+g%3],
  array[(array['history','nature','food','art','castle','river'])[1+g%6],(array['walk','family','night'])[1+g%3]],
  'Published', now() - (g%365)*interval '1 day',
  jsonb_build_array(jsonb_build_object('Transport','Walking','Minutes',90)), (g%50)*100, 3+g%10,
  case when g between 301 and 2300 then 4800+g%300 end, case when g between 301 and 2300 then 1500+g%300 end
from generate_series(1,20000) g
""",
// 5 key points per tour, around a tour centre inside 42-46 N, 19-23 E
"""
insert into exploration."KeyPoints"("Id","Name","Description","ImageUrl","Location_Latitude","Location_Longitude","Secret","IsVisibleBeforePurchase","Order","TourId")
select gen_random_uuid(),'KP '||k,'d','', 42+((t.n*7919)%4000)/1000.0 + k*0.002, 19+((t.n*104729)%4000)/1000.0 + k*0.002, 's', k<=2, k, t."Id"
from (select "Id", row_number() over(order by "Id") n from exploration."Tours" where "Name" like 'Perf%') t, generate_series(1,5) k
""",
// 1,000,000 location searches over the last year; 40% around Novi Sad
"""
insert into exploration."TourLocationSearchRecords"("Id","Area_Center_Latitude","Area_Center_Longitude","Area_RadiusKm","Difficulties","Tags","TransportModes","MinPrice","MaxPrice","ResultCount","SearchedAt")
select gen_random_uuid(),
  case when g%10<4 then 45.25+(random()-0.5)*0.2 else 42+random()*4 end,
  case when g%10<4 then 19.84+(random()-0.5)*0.3 else 19+random()*4 end,
  5, array[(array['Easy','Moderate','Hard'])[1+g%3]], array[(array['history','nature','food'])[1+g%3]], '{}',
  case when g%4=0 then 0 end, case when g%4=0 then 2000 end, g%6, now() - random()*interval '365 days'
from generate_series(1,1000000) g
""",
// 300,000 finished sessions of random tours by random tourists
"""
insert into exploration."TourSessions"("Id","TouristId","TourId","Status","StartedAt","StartPosition_Latitude","StartPosition_Longitude","CompletedKeyPoints","RecordedPositions","TraveledMeters","AccumulatedActiveDuration")
select gen_random_uuid(), gen_random_uuid(), ('30000000-0000-0000-0000-'||lpad((1+(g*7)%20000)::text,12,'0'))::uuid,
  case when g%3=0 then 'Abandoned' else 'Completed' end, now()-random()*interval '300 days', 45, 19, '[]', '[]', 1000, interval '1 hour'
from generate_series(1,300000) g
""",
// explorer1's first tour: 5,000 sessions that reached its first two key points (author statistics)
"""
insert into exploration."TourSessions"("Id","TouristId","TourId","Status","StartedAt","StartPosition_Latitude","StartPosition_Longitude","CompletedKeyPoints","RecordedPositions","TraveledMeters","AccumulatedActiveDuration")
select gen_random_uuid(), gen_random_uuid(), t."Id", case when g%3=0 then 'Abandoned' else 'Completed' end, now()-interval '10 days', 45, 19,
  (select jsonb_agg(jsonb_build_object('KeyPointId',k."Id",'CompletedAt',now()-interval '9 days','ActiveDurationAtCompletion',k."Order"*6000000000::bigint))
     from exploration."KeyPoints" k where k."TourId"=t."Id" and k."Order"<=2),
  '[]', 1000, interval '1 hour'
from (select "Id" from exploration."Tours" where "Name"='Perf tour 1') t, generate_series(1,5000) g
""",
// explorer2 (tourist) has 1,000 finished sessions in the history
$"""
insert into exploration."TourSessions"("Id","TouristId","TourId","Status","StartedAt","StartPosition_Latitude","StartPosition_Longitude","CompletedKeyPoints","RecordedPositions","TraveledMeters","AccumulatedActiveDuration")
select gen_random_uuid(), {T}, ('30000000-0000-0000-0000-'||lpad((1+g)::text,12,'0'))::uuid, 'Completed', now()-g*interval '1 hour', 45, 19, '[]', '[]', 1000, interval '1 hour'
from generate_series(1,1000) g
""",
// 20,000 reviews of explorer1's first tour
"""
insert into exploration."TourReviews"("Id","TourId","TouristId","Rating","Comment","CreatedAt","CompletionPercentage","Images")
select gen_random_uuid(), ('30000000-0000-0000-0000-000000000001')::uuid, gen_random_uuid(), 1+g%5, 'Comment '||g, now()-g*interval '1 minute', 100, '[]'
from generate_series(1,20000) g
""",
"analyze"
};
foreach (var sql in steps)
{
  var sw = Stopwatch.StartNew();
  await using var cmd = new NpgsqlCommand(sql, c);
  var n = await cmd.ExecuteNonQueryAsync();
  Console.WriteLine($"{n,9} rows  {sw.Elapsed.TotalSeconds,6:F1}s  {sql.Trim().Split('\n')[0][..Math.Min(60, sql.Trim().Split('\n')[0].Length)]}");
}
