// Compiled into UnityFramework for the iPhone and iPad player only.
#import <UIKit/UIKit.h>
#import <GoogleMobileAds/GoogleMobileAds.h>
#import <UserMessagingPlatform/UserMessagingPlatform.h>

extern "C" UIViewController *UnityGetGLViewController(void);
typedef void (*TWCompletion)(int request, int outcome);

// These values are mirrored by Result in AppleBasket.cs.
typedef NS_ENUM(int, TWResult) {
    TWUnavailable, TWClosed, TWEarned, TWChoicesSaved, TWNoChoices, TWPrivacyUnavailable
};

static NSString *const SampleUnit = @"ca-app-pub-3940256099942544/1712485313";
static NSString *lastAdResponse;
static BOOL sdkStarted;

static NSString *BasketUnit(void) {
#if TARGET_OS_SIMULATOR || DEBUG
    return SampleUnit;
#else
    // TestFlight installs use Apple's sandbox. Never generate paid impressions in a beta.
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
    NSURL *receipt = NSBundle.mainBundle.appStoreReceiptURL;
#pragma clang diagnostic pop
    if ([receipt.lastPathComponent isEqualToString:@"sandboxReceipt"]) return SampleUnit;
    return [NSBundle.mainBundle objectForInfoDictionaryKey:@"TidywickBasketAdUnit"];
#endif
}

static UIViewController *Presenter(void) {
    UIViewController *root = UnityGetGLViewController();
    if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive ||
        !root.viewIfLoaded.window || root.presentedViewController) return nil;
    return root;
}

@interface TWAdRequest : NSObject <GADFullScreenContentDelegate>
@property(nonatomic) int ticket;
@property(nonatomic) TWCompletion callback;
@property(nonatomic) BOOL privacy;
@property(nonatomic) BOOL muted;
@property(nonatomic) BOOL presenting;
@property(nonatomic) BOOL earned;
@property(nonatomic, strong) GADRewardedAd *video;
@end

// All transitions occur on the iOS main queue. A late completion (including a
// consent form or an SDK startup callback) cannot launch a cancelled request.
static TWAdRequest *current;

@implementation TWAdRequest

- (void)finish:(TWResult)outcome {
    if (current != self) return;
    self.video.fullScreenContentDelegate = nil;
    self.video = nil;
    TWCompletion callback = self.callback;
    int ticket = self.ticket;
    current = nil;
    callback(ticket, outcome);
}

- (void)start {
    // Set restrictions before initializing the ad SDK or asking for an ad.
    [NSUserDefaults.standardUserDefaults setBool:YES forKey:@"gad_rdp"];
    [UMPConsentInformation.sharedInstance requestConsentInfoUpdateWithParameters:[UMPRequestParameters new]
        completionHandler:^(NSError *error) {
            if (current != self) return;
            UIViewController *vc = Presenter();
            if (error || !vc) { [self finish:TWPrivacyUnavailable]; return; }
            UMPConsentInformation *consent = UMPConsentInformation.sharedInstance;
            BOOL required = consent.consentStatus == UMPConsentStatusRequired;
            if (self.privacy && !required &&
                consent.privacyOptionsRequirementStatus == UMPPrivacyOptionsRequirementStatusRequired) {
                [self presentChoices:0];
                return;
            }
            if (self.privacy && !required) { [self finish:TWNoChoices]; return; }
            [UMPConsentForm loadAndPresentIfRequiredFromViewController:vc completionHandler:^(NSError *formError) {
                if (current != self) return;
                if (formError) { [self finish:TWPrivacyUnavailable]; return; }
                if (self.privacy) { [self finish:TWChoicesSaved]; return; }
                if (!consent.canRequestAds) { [self finish:TWPrivacyUnavailable]; return; }
                [self prepareVideo];
            }];
        }];
    [self deadline];
}

