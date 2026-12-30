#!/bin/bash
# Ručno mutaciono testiranje Payment modula: ubaci jednu grešku, pokreni testove, vrati kod.
cd "$(git rev-parse --show-toplevel)/backend"
A="${ARTIFACTS:-$(mktemp -d)}"   # izlaz build-a, van repozitorijuma
D=Modules/Payment/Payment.Domain
P=Modules/Payment/Payment.Application
M=(
"M01|$D/Wallets/Wallet.cs|s/if (Balance < transaction.Amount)/if (false)/|Storno ne proverava negativno stanje"
"M02|$D/Wallets/Wallet.cs|s/        transaction.Reverse(administratorId, now);//|Storno ne označava uplatu kao storniranu"
"M03|$D/PriceAlertLists/PriceAlertList.cs|s/>= MaxActiveAlerts/> MaxActiveAlerts/|Granica 10 aktivnih obaveštenja (dozvoli 11.)"
"M04|$D/PriceAlertLists/PriceAlert.cs|s/targetPrice >= effectivePrice/targetPrice > effectivePrice/|Zadata cena jednaka trenutnoj se prihvata"
"M05|$D/PriceAlertLists/PriceAlert.cs|s/effectivePrice >= TargetPrice/effectivePrice > TargetPrice/|Obaveštenje okida i kad je cena jednaka zadatoj"
"M06|$D/GiftCards/GiftCard.cs|s/ValidUntil > today.AddDays(ExpirationReminderDays)/ValidUntil >= today.AddDays(ExpirationReminderDays)/|Granica 30 dana za podsetnik"
"M07|$D/GiftCards/GiftCard.cs|s/        if (ExpirationReminderSentAt is not null) return false;//|Podsetnik se šalje više puta za istu karticu"
"M08|$D/ShoppingCarts/ShoppingCart.cs|s/item.Price < previousPrices\[index\]/item.Price <= previousPrices[index]/|Korpa javlja i stavke kojima cena nije pala"
"M09|$D/Purchases/Purchase.cs|s/item.Price - appliedCoupon.Discount : item.Price/item.Price : item.Price/|Kupon se ne oduzima od plaćene cene stavke"
"M10|$P/CartCheckout/CartCheckoutService.cs|/DeactivateForPurchase/d|Kupovina ne gasi kupčeva obaveštenja o ceni"
"M11|$P/CartCheckout/CartCheckoutService.cs|s/SendAsync(item.OwnerId,/SendAsync(userId,/|Notifikacija o prodaji ide kupcu umesto vlasniku"
"M12|$P/CartRepricing/CartRepricingService.cs|s|\"/payment/cart\"|\"/payment/gift-cards\"||Pogrešan link notifikacije o popustu u korpi"
"M13|$P/CartRepricing/CartRepricingService.cs|55d|Korpa se ne čuva pre slanja (gubi se bezbedno ponavljanje)"
"M14|$P/WalletAdministration/WalletAdministrationService.cs|s/SendAsync(userId, NotificationType.Payment, \"Uplata je stornirana\"/SendAsync(administratorId, NotificationType.Payment, \"Uplata je stornirana\"/|Notifikacija o stornu ide administratoru"
"M15|$P/PersonalGiftCards/PersonalGiftCardsService.cs|s/{giftCard.Amount} EC/{giftCard.Amount * 10} EC/|Pogrešan iznos u notifikaciji o poklon kartici"
)
dotnet build Modules/Payment/Payment.Tests --artifacts-path $A -v q -nologo >/dev/null 2>&1
for m in "${M[@]}"; do
  IFS='|' read -r id file expr desc <<< "$m"
  # M12 koristi | u izrazu, pa se čita posebno
  if [ "$id" = "M12" ]; then expr='s#"/payment/cart"#"/payment/gift-cards"#'; desc="Pogrešan link notifikacije o popustu u korpi"; fi
  sed -i "$expr" "$file"
  if git diff --quiet -- "$file"; then echo "$id | NIJE PRIMENJENA | $desc"; continue; fi
  if ! dotnet build Modules/Payment/Payment.Tests --artifacts-path $A -v q -nologo >/dev/null 2>&1; then
    echo "$id | NE KOMPAJLIRA SE | $desc"; git checkout -q -- "$file"; continue; fi
  out=$(dotnet test Modules/Payment/Payment.Tests --artifacts-path $A --no-build 2>&1)
  failed=$(echo "$out" | grep -oE "Failed: +[0-9]+" | grep -oE "[0-9]+" | head -1)
  names=$(echo "$out" | grep -E "^\s+Failed " | sed -E 's/^\s+Failed ([^ ]+).*/\1/' | sed -E 's/.*\.//' | head -3 | paste -sd, -)
  if [ "${failed:-0}" -gt 0 ]; then echo "$id | UHVAĆENA ($failed) | $desc | $names"; else echo "$id | PREŽIVELA | $desc"; fi
  git checkout -q -- "$file"
done
dotnet build Modules/Payment/Payment.Tests --artifacts-path $A -v q -nologo >/dev/null 2>&1
git status --short
