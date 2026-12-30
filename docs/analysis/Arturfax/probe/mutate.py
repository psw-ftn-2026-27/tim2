import json
R='repo/backend/Modules/Payment/'
M=[]
def m(f,desc,old,new):
    n=len(M)+1; M.append((n,f,desc)); p=R+f; s=open(p,encoding='utf8',newline='').read().replace('\r\n','\n')
    assert s.count(old)==1,(n,desc,s.count(old))
    s=s.replace(old,new.replace('@',f'Payment.Domain.Mut.On({n})')); open(p,'w',encoding='utf8',newline='').write(s)
W='Payment.Domain/Wallets/Wallet.cs'; C='Payment.Domain/ShoppingCarts/CartCheckout.cs'; G='Payment.Domain/GiftCards/GiftCard.cs'
K='Payment.Domain/Coupons/Coupon.cs'; T='Payment.Domain/TourPurchaseTokens/TourPurchaseToken.cs'; S='Payment.Domain/ShoppingCarts/ShoppingCart.cs'
I='Payment.Infrastructure/Persistence/'; A='Payment.Application/'
m(W,'stanje novcanika racuna i stornirane uplate','.Where(transaction => !transaction.IsCancelled)','.Where(transaction => @ || !transaction.IsCancelled)')
m(W,'uplata od 0 EC dozvoljena','if (amount <= 0)','if (@ ? amount < 0 : amount <= 0)')
m(W,'storno koji svodi stanje tacno na 0 odbijen','if (!transaction.IsCancelled && Balance() - transaction.Amount < 0)','if (!transaction.IsCancelled && (@ ? Balance() - transaction.Amount <= 0 : Balance() - transaction.Amount < 0))')
m(W,'storno iznad stanja dozvoljen (stanje u minusu)','throw new DomainException("Cancelling the deposit would make the wallet balance negative.");','if (!@) throw new DomainException("Cancelling the deposit would make the wallet balance negative.");')
m(W,'kupovina za tacno celo stanje odbijena','if (Balance() < TotalPrice(items, couponDiscount) - giftCardDiscount)','if (@ ? Balance() <= TotalPrice(items, couponDiscount) - giftCardDiscount : Balance() < TotalPrice(items, couponDiscount) - giftCardDiscount)')
m(W,'kupovina bez dovoljno EC dozvoljena','throw new DomainException("There is not enough EC in the wallet for this purchase.");','if (!@) throw new DomainException("There is not enough EC in the wallet for this purchase.");')
m(W,'kupon veci od cene ture dozvoljen u novcaniku','throw new DomainException("A coupon discount must be at least 0 and at most the price of its tour.");','if (!@) throw new DomainException("A coupon discount must be at least 0 and at most the price of its tour.");')
m(W,'poklon kartica za tacno celo stanje odbijena','if (Balance() < amount)','if (@ ? Balance() <= amount : Balance() < amount)')
m(W,'povracaj od 0 EC odbijen (tura placena samo karticom)','if (amount < 0)\n','if (@ ? amount <= 0 : amount < 0)\n')
m(C,'poklon kartica se trosi i kad je ukupno 0','if (giftCard is null || totalPrice == 0)','if (giftCard is null || (!@ && totalPrice == 0))')
m(C,'tura kupljena kuponom nije oznacena kao snizena (moze povracaj)','reducedPriceTourIds.Add(couponDiscount.EntityId);','if (!@) reducedPriceTourIds.Add(couponDiscount.EntityId);')
m(C,'tura kupljena na popustu nije oznacena kao snizena (moze povracaj)','.Where(item => activeDiscounts.Any(','.Where(item => !@ && activeDiscounts.Any(')
m(C,'poklon kartica se racuna na zbir pre kupona','- (couponDiscount?.Amount ?? 0);','- (@ ? 0 : couponDiscount?.Amount ?? 0);')
m(C,'isti iznos kartice upisan na svaku turu','remaining -= giftCardAmount;','if (!@) remaining -= giftCardAmount;')
m(C,'deo kartice na turi racuna cenu pre kupona','Math.Min(priceAfterCoupon, remaining)','Math.Min(@ ? item.Price : priceAfterCoupon, remaining)')
m(C,'istekao kupon prihvacen pri kupovini','coupon.EnsureValidOn(DateOnly.FromDateTime(now));','if (!@) coupon.EnsureValidOn(DateOnly.FromDateTime(now));')
m(G,'kartica istice trenutak ranije','return now > ExpiresAt ?','return (@ ? now >= ExpiresAt : now > ExpiresAt) ?')
m(G,'kartica od tacno 10 EC odbijena','if (amount < MinAmount ||','if ((@ ? amount <= MinAmount : amount < MinAmount) ||')
m(G,'kartica od tacno 1000 EC odbijena','|| amount > MaxAmount)','|| (@ ? amount >= MaxAmount : amount > MaxAmount))')
m(G,'poruka od tacno 200 znakova odbijena','message.Length > MaxMessageLength','(@ ? message.Length >= MaxMessageLength : message.Length > MaxMessageLength)')
m(G,'tudja kartica upotrebljiva (domen)','if (buyerId != RecipientId)','if (!@ && buyerId != RecipientId)')
m(G,'iskoriscena kartica upotrebljiva ponovo','throw new DomainException("The gift card has already been used.");','if (!@) throw new DomainException("The gift card has already been used.");')
m(K,'kupon koji istice danas moze da se napravi','if (expiresOn <= DateOnly.FromDateTime(now))','if (@ ? expiresOn < DateOnly.FromDateTime(now) : expiresOn <= DateOnly.FromDateTime(now))')
m(K,'kupon od 100% odbijen','|| percent > MaxPercent)','|| (@ ? percent >= MaxPercent : percent > MaxPercent))')
m(K,'kupon ne vazi poslednjeg dana','if (today > ExpiresOn)','if (@ ? today >= ExpiresOn : today > ExpiresOn)')
m(K,'kupon umanjuje najjeftiniju turu','ApplicableItems(items, products).MaxBy(item => item.Price)','(@ ? ApplicableItems(items, products).MinBy(item => item.Price) : ApplicableItems(items, products).MaxBy(item => item.Price))')
m(K,'kupon za tudju turu moze da se napravi','if (productEntityId is not null && productOwnerId != ownerId)','if (!@ && productEntityId is not null && productOwnerId != ownerId)')
m('Payment.Domain/Discounts/Discount.cs','popust zaokruzen u drugu stranu','return price - price * percent / 100;','return @ ? price * (100 - percent) / 100 : price - price * percent / 100;')
m(T,'povracaj u poslednjem trenutku roka odbijen','if (now > RefundDeadline())','if (@ ? now >= RefundDeadline() : now > RefundDeadline())')
m(T,'povracaj ne oduzima kupon','return Price - GiftCardAmount - (CouponDiscount ?? 0);','return Price - GiftCardAmount - (@ ? 0 : CouponDiscount ?? 0);')
m(T,'povracaj vraca i deo placen karticom','return Price - GiftCardAmount - (','return Price - (@ ? 0 : GiftCardAmount) - (')
m(T,'snizena kupovina moze da se vrati','if (IsReducedPrice)','if (!@ && IsReducedPrice)')
m(S,'autor kupuje svoju turu','if (product.OwnerId == BuyerId)','if (!@ && product.OwnerId == BuyerId)')
m(S,'vec kupljena tura moze u korpu','if (isAlreadyPurchased)','if (!@ && isAlreadyPurchased)')
m(S,'korpa se ne prazni posle kupovine','_items.Clear();','if (!@) _items.Clear();')
D=I+'Discounts/DiscountFilters.cs'
m(D,'ranije zavrsen popust i dalje vazi','(discount.EndedOn == null || today < discount.EndedOn)','(@ || discount.EndedOn == null || today < discount.EndedOn)')
m(D,'popust ne vazi poslednjeg dana','today <= discount.Period.EndsOn','today <= discount.Period.EndsOn && (!@ || today != discount.Period.EndsOn)')
m(D,'popust ne vazi prvog dana','discount.Period.StartsOn <= today','discount.Period.StartsOn <= today && (!@ || today != discount.Period.StartsOn)')
m(I+'GiftCards/GiftCardRepository.cs','upit pronalazi i tudju karticu','giftCard.Id == id && giftCard.RecipientId == recipientId','giftCard.Id == id && (@ || giftCard.RecipientId == recipientId)')
m(I+'GiftCards/GiftCardRepository.cs','obavestenje o isteku i za iskoriscenu karticu','giftCard.UsedAt == null && giftCard.ExpiryNoticeSentAt','(@ || giftCard.UsedAt == null) && giftCard.ExpiryNoticeSentAt')
GR=I+'GiftCards/GiftCardReadRepository.cs'
m(GR,'u korpi ponudjena iskoriscena kartica','giftCard.UsedAt == null','(@ || giftCard.UsedAt == null)')
m(GR,'u korpi ponudjena istekla kartica','giftCard.ExpiresAt >= now','(@ || giftCard.ExpiresAt >= now)')
m(I+'TourPurchaseTokens/UnrefundedTourPurchaseTokens.cs','vracena tura se i dalje vodi kao kupljena','token.RefundedAt == null','@ || token.RefundedAt == null')
TR=I+'TourPurchaseTokens/TourPurchaseTokenReadRepository.cs'
m(TR,'spisak kupovina: placeno ne oduzima kupon','- (token.CouponDiscount ?? 0),','- (@ ? 0 : token.CouponDiscount ?? 0),')
m(TR,'spisak kupovina: placeno ne oduzima karticu','token.Price - token.GiftCardAmount - (','token.Price - (@ ? 0 : token.GiftCardAmount) - (')
SA=I+'SalesAnalytics/SalesAnalyticsReadRepository.cs'
m(SA,'zarada po danu ne oduzima kupon','Earnings = token.RefundedAt == null ? token.Price - (token.CouponDiscount ?? 0) : 0','Earnings = token.RefundedAt == null ? token.Price - (@ ? 0 : token.CouponDiscount ?? 0) : 0')
m(SA,'zarada po turi ne oduzima kupon','tour.Sum(token => token.RefundedAt == null ? token.Price - (token.CouponDiscount ?? 0) : 0)','tour.Sum(token => token.RefundedAt == null ? token.Price - (@ ? 0 : token.CouponDiscount ?? 0) : 0)')
m(SA,'cenovni rangovi ne oduzimaju kupon','.GroupBy(token => token.Price - (token.CouponDiscount ?? 0))','.GroupBy(token => token.Price - (@ ? 0 : token.CouponDiscount ?? 0))')
m(I+'Wallets/WalletReadRepository.cs','prikaz stanja racuna i stornirane uplate','.Where(transaction => !transaction.IsCancelled)','.Where(transaction => @ || !transaction.IsCancelled)')
CP=A+'CartPricing/CartPricingQueries.cs'
m(CP,'pregled cene prihvata istekao kupon','coupon.EnsureValidOn(DiscountCalendar.Today());','if (!@) coupon.EnsureValidOn(DiscountCalendar.Today());')
m(CP,'pregled cene prihvata iskoriscenu/isteklu karticu','giftCard.EnsureUsableBy(buyerId, DateTime.UtcNow);','if (!@) giftCard.EnsureUsableBy(buyerId, DateTime.UtcNow);')
DM=A+'DiscountManagement/DiscountManagementService.cs'
m(DM,'izmena popusta ne proverava preklapanje','_discountScheduling.EnsureNoOverlap(discount, ownersDiscounts);\n\n        await','if (!@) _discountScheduling.EnsureNoOverlap(discount, ownersDiscounts);\n\n        await') if open(R+DM,encoding='utf8').read().replace('\r\n','\n').count('_discountScheduling.EnsureNoOverlap(discount, ownersDiscounts);\n\n        await')==1 else None
m(DM,'tudji popust moze da se menja','|| discount.OwnerId != ownerId)','|| (!@ && discount.OwnerId != ownerId))')
m(A+'CartPurchasing/CartPurchasingService.cs','obavestenje o prodaji ide kupcu umesto autoru','authorId,\n','@ ? buyerId : authorId,\n')
open(R+'Payment.Domain/Mut.cs','w').write('namespace Payment.Domain;\npublic static class Mut\n{\n    private static readonly string Id = System.Environment.GetEnvironmentVariable("MUT") ?? "0";\n    public static bool On(int n) => Id == n.ToString();\n}\n')
json.dump(M,open('mut.json','w')); print(len(M),'mutanata')
