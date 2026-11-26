using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

namespace BlockClash.Ads
{
    public class AdMobManager : MonoBehaviour
    {
        public static AdMobManager Instance { get; private set; }

        [Header("Banner Ad Settings")]
        [SerializeField] private bool showBannerOnStart = true;

        [SerializeField] private AdPosition bannerPosition = AdPosition.Bottom;

        [Header("Banner Ad Unit ID")]
        [SerializeField] private string androidBannerId = "ca-app-pub-3940256099942544/6300978111";
        [SerializeField] private string iosBannerId = "ca-app-pub-3940256099942544/2934735716";

        [Header("Rewarded Ad Unit ID")]
        [SerializeField] private string androidRewardedId = "ca-app-pub-3940256099942544/5224354917";
        [SerializeField] private string iosRewardedId = "ca-app-pub-3940256099942544/1712485313";

        private BannerView bannerView;
        private RewardedAd rewardedAd;
        private bool isInitialized = false;
        private bool isBannerVisible = false;

        private string CurrentBannerAdUnitId
        {
            get
            {
#if UNITY_ANDROID
                return androidBannerId.Trim();
#elif UNITY_IPHONE
                return iosBannerId.Trim();
#else
                return "unused";
#endif
            }
        }

        private string CurrentRewardedAdUnitId
        {
            get
            {
#if UNITY_ANDROID
                return androidRewardedId.Trim();
#elif UNITY_IPHONE
                return iosRewardedId.Trim();
#else
                return "unused";
#endif
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Start()
        {
            MobileAdsEventExecutor.Initialize();

            // Khởi tạo Google Mobile Ads SDK
            MobileAds.Initialize((InitializationStatus initStatus) =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    isInitialized = true;
                    Debug.Log("<color=lime>[AdMobManager] Khởi tạo Google Mobile Ads SDK thành công!</color>");

                    if (showBannerOnStart)
                    {
                        LoadAndShowBanner();
                    }

                    LoadRewardedAd();
                });
            });
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!isInitialized || !isBannerVisible) return;

#if UNITY_EDITOR
            LoadAndShowBanner();
#endif
        }

        #region Banner Ad

        public void LoadAndShowBanner()
        {
            if (!isInitialized) return;

            DestroyBanner();

            // Tạo kích thước Adaptive Banner tự động co giãn vừa khít chiều ngang màn hình
            AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);

            bannerView = new BannerView(CurrentBannerAdUnitId, adaptiveSize, bannerPosition);
            RegisterBannerEvents(bannerView);

            AdRequest adRequest = new AdRequest();
            isBannerVisible = true;
            Debug.Log("[AdMobManager] Đang tải Banner Ad...");
            bannerView.LoadAd(adRequest);
        }

        [ContextMenu("Show Banner")]
        public void ShowBanner()
        {
            isBannerVisible = true;
            if (bannerView != null)
            {
                bannerView.Show();
            }
            else
            {
                LoadAndShowBanner();
            }
        }

        [ContextMenu("Hide Banner")]
        public void HideBanner()
        {
            isBannerVisible = false;
            if (bannerView != null)
            {
                bannerView.Hide();
            }
        }

        [ContextMenu("Destroy Banner")]
        public void DestroyBanner()
        {
            if (bannerView != null)
            {
                bannerView.Destroy();
                bannerView = null;
            }
        }

        private void RegisterBannerEvents(BannerView banner)
        {
            banner.OnBannerAdLoaded += () =>
            {
                Debug.Log("<color=cyan>[AdMobManager] Banner Ad đã tải và hiển thị thành công!</color>");
            };

            banner.OnBannerAdLoadFailed += (LoadAdError error) =>
            {
                Debug.LogWarning($"[AdMobManager] Lỗi tải Banner Ad: {error}");
            };
        }

        #endregion

        #region Rewarded Ad

        [ContextMenu("Load Rewarded Ad")]
        public void LoadRewardedAd()
        {
            if (!isInitialized) return;

            DestroyRewardedAd();

            AdRequest adRequest = new AdRequest();
            Debug.Log("[AdMobManager] Đang tải trước Rewarded Ad...");

            RewardedAd.Load(CurrentRewardedAdUnitId, adRequest, (RewardedAd ad, LoadAdError error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[AdMobManager] Không thể tải Rewarded Ad: {error}");
                    return;
                }

                rewardedAd = ad;
                RegisterRewardedEvents(rewardedAd);
                Debug.Log("<color=cyan>[AdMobManager] Rewarded Ad đã sẵn sàng!</color>");
            });
        }

        public void ShowRewardedAd(Action onRewardEarned, Action onAdClosedOrFailed = null)
        {
            if (rewardedAd != null && rewardedAd.CanShowAd())
            {
                rewardedAd.Show((Reward reward) =>
                {
                    MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        Debug.Log($"<color=lime>[AdMobManager] Người chơi đã xem xong Rewarded Ad! Phần thưởng: {reward.Type} ({reward.Amount})</color>");
                        onRewardEarned?.Invoke();
                    });
                });
            }
            else
            {
                Debug.LogWarning("[AdMobManager] Rewarded Ad chưa sẵn sàng. Đang tải lại quảng cáo mới...");
                LoadRewardedAd();
                onAdClosedOrFailed?.Invoke();
            }
        }

        private void RegisterRewardedEvents(RewardedAd ad)
        {
            ad.OnAdFullScreenContentClosed += () =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    Debug.Log("[AdMobManager] Đã đóng Rewarded Ad. Tự động tải sẵn lượt quảng cáo tiếp theo.");
                    LoadRewardedAd();
                });
            };

            ad.OnAdFullScreenContentFailed += (AdError error) =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    Debug.LogWarning($"[AdMobManager] Lỗi hiển thị Rewarded Ad: {error}");
                    LoadRewardedAd();
                });
            };
        }

        private void DestroyRewardedAd()
        {
            if (rewardedAd != null)
            {
                rewardedAd.Destroy();
                rewardedAd = null;
            }
        }

        #endregion

        private void OnDestroy()
        {
            if (Instance == this)
            {
                DestroyBanner();
                DestroyRewardedAd();
                Instance = null;
            }
        }
    }
}
