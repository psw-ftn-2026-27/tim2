# Namerne greške (mutacije) za analizu testova Payment modula, oblast budžet, korpa, kupovina i povraćaj.
# Svaka stavka: (oznaka, oblast, fajl u odnosu na backend/Modules/Payment, tekst koji se menja,
# tekst kojim se menja, opis greške). Svaki tekst se u svom fajlu javlja tačno jednom.
D='Payment.Domain/'; A='Payment.Application/'; I='Payment.Infrastructure/Persistence/'
BP=D+'BudgetPlans/BudgetPlan.cs'; PER=D+'BudgetPlans/BudgetPeriod.cs'; AN=D+'BudgetPlans/BudgetAnalysis.cs'
REC=D+'BudgetPlans/BudgetRecommendation.cs'; RQ=A+'BudgetRecommending/BudgetRecommendingQueries.cs'
SC=D+'ShoppingCarts/ShoppingCart.cs'; CO=D+'ShoppingCarts/CartCheckout.cs'; TOK=D+'TourPurchaseTokens/TourPurchaseToken.cs'
PR=D+'TourPurchaseTokens/PurchaseRefund.cs'; RR=I+'TourPurchaseTokens/TourPurchaseTokenReadRepository.cs'; CPS=A+'CartPurchasing/CartPurchasingService.cs'
M=[
('B01','Budžet',BP,'if (amount <= 0)','if (amount < 0)','iznos 0 je dozvoljen'),
('B02','Budžet',BP,'if (amount > MaxAmount)','if (amount >= MaxAmount)','najveći iznos je odbijen'),
('B03','Budžet',BP,'if (name.Trim().Length > MaxNameLength)','if (name.Trim().Length >= MaxNameLength)','naziv od tačno 100 znakova odbijen'),
('B04','Budžet',BP,'if (spent > Amount)','if (spent >= Amount)','tačno 100% je "preko budžeta"'),
('B05','Budžet',BP,'(long)spent * 100 >= (long)Amount * NearLimitPercent','(long)spent * 100 > (long)Amount * NearLimitPercent','tačno 80% nije "blizu granice"'),
('B06','Budžet',BP,'(long)Amount * NearLimitPercent','(long)Amount * (NearLimitPercent - 1)','prag 79% umesto 80%'),
('B07','Budžet',BP,'return usage > Usage(spentBefore) ? usage : null;','return usage >= Usage(spentBefore) ? usage : null;','notifikacija i kad se status ne promeni'),
('B08','Budžet',BP,'return Period.Includes(day) && spent <= Amount','return spent <= Amount','upozorenje i za plan van perioda'),
('B09','Budžet',BP,'spent + amount > Amount;','spent + amount >= Amount;','upozorenje kad kupovina tačno potroši plan'),
('B10','Budžet',BP,'&& spent <= Amount && spent','&& spent','upozorenje za već probijen plan'),
('B11','Budžet',BP,'return Period.EndsOn < day;','return Period.EndsOn <= day;','plan se završava dan ranije'),
('B12','Budžet',BP,'.Where(purchase => Counts(purchase.PurchasedAt))','.Where(purchase => true)','plan broji kupovine van perioda'),
('B13','Budžet',PER,'return StartsOn <= day && day <= EndsOn;','return StartsOn <= day && day < EndsOn;','poslednji dan perioda se ne računa'),
('B14','Budžet',PER,'return EndsOn.DayNumber - StartsOn.DayNumber + 1;','return EndsOn.DayNumber - StartsOn.DayNumber;','trajanje bez poslednjeg dana'),
('B15','Budžet',PER,'if (endsOn < startsOn)','if (endsOn <= startsOn)','jednodnevni plan odbijen'),
('B16','Analitika',AN,'var averagePerDay = elapsedDays == 0 ? 0 : spent / elapsedDays;','var averagePerDay = elapsedDays == 0 ? 0 : spent / (elapsedDays + 1);','pogrešan prosek po danu'),
('B17','Analitika',AN,'(long)spent * daysLeft / elapsedDays','(long)spent * (daysLeft + 1) / elapsedDays','pogrešna projekcija'),
('B18','Analitika',AN,'Math.Max(0, remaining) / daysLeft','remaining / daysLeft','negativan dnevni limit'),
('B19','Analitika',AN,'counted.Max(purchase => purchase.Price)','counted.Min(purchase => purchase.Price)','najveća kupovina je najmanja'),
('B20','Analitika',AN,'plan.Usage(day.SpentByEndOfDay) != BudgetUsage.WithinBudget)?.Day','plan.Usage(day.SpentByEndOfDay) == BudgetUsage.Exceeded)?.Day','dan 80% = dan probijanja'),
('B21','Analitika',AN,'return (today.DayNumber - period.StartsOn.DayNumber + 1, period.EndsOn.DayNumber - today.DayNumber);','return (today.DayNumber - period.StartsOn.DayNumber, period.EndsOn.DayNumber - today.DayNumber);','današnji dan nije protekao'),
('B22','Analitika',AN,'plan.Usage(projectedSpent),','plan.Usage(spent),','status projekcije = trenutni status'),
('R01','Preporuke',REC,'.Where(candidate => candidate.Price <= remaining)','.Where(candidate => candidate.Price < remaining)','tura koja tačno staje se ne preporučuje'),
('R02','Preporuke',REC,'.Take(MaxRecommendations)','.Take(MaxRecommendations + 1)','11 preporuka'),
('R03','Preporuke',REC,'''            if (candidate.Price <= remaining)
            {
                combination.Add''','''            if (candidate.Price < remaining)
            {
                combination.Add''','kombinacija ne uzima turu koja tačno staje'),
('R04','Preporuke',REC,'''            .OrderByDescending(candidate => candidate.MatchesPreferences)
            .ThenBy(candidate => candidate.Price);''','''            .OrderByDescending(candidate => candidate.MatchesPreferences)
            .ThenByDescending(candidate => candidate.Price);''','kombinacija od najskuplje'),
('R05','Preporuke',REC,'''        if (plan.HasEndedBefore(today))
        {
            return new BudgetRecommendationResult([], []);
        }''','','završen plan i dalje preporučuje'),
('R06','Preporuke',REC,'if (combination.Count == MaxCombinationSize)','if (combination.Count == MaxCombinationSize + 1)','kombinacija od 6 tura'),
('R07','Preporuke',RQ,'tour.AuthorId != touristId && ','','preporučuju se sopstvene ture'),
('R08','Preporuke',RQ,"return discount is null ? tour.Price : Discount.Apply(discount.DiscountPercent, tour.Price);","return tour.Price;",'preporuke ignorišu popust'),
('R09','Preporuke',RQ,'ownedTourIds.Concat(cart?.Items.Select(item => item.TourId) ?? [])','ownedTourIds','preporučuju se ture iz korpe'),
('C01','Korpa',SC,'''        if (isAlreadyPurchased)
        {''','''        if (false)
        {''','kupljena tura može u korpu'),
('C02','Korpa',SC,'if (product.OwnerId == BuyerId)','if (false)','sopstvena tura može u korpu'),
('C03','Korpa',SC,'if (_items.Any(item => item.EntityId == product.EntityId))','if (false)','ista tura dvaput u korpi'),
('K01','Kupovina',CO,'''            reducedPriceTourIds.Add(couponDiscount.EntityId);''','','tura sa kuponom nije "snižena"'),
('K02','Kupovina',CO,'var giftCardAmount = Math.Min(priceAfterCoupon, remaining);','var giftCardAmount = remaining;','poklon kartica cela na prvu turu'),
('K03','Kupovina',CO,'return discount is null ? item : new OrderItem(item.EntityId, item.Name, discount.Apply(item.Price));','return item;','kupovina ignoriše popust'),
('K04','Kupovina',CO,'var priceAfterCoupon = isCouponTour ? item.Price - couponDiscount!.Amount : item.Price;','var priceAfterCoupon = item.Price;','kartica ne vidi kupon'),
('K05','Budžet-kupovina',TOK,'return Price - (CouponDiscount ?? 0);\n    }\n\n    // The last','return Price;\n    }\n\n    // The last','budžet ne oduzima kupon (pri kupovini)'),
('K06','Budžet-kupovina',RR,'token.Price - (token.CouponDiscount ?? 0), token.PurchasedAt','token.Price, token.PurchasedAt','budžet ne oduzima kupon (prikaz)'),
('K07','Budžet-kupovina',CPS,'tokens.All(bought => bought.Id != token.Id)','true','nova kupovina se računa dvaput'),
('K08','Budžet-kupovina',CPS,'var usage = plan.UsageReachedBy(earlierPurchases, newPurchases);','var usage = plan.UsageReachedBy([], newPurchases);','ranije kupovine se ne računaju'),
('P01','Povraćaj',TOK,'if (now > RefundDeadline())','if (now >= RefundDeadline())','poslednji trenutak roka odbijen'),
('P02','Povraćaj',TOK,'return PurchasedAt.AddDays(RefundDays);','return PurchasedAt.AddDays(RefundDays + 1);','rok 15 dana'),
('P03','Povraćaj',TOK,'''        if (isTourStarted)
        {''','''        if (false)
        {''','započeta tura se vraća'),
('P04','Povraćaj',TOK,'''        if (IsReducedPrice)
        {''','''        if (false)
        {''','snižena tura se vraća'),
('P05','Povraćaj',TOK,'return Price - GiftCardAmount - (CouponDiscount ?? 0);','return Price - (CouponDiscount ?? 0);','povraćaj vraća i deo poklon kartice'),
('P06','Povraćaj',PR,'wallet.Refund(token.TourId, token.Name, token.PaidPrice());','wallet.Refund(token.TourId, token.Name, token.Price);','povraćaj vraća punu cenu'),
('P07','Povraćaj',TOK,'''        if (RefundedAt is not null)
        {''','''        if (false)
        {''','dupli povraćaj'),
('P08','Povraćaj',I+'TourPurchaseTokens/UnrefundedTourPurchaseTokens.cs','return tokens.Where(token => token.RefundedAt == null);','return tokens;','vraćena tura se i dalje računa kao kupljena'),
]
