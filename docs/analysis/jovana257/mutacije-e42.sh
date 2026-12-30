#!/usr/bin/env bash
# Ručno mutaciono testiranje E42 (istorija, nastavak i statistika izvedbi).
#
# Skripta pravi privremeni worktree sa origin/development, unosi jednu po jednu mutaciju,
# pokreće testove modula Exploration, vraća originalni kod i na kraju briše worktree.
# Radni direktorijum repozitorija se ne menja. Pokreće se iz korena repozitorija (Git Bash):
#
#   bash docs/analysis/jovana257/mutacije-e42.sh
#
# Rezultati iz analize (2026-12-30, 423 testa):
#   M1  TraveledMeters += -> =                       uhvaćena (jedan jedinični test)
#   M2a granica roka > -> >= u TourSession.Resume    uhvaćena (jedinični test granice od 7 dana)
#   M2b bez provere roka u GetResumableSessionIdAsync NIJE uhvaćena (svih 423 testa prolazi)
#   M3  aktivne izvedbe u procentu kompletiranja      uhvaćena (integracioni test statistike)

set -u

ROOT="$(git rev-parse --show-toplevel)"
WORKTREE="$ROOT/../tim2-mutacije"
MODULE="backend/Modules/Exploration"

git -C "$ROOT" fetch -q origin
git -C "$ROOT" worktree add -q --detach "$WORKTREE" origin/development
cd "$WORKTREE/backend"

run_mutation() {
  local name="$1" file="$2" from="$3" to="$4"
  echo "=== $name"
  if ! grep -qF "$from" "../$file"; then
    echo "Tekst za mutaciju nije pronađen; kod se promenio od analize."
    return
  fi
  # Zamena tačnog teksta, bez regularnih izraza.
  FROM="$from" TO="$to" perl -0pi -e 's/\Q$ENV{FROM}\E/$ENV{TO}/' "../$file"
  dotnet build "Modules/Exploration/Exploration.Tests" -c Release -v q -nologo 2>&1 | grep -E "Error\(s\)"
  dotnet test "Modules/Exploration/Exploration.Tests" -c Release --no-build -nologo 2>&1 \
    | grep -E "^\s+Failed |\[FAIL\]|Passed!|Failed!" | head -10
  git checkout -- "../$file"
}

run_mutation "M1: pređena razdaljina se dodeljuje umesto sabira" \
  "$MODULE/Exploration.Domain/TourSessions/TourSession.cs" \
  "TraveledMeters += _recordedPositions" \
  "TraveledMeters = _recordedPositions"

run_mutation "M2a: granica roka od 7 dana u domenu" \
  "$MODULE/Exploration.Domain/TourSessions/TourSession.cs" \
  "if (now - AbandonedAt!.Value > ResumeWindow)" \
  "if (now - AbandonedAt!.Value >= ResumeWindow)"

run_mutation "M2b: upit koji nudi dugme Resume ne proverava rok" \
  "$MODULE/Exploration.Infrastructure/Persistence/TourSessions/TourSessionReadRepository.cs" \
  " && session.AbandonedAt >= abandonedSince)" \
  ")"

run_mutation "M3: aktivne izvedbe ulaze u procenat kompletiranja" \
  "$MODULE/Exploration.Infrastructure/Persistence/TourSessions/TourSessionStatisticsReader.cs" \
  "var finishedCount = completedCount + abandonedCount;" \
  "var finishedCount = await sessions.CountAsync();"

cd "$ROOT"
git worktree remove --force "$WORKTREE"
echo "Worktree je obrisan."