- (void)presentChoices:(int)attempt {
    if (current != self) return;
    UIViewController *vc = Presenter();
    if (!vc) { [self finish:TWPrivacyUnavailable]; return; }
    [UMPConsentForm presentPrivacyOptionsFormFromViewController:vc completionHandler:^(NSError *error) {
        if (current != self) return;
        // UMP begins preloading as soon as it knows the applicable region.
        // A cold launch can return Unavailable while that form is in flight.
        if (attempt < 4 && [error.domain isEqualToString:UMPErrorDomain] &&
            error.code == UMPFormErrorCodeUnavailable) {
            int64_t delay = (int64_t)(0.65 * (1 << attempt) * NSEC_PER_SEC);
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, delay), dispatch_get_main_queue(), ^{
                [self presentChoices:attempt + 1];
            });
            return;
        }
        [self finish:error ? TWPrivacyUnavailable : TWChoicesSaved];
    }];
}

- (void)deadline {
    // Bound network waits, never time out a visible ad or a user's privacy decision.
    __weak TWAdRequest *weakRequest = self;
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 25 * NSEC_PER_SEC), dispatch_get_main_queue(), ^{
        TWAdRequest *request = weakRequest;
        if (!request || request != current || request.presenting) return;
        if (UnityGetGLViewController().presentedViewController) { [request deadline]; return; }
        [request finish:request.privacy ? TWPrivacyUnavailable : TWUnavailable];
    });
}

- (void)prepareVideo {
    GADMobileAds *sdk = GADMobileAds.sharedInstance;
    sdk.applicationMuted = self.muted;
    GADRequestConfiguration *settings = sdk.requestConfiguration;
    settings.maxAdContentRating = GADMaxAdContentRatingGeneral;
    settings.publisherPrivacyPersonalizationState = GADPublisherPrivacyPersonalizationStateDisabled;
    settings.coarseLocationCollectionEnabled = NO;
    [settings setPublisherFirstPartyIDEnabled:NO];
    if (sdkStarted) { [self loadVideo]; return; }
    [sdk disableSDKCrashReporting];
    [sdk startWithCompletionHandler:^(GADInitializationStatus *status) {
        sdkStarted = YES;
        if (current == self) [self loadVideo];
    }];
}

- (void)loadVideo {
    NSString *unit = BasketUnit();
    if (!unit.length || !UMPConsentInformation.sharedInstance.canRequestAds) {
        [self finish:TWUnavailable];
        return;
    }
    [GADRewardedAd loadWithAdUnitID:unit request:[GADRequest request]
        completionHandler:^(GADRewardedAd *ad, NSError *error) {
            if (current != self) return;
            UIViewController *vc = Presenter();
            if (!vc || error || !ad || ![ad canPresentFromRootViewController:vc error:nil]) {
                [self finish:TWUnavailable];
                return;
            }
            self.video = ad;
            ad.fullScreenContentDelegate = self;
            self.presenting = YES;
            lastAdResponse = [ad.responseInfo.responseIdentifier copy];
            __weak TWAdRequest *weakRequest = self;
            [ad presentFromRootViewController:vc userDidEarnRewardHandler:^{
                // Only the SDK's earned event qualifies. Dismissal alone is never enough.
                weakRequest.earned = YES;
            }];
        }];
}

- (void)adDidDismissFullScreenContent:(id<GADFullScreenPresentingAd>)ad {
    if (ad == self.video) [self finish:self.earned ? TWEarned : TWClosed];
}

- (void)ad:(id<GADFullScreenPresentingAd>)ad didFailToPresentFullScreenContentWithError:(NSError *)error {
    if (ad == self.video) [self finish:TWUnavailable];
}
@end

extern "C" void TidywickRequest(int ticket, int privacy, int muted, TWCompletion callback) {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (current || !Presenter()) { callback(ticket, TWUnavailable); return; }
        current = [TWAdRequest new];
        current.ticket = ticket;
        current.privacy = privacy != 0;
        current.muted = muted != 0;
        current.callback = callback;
        [current start];
    });
}

extern "C" void TidywickCancel(int ticket) {
    if (current.ticket == ticket && !current.presenting) current = nil;
}

extern "C" const char *TidywickResponseID(void) {
    return lastAdResponse.UTF8String;
}
