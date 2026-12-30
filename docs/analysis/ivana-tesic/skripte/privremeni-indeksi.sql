create index perf_sessions_tour on exploration."TourSessions"("TourId")
;;
create index perf_sessions_tourist on exploration."TourSessions"("TouristId", "StartedAt" desc)
;;
create index perf_searches_at on exploration."TourLocationSearchRecords"("SearchedAt")
;;
create index perf_reviews_tour_created on exploration."TourReviews"("TourId","CreatedAt","Id")
;;
analyze
