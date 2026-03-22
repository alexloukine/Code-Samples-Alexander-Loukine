import UIKit
import GoogleMobileAds

class AdManager: NSObject {

    static let shared = AdManager()

    private var interstitial: GADInterstitialAd?
    private var rewarded: GADRewardedAd?
    private var banner: GADBannerView?

    private var rewardCallback: ((Bool) -> Void)?

    // swap these for production ad unit ids
    private let interstitialId = "ca-app-pub-3940256099942544/4411468910"
    private let rewardedId = "ca-app-pub-3940256099942544/1712485313"
    private let bannerId = "ca-app-pub-3940256099942544/2934735716"

    private var gamesPlayed = 0
    private let showAdEvery = 3 // show interstitial every N games

    override init() {
        super.init()
        preloadInterstitial()
        preloadRewarded()
    }

    // MARK: - Interstitial

    func preloadInterstitial() {
        GADInterstitialAd.load(withAdUnitID: interstitialId, request: GADRequest()) { [weak self] ad, err in
            if let err = err {
                print("interstitial load failed: \(err.localizedDescription)")
                return
            }
            self?.interstitial = ad
            self?.interstitial?.fullScreenContentDelegate = self
        }
    }

    func showInterstitialIfReady(from vc: UIViewController) {
        gamesPlayed += 1
        guard gamesPlayed % showAdEvery == 0 else { return }

        if let ad = interstitial {
            ad.present(fromRootViewController: vc)
        } else {
            preloadInterstitial()
        }
    }

    // MARK: - Rewarded

    func preloadRewarded() {
        GADRewardedAd.load(withAdUnitID: rewardedId, request: GADRequest()) { [weak self] ad, err in
            if let err = err {
                print("rewarded load failed: \(err.localizedDescription)")
                return
            }
            self?.rewarded = ad
            self?.rewarded?.fullScreenContentDelegate = self
        }
    }

    func showRewarded(from vc: UIViewController, onComplete: @escaping (Bool) -> Void) {
        rewardCallback = onComplete

        guard let ad = rewarded else {
            onComplete(false)
            preloadRewarded()
            return
        }

        ad.present(fromRootViewController: vc) {
            onComplete(true)
        }
    }

    var isRewardedReady: Bool { rewarded != nil }

    // MARK: - Banner

    func setupBanner(in view: UIView, vc: UIViewController) {
        let bv = GADBannerView(adSize: GADAdSizeBanner)
        bv.adUnitID = bannerId
        bv.rootViewController = vc
        bv.translatesAutoresizingMaskIntoConstraints = false
        view.addSubview(bv)

        NSLayoutConstraint.activate([
            bv.bottomAnchor.constraint(equalTo: view.safeAreaLayoutGuide.bottomAnchor),
            bv.centerXAnchor.constraint(equalTo: view.centerXAnchor)
        ])

        bv.load(GADRequest())
        banner = bv
    }

    func hideBanner() { banner?.removeFromSuperview(); banner = nil }
}

// MARK: - GADFullScreenContentDelegate

extension AdManager: GADFullScreenContentDelegate {

    func adDidDismissFullScreenContent(_ ad: GADFullScreenPresentingAd) {
        // preload next ad after dismissal
        if ad is GADInterstitialAd {
            preloadInterstitial()
        } else if ad is GADRewardedAd {
            preloadRewarded()
        }
    }

    func ad(_ ad: GADFullScreenPresentingAd, didFailToPresentFullScreenContentWithError error: Error) {
        print("ad present failed: \(error.localizedDescription)")

        if ad is GADRewardedAd {
            rewardCallback?(false)
            rewardCallback = nil
        }
    }
}
