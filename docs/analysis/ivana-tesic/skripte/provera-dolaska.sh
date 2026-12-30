#!/usr/bin/env bash
# Measures the arrival check (A3) while the active session of explorer2 holds 0, 1,000, 5,000 and 20,000 recorded positions.
B=http://localhost:5079; DIR="$(dirname "$0")"
T2=$(curl -s -X POST $B/api/identity/login -H "Content-Type: application/json" \
  -d '{"email":"explorer2@explorer.dev","password":"Password1!"}' | sed -E 's/.*"accessToken":"([^"]+)".*/\1/')
TOUR=30000000-0000-0000-0000-000000000002
curl -s -o /dev/null -X PUT $B/api/positions/mine -H "Authorization: Bearer $T2" -H "Content-Type: application/json" -d '{"latitude":44.5,"longitude":20.5}'
for N in 0 1000 5000 20000; do
  cat > /tmp/aktivna-izvedba.sql <<SQL
delete from exploration."TourSessions" where "TouristId"='20000000-0000-0000-0000-000000000002' and "Status"='Active'
;;
insert into exploration."TourSessions"("Id","TouristId","TourId","Status","StartedAt","StartPosition_Latitude","StartPosition_Longitude","CompletedKeyPoints","RecordedPositions","TraveledMeters","AccumulatedActiveDuration","LastActivityAt")
select gen_random_uuid(),'20000000-0000-0000-0000-000000000002','$TOUR','Active',now()-interval '1 hour',44.5,20.5,'[]',
 coalesce((select jsonb_agg(jsonb_build_object('Location',jsonb_build_object('Latitude',44.5+g*0.00001,'Longitude',20.5),'RecordedAt',now()-interval '1 hour')) from generate_series(1,$N) g),'[]'),0,interval '0',now()
SQL
  dotnet run "$DIR/sql.cs" /tmp/aktivna-izvedba.sql > /dev/null
  curl -s -o /dev/null -X POST -H "Authorization: Bearer $T2" "$B/api/exploration/tours/$TOUR/check-arrival"
  ts=(); for i in 1 2 3 4 5; do ts+=($(curl -s -o /dev/null -w "%{time_total}" -X POST -H "Authorization: Bearer $T2" "$B/api/exploration/tours/$TOUR/check-arrival")); done
  echo "check-arrival with $N positions: median $(printf '%s\n' "${ts[@]}" | sort -n | sed -n 3p | awk '{print $1*1000}') ms"
done
