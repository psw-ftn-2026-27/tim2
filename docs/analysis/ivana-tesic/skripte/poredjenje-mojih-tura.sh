#!/usr/bin/env bash
# Checks that the index changes only the speed of GET /tours/mine and not its result (A1, section 6):
# saves the sorted response with the index, drops the index, saves it again and compares the two files.
B=http://localhost:5079; DIR="$(dirname "$0")"
T1=$(curl -s -X POST $B/api/identity/login -H "Content-Type: application/json" \
  -d '{"email":"explorer1@explorer.dev","password":"Password1!"}' | sed -E 's/.*"accessToken":"([^"]+)".*/\1/')
get() {
  curl -s -w "\n%{time_total}" -H "Authorization: Bearer $T1" $B/api/exploration/tours/mine > /tmp/odgovor.txt
  tail -1 /tmp/odgovor.txt | awk '{printf "  vreme %.0f ms\n", $1*1000}'
  head -n -1 /tmp/odgovor.txt | python -c "import json,sys; d=json.load(sys.stdin); print(json.dumps(sorted(d,key=lambda t:t['id']),sort_keys=True,indent=0))" > "$1"
}
printf 'create index perf_sessions_tour on exploration."TourSessions"("TourId")\n;;\nanalyze\n' > /tmp/indeks.sql
printf 'drop index exploration.perf_sessions_tour\n;;\nanalyze\n' > /tmp/bez-indeksa.sql
dotnet run "$DIR/sql.cs" /tmp/indeks.sql > /dev/null; echo "sa indeksom:"; get sa-indeksom.json
dotnet run "$DIR/sql.cs" /tmp/bez-indeksa.sql > /dev/null; echo "bez indeksa:"; get bez-indeksa.json
cmp sa-indeksom.json bez-indeksa.json && echo "ISTI rezultati"
