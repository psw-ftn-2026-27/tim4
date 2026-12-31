"""Ručno mutaciono testiranje: u kod se unese jedna namerna greška, pokrene se test projekat
modula i zabeleži koji testovi su pali. Ako nijedan ne padne, mutacija je "preživela".
Posle svake mutacije fajl se vraća preko git checkout.
Upotreba: python3 mutate.py <backend dir> [id ...]
"""
import re
import subprocess
import sys
import os
from pathlib import Path

M = 'Modules/'
MUTATIONS = [
    # id, modul, fajl, staro, novo, opis
    ('E1', 'Exploration', M + 'Exploration/Exploration.Domain/Tours/Tour.cs',
     'if (_keyPoints[^1].Challenge is not null)', 'if (false && _keyPoints[^1].Challenge is not null)',
     'Objava: uklonjeno pravilo da poslednja tačka ne sme imati izazov'),
    ('E2', 'Exploration', M + 'Exploration/Exploration.Domain/Tours/Tour.cs',
     'if (Description.Length < MinimumDescriptionLengthForPublishing)',
     'if (Description.Length < MinimumDescriptionLengthForPublishing - 1)',
     'Objava: granica opisa pomerena sa 100 na 99 karaktera'),
    ('E3', 'Exploration', M + 'Exploration/Exploration.Domain/TourExecutions/TourExecution.cs',
     'if (Plan is not null && RemainingStops()', 'if (false && Plan is not null && RemainingStops()',
     'Obilazak: tačka van redosleda plana se prihvata'),
    ('E4', 'Exploration', M + 'Exploration/Exploration.Domain/TourExecutions/TourExecution.cs',
     'if (HasFound(detailId))', 'if (false)',
     'Obilazak: isti detalj može da se pronađe dvaput'),
    ('E5', 'Exploration', M + 'Exploration/Exploration.Application/TourAuthoring/TourAuthoringService.cs',
     'if (tour is null || tour.AuthorId != authorId)', 'if (tour is null)',
     'Servis: uklonjena provera vlasništva nad turom'),
    ('G1', 'Games', M + 'Games/Games.Domain/Duels/Duel.cs',
     'if (playerId == CreatorId)', 'if (false)',
     'Duel: igrač može da se pridruži sopstvenom duelu'),
    ('G2', 'Games', M + 'Games/Games.Domain/Duels/Duel.cs',
     'if (playerId != CreatorId)', 'if (false)',
     'Duel: bilo ko može da otkaže tuđi duel'),
    ('G3', 'Games', M + 'Games/Games.Domain/TreasureHuntAttempts/TreasureHuntAttempt.cs',
     '> DiscoveryDistanceInMeters)', '> DiscoveryDistanceInMeters * 2)',
     'Potraga: dozvoljena udaljenost od skrivene tačke udvostručena'),
    ('G4', 'Games', M + 'Games/Games.Application/DuelPlaying/DuelPlayingService.cs',
     'duel.Cancel(playerId);\n        await _unitOfWork.SaveChangesAsync();', 'duel.Cancel(playerId);',
     'Servis: otkazivanje duela se ne čuva u bazi'),
    ('P1', 'Payment', M + 'Payment/Payment.Domain/Wallets/Wallet.cs',
     'if (total > Balance)', 'if (total > Balance + 1)',
     'Novčanik: kupovina dozvoljena sa 1 EC manjka (stanje ide u minus)'),
    ('P2', 'Payment', M + 'Payment/Payment.Domain/ShoppingCarts/ShoppingCart.cs',
     'if (product.OwnerId == UserId)', 'if (false)',
     'Korpa: autor može da doda sopstveni proizvod'),
    ('P3', 'Payment', M + 'Payment/Payment.Domain/Purchases/Purchasing.cs',
     'if (purchases.Any(purchase => purchase.UserId == userId',
     'if (false && purchases.Any(purchase => purchase.UserId == userId',
     'Kupovina: isti kupon može da se iskoristi više puta'),
    ('P4', 'Payment', M + 'Payment/Payment.Domain/GiftCards/GiftCard.cs',
     'case GiftCardStatus.Expired: throw new DomainException("Poklon kartica je istekla.");',
     'case GiftCardStatus.Expired: break;',
     'Poklon kartica: istekla kartica može da se iskoristi'),
    ('P5', 'Payment', M + 'Payment/Payment.Application/CartCheckout/CartCheckoutService.cs',
     'foreach (var item in purchase.Items) priceAlerts?.DeactivateForPurchase(item.ProductId);', '',
     'Servis: kupovina više ne gasi kupčeve alarme cene'),
]

# Sa loggerom "console;verbosity=normal" sažetak je u obliku "Total tests: N / Passed: N / Failed: N";
# red "Failed:" postoji samo kada je nešto palo.
SUMMARY = re.compile(r'Total tests:\s+(\d+)(?:\s+Passed:\s+\d+)?(?:\s+Failed:\s+(\d+))?')
FAILED = re.compile(r'^\s+Failed (\S+) \[', re.M)


def run(backend, mid, module, path, old, new, desc):
    f = backend / path
    text = f.read_text()
    if text.count(old) != 1:
        return f'{mid}: SKIP (izvorni tekst nađen {text.count(old)} puta)'
    f.write_text(text.replace(old, new))
    try:
        env = dict(os.environ, LANG='en_US.UTF-8', LC_ALL='en_US.UTF-8')
        out = subprocess.run(
            ['dotnet', 'test', f'{M}{module}/{module}.Tests/{module}.Tests.csproj', '--nologo',
             '--logger', 'console;verbosity=normal'],
            cwd=backend, env=env, capture_output=True, text=True).stdout
    finally:
        subprocess.run(['git', 'checkout', '--', path], cwd=backend, check=True)
    s = SUMMARY.search(out)
    if not s:
        return f'{mid}: BUILD/RUN ERROR — {desc}\n' + out[-1500:]
    failed = int(s.group(2) or 0)
    names = sorted({n.split('.')[-1] for n in FAILED.findall(out)})
    verdict = 'UBIJENA' if failed else 'PREŽIVELA'
    lines = [f'{mid} [{verdict}] {desc} — palo {failed}']
    lines += [f'      {n}' for n in names[:8]]
    return '\n'.join(lines)


def main():
    backend = Path(sys.argv[1])
    only = set(sys.argv[2:])
    for m in MUTATIONS:
        if only and m[0] not in only:
            continue
        print(run(backend, *m), flush=True)


if __name__ == '__main__':
    main()
