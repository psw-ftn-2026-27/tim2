explain (analyze, costs off, timing off, summary on) select (select count(*) from exploration."TourSessions" s where s."TourId" = t."Id") from exploration."Tours" t where t."AuthorId"='20000000-0000-0000-0000-000000000001'
;;
explain (analyze, costs off, timing off, summary on) select count(*) from exploration."TourSessions" where "TouristId"='20000000-0000-0000-0000-000000000002'
;;
explain (analyze, costs off, timing off, summary on) select count(*) from exploration."TourLocationSearchRecords" where "SearchedAt" >= now() - interval '30 days'
;;
explain (analyze, costs off, timing off, summary on) select count(*) from exploration."Tours" where "AuthorId"='20000000-0000-0000-0000-000000000001'
