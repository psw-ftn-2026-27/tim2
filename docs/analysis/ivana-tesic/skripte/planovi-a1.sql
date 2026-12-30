explain (analyze, costs off, timing off, summary on) select count(*) from exploration."TourSessions" s where s."TourId" = '30000000-0000-0000-0000-000000000001'
;;
explain (analyze, costs off, timing off, summary on) select t."Id", (select count(*) from exploration."TourSessions" s where s."TourId" = t."Id") from exploration."Tours" t where t."AuthorId"='20000000-0000-0000-0000-000000000001'
