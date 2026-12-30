#!/usr/bin/env bash
# Measures the Exploration read endpoints on the seeded measurement database (results in the analysis, section A).
B=http://localhost:5079; L=${L:-perf-host.log}
. "$(dirname "$0")/merenje.sh"
tok() { curl -s -X POST $B/api/identity/login -H "Content-Type: application/json" \
  -d "{\"email\":\"$1\",\"password\":\"Password1!\"}" | sed -E 's/.*"accessToken":"([^"]+)".*/\1/'; }
T1=$(tok explorer1@explorer.dev); T2=$(tok explorer2@explorer.dev); P=30000000-0000-0000-0000-000000000001
m "published list p1" $T2 GET "/api/exploration/tours/published?page=1&pageSize=10"
m "published list name filter" $T2 GET "/api/exploration/tours/published?page=1&pageSize=10&name=tour%201"
m "by-location 10km Novi Sad" $T2 GET "/api/exploration/tours/published/by-location?latitude=45.25&longitude=19.84&radiusKm=10&page=1&pageSize=10"
m "by-location 300km" $T2 GET "/api/exploration/tours/published/by-location?latitude=44&longitude=21&radiusKm=300&page=1&pageSize=10"
m "featured" $T2 GET "/api/exploration/tours/featured"
m "my tours (300, author)" $T1 GET "/api/exploration/tours/mine"
m "tour statistics (5k sessions)" $T1 GET "/api/exploration/tours/$P/statistics"
m "reviews page 1 (20k)" $T1 GET "/api/exploration/tours/$P/reviews?page=1&pageSize=10"
m "reviews page 50 by date" $T1 GET "/api/exploration/tours/$P/reviews?page=50&pageSize=10"
m "reviews page 500 by date" $T1 GET "/api/exploration/tours/$P/reviews?page=500&pageSize=10"
m "reviews statistics" $T1 GET "/api/exploration/tours/$P/reviews/statistics"
m "session history p1 (1k)" $T2 GET "/api/exploration/tour-sessions/mine?page=1&pageSize=10"
m "session statistics" $T2 GET "/api/exploration/tour-sessions/mine/statistics"
m "analytics 5km Novi Sad 1y" $T1 GET "/api/exploration/tour-location-searches/analytics?latitude=45.25&longitude=19.84&radiusKm=5&from=2026-01-01&to=2026-12-30"
m "analytics 20km Novi Sad 1y" $T1 GET "/api/exploration/tour-location-searches/analytics?latitude=45.25&longitude=19.84&radiusKm=20&from=2026-01-01&to=2026-12-30"
m "analytics 300km Serbia 1y" $T1 GET "/api/exploration/tour-location-searches/analytics?latitude=44&longitude=21&radiusKm=300&from=2026-01-01&to=2026-12-30"
m "analytics 5km Novi Sad 1 month" $T1 GET "/api/exploration/tour-location-searches/analytics?latitude=45.25&longitude=19.84&radiusKm=5&from=2026-12-01&to=2026-12-30"
m "zone details 1y" $T1 GET "/api/exploration/tour-location-searches/zones/5031/1561?from=2026-01-01&to=2026-12-30"
