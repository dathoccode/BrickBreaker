using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BlockClash.Ads
{
    public class AdManager : MonoBehaviour
    {
        private static AdManager instance;
        public static AdManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<AdManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("AdManager");
                        instance = go.AddComponent<AdManager>();
                    }
                }
                return instance;
            }
        }

        [Header("Mock Ad Settings")]
        [SerializeField] private int adDurationSeconds = 3;

        private GameObject mockAdOverlay;
        private TMP_Text countdownText;
        private TMP_Text statusText;
        private bool isShowingAd;

        public bool IsShowingAd => isShowingAd;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
        }

        public void ShowRewardedAd(Action onRewardEarned, Action onAdClosedOrFailed = null)
        {
            if (isShowingAd) return;

            // Điểm chờ tích hợp Google AdMob / Unity LevelPlay SDK thật sau này
            StartCoroutine(MockRewardedAdRoutine(onRewardEarned));
        }

        private IEnumerator MockRewardedAdRoutine(Action onRewardEarned)
        {
            isShowingAd = true;
            EnsureMockAdOverlayOnCurrentCanvas();

            if (mockAdOverlay != null)
            {
                mockAdOverlay.transform.SetAsLastSibling();
                mockAdOverlay.SetActive(true);
            }

            if (statusText != null)
            {
                statusText.text = "QUẢNG CÁO ĐANG PHÁT...\n<size=28><color=#A8E6CF>Phần thưởng: Xóa vùng 4x4 giữa bàn cờ + Đổi 3 khối mới</color></size>";
            }

            int remaining = Mathf.Max(1, adDurationSeconds);
            while (remaining > 0)
            {
                if (countdownText != null)
                {
                    countdownText.text = $"Nhận hồi sinh sau: {remaining}s";
                }
                yield return new WaitForSecondsRealtime(1f);
                remaining--;
            }

            if (countdownText != null)
            {
                countdownText.text = "ĐÃ NHẬN HỒI SINH!";
            }

            yield return new WaitForSecondsRealtime(0.35f);

            if (mockAdOverlay != null)
            {
                mockAdOverlay.SetActive(false);
            }

            isShowingAd = false;
            onRewardEarned?.Invoke();
        }

        private void EnsureMockAdOverlayOnCurrentCanvas()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            if (mockAdOverlay != null && mockAdOverlay.transform.parent == canvas.transform)
            {
                return;
            }

            if (mockAdOverlay != null)
            {
                Destroy(mockAdOverlay);
            }

            mockAdOverlay = new GameObject("MockRewardedAdOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            mockAdOverlay.transform.SetParent(canvas.transform, false);

            RectTransform overlayRect = mockAdOverlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.sizeDelta = Vector2.zero;
            overlayRect.anchoredPosition = Vector2.zero;

            Image bgImage = mockAdOverlay.GetComponent<Image>();
            bgImage.color = new Color(0.03f, 0.04f, 0.08f, 0.96f);
            bgImage.raycastTarget = true;

            // Hộp nội dung quảng cáo ở giữa
            GameObject boxObj = new GameObject("AdBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            boxObj.transform.SetParent(mockAdOverlay.transform, false);
            RectTransform boxRect = boxObj.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.sizeDelta = new Vector2(820f, 460f);
            boxRect.anchoredPosition = Vector2.zero;

            Image boxImage = boxObj.GetComponent<Image>();
            boxImage.color = new Color(0.12f, 0.16f, 0.26f, 1f);

            // Tiêu đề trạng thái
            GameObject statusObj = new GameObject("StatusText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(boxObj.transform, false);
            RectTransform statusRect = statusObj.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0.5f);
            statusRect.anchorMax = new Vector2(0.5f, 0.5f);
            statusRect.sizeDelta = new Vector2(740f, 180f);
            statusRect.anchoredPosition = new Vector2(0f, 70f);

            statusText = statusObj.GetComponent<TextMeshProUGUI>();
            statusText.fontSize = 38;
            statusText.fontStyle = FontStyles.Bold;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = Color.white;
            statusText.raycastTarget = false;

            // Đồng hồ đếm ngược
            GameObject timerObj = new GameObject("CountdownText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            timerObj.transform.SetParent(boxObj.transform, false);
            RectTransform timerRect = timerObj.GetComponent<RectTransform>();
            timerRect.anchorMin = new Vector2(0.5f, 0.5f);
            timerRect.anchorMax = new Vector2(0.5f, 0.5f);
            timerRect.sizeDelta = new Vector2(680f, 90f);
            timerRect.anchoredPosition = new Vector2(0f, -95f);

            countdownText = timerObj.GetComponent<TextMeshProUGUI>();
            countdownText.fontSize = 42;
            countdownText.fontStyle = FontStyles.Bold;
            countdownText.alignment = TextAlignmentOptions.Center;
            countdownText.color = new Color(1f, 0.85f, 0.2f, 1f);
            countdownText.raycastTarget = false;

            mockAdOverlay.SetActive(false);
        }
    }
}
