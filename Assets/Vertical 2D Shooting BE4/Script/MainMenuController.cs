using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using DG.Tweening;

public class MainMenuController : MonoBehaviour
{
    [System.Serializable]
    public class CloudLayer
    {
        [Tooltip("外層空物件 (Cloud_Container_1~6)：負責滑鼠視差")]
        public Transform parallaxContainer;
        [Tooltip("內層雲朵物件 (1~6)：負責進場 Q 彈")]
        public Transform cloudVisual;
        [Tooltip("滑鼠視差移動幅度（遠景約 0.1~0.2，近景約 0.5~0.8）")]
        public float parallaxStrength = 0.3f;
    }

    [Header("1. 2D 雲層設定 (依序拖入 1 ~ 6)")]
    public CloudLayer[] cloudLayers;
    public float cloudStartOffsetY = -6f;
    public float cloudJumpDuration = 0.8f;
    public float cloudStaggerDelay = 0.12f;

    [Header("2. UI 遊戲標題設定")]
    public TMP_Text titleText;
    public float titleFadeDuration = 0.8f;

    [Header("3. UI Start 按鈕設定")]
    public Button startButton;
    public float buttonOffsetY = -400f;
    public float buttonJumpDuration = 0.7f;

    [Header("4. 視差平滑度")]
    public float parallaxSmoothSpeed = 5f;

    [Header("5. 玩家戰機進場設定")]
    [Tooltip("場景中的 Player 物件")]
    public Transform playerTransform;
    public PlayerHealth playerHealth;
    [Tooltip("戰機身上負責移動/射擊的控制腳本（進場完畢後才會啟用）")]
    public MonoBehaviour playerControlScript;
    [Tooltip("進場前往下藏的世界距離")]
    public float playerStartOffsetY = -6f;
    [Tooltip("戰機飛入的動畫時間")]
    public float playerFlyInDuration = 0.9f;

    [Header("6. 開戰後小雲朵與敵機生成器")]
    public ScrollingCloudSpawner smallCloudSpawner;
    public NewEnemySpawner enemySpawner; // ← 型別務必改成 NewEnemySpawner

    public static bool SkipIntroOnNextLoad = false;

    private Vector3[] _cloudTargetLocalPos;
    private Vector3[] _parallaxInitialLocalPos;
    private Vector2 _buttonTargetAnchoredPos;
    private RectTransform _buttonRect;
    private Vector3 _playerTargetLocalPos;
    private bool _enableParallax = false;

    void Start()
    {
        _buttonRect = startButton.GetComponent<RectTransform>();

        _cloudTargetLocalPos = new Vector3[cloudLayers.Length];
        _parallaxInitialLocalPos = new Vector3[cloudLayers.Length];

        for (int i = 0; i < cloudLayers.Length; i++)
        {
            _parallaxInitialLocalPos[i] = cloudLayers[i].parallaxContainer.localPosition;
            _cloudTargetLocalPos[i] = cloudLayers[i].cloudVisual.localPosition;
        }

        if (playerTransform != null)
        {
            _playerTargetLocalPos = playerTransform.localPosition;
            playerTransform.localPosition = _playerTargetLocalPos + new Vector3(0f, playerStartOffsetY, 0f);
        }
        if (playerControlScript != null)
        {
            playerControlScript.enabled = false;
        }

        _buttonTargetAnchoredPos = _buttonRect.anchoredPosition;
        startButton.onClick.AddListener(OnStartButtonClicked);

        // ★ 判斷是否為「按下重新遊玩」重載的場景
        if (SkipIntroOnNextLoad)
        {
            SkipIntroOnNextLoad = false; // 用完立即重置

            // 標題與 Start 按鈕直接保持隱藏
            if (titleText != null)
            {
                Color c = titleText.color;
                c.a = 0f;
                titleText.color = c;
            }
            _buttonRect.anchoredPosition = _buttonTargetAnchoredPos + new Vector2(0f, buttonOffsetY);
            startButton.interactable = false;

            // 直接啟動戰機飛入並開戰！
            DirectStartBattle();
        }
        else
        {
            // 正常第一次進遊戲：雲層藏到下方，播放完整主畫面進場
            for (int i = 0; i < cloudLayers.Length; i++)
            {
                cloudLayers[i].cloudVisual.localPosition = _cloudTargetLocalPos[i] + new Vector3(0f, cloudStartOffsetY, 0f);
            }

            if (titleText != null)
            {
                Color c = titleText.color;
                c.a = 0f;
                titleText.color = c;
            }

            _buttonRect.anchoredPosition = _buttonTargetAnchoredPos + new Vector2(0f, buttonOffsetY);
            startButton.interactable = false;

            PlayIntroSequence();
        }
    }

    private void DirectStartBattle()
    {
        Sequence directSeq = DOTween.Sequence();

        if (playerTransform != null)
        {
            directSeq.Append(
                playerTransform.DOLocalMove(_playerTargetLocalPos, playerFlyInDuration)
                    .SetEase(Ease.OutBack, 1.4f)
            );
        }

        directSeq.OnComplete(() =>
        {
            if (smallCloudSpawner != null) smallCloudSpawner.StartSpawning();
            if (enemySpawner != null) enemySpawner.StartSpawning();
            if (playerHealth != null) playerHealth.ShowHealthUI();
            if (playerControlScript != null) playerControlScript.enabled = true;
            if (playerControlScript is NewPlayerController newPlayer) newPlayer.ShowUpgradeUI();
            ScoreComboManager.Instance?.ShowScoreUI();
        });
    }

    void PlayIntroSequence()
    {
        Sequence introSeq = DOTween.Sequence();

        for (int i = 0; i < cloudLayers.Length; i++)
        {
            float insertTime = i * cloudStaggerDelay;
            introSeq.Insert(
                insertTime,
                cloudLayers[i].cloudVisual
                    .DOLocalMove(_cloudTargetLocalPos[i], cloudJumpDuration)
                    .SetEase(Ease.OutBack, 1.4f)
            );
        }

        if (titleText != null)
        {
            introSeq.Append(titleText.DOFade(1f, titleFadeDuration).SetEase(Ease.OutQuad));
        }

        introSeq.Append(
            _buttonRect.DOAnchorPos(_buttonTargetAnchoredPos, buttonJumpDuration)
                .SetEase(Ease.OutBack, 1.5f)
        );

        introSeq.OnComplete(() =>
        {
            startButton.interactable = true;
            _enableParallax = true;
        });
    }

    void Update()
    {
        if (!_enableParallax) return;

        Vector2 mousePos = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        float normX = (mousePos.x / Screen.width) - 0.5f;
        float normY = (mousePos.y / Screen.height) - 0.5f;

        for (int i = 0; i < cloudLayers.Length; i++)
        {
            Vector3 offset = new Vector3(-normX, -normY, 0f) * cloudLayers[i].parallaxStrength;
            Vector3 targetPos = _parallaxInitialLocalPos[i] + offset;

            cloudLayers[i].parallaxContainer.localPosition = Vector3.Lerp(
                cloudLayers[i].parallaxContainer.localPosition,
                targetPos,
                Time.deltaTime * parallaxSmoothSpeed
            );
        }
    }

    void OnStartButtonClicked()
    {
        startButton.interactable = false;

        Sequence startBattleSeq = DOTween.Sequence();

        // 1. 遊戲標題文字透明度調回 0
        if (titleText != null)
        {
            startBattleSeq.Append(titleText.DOFade(0f, titleFadeDuration * 0.7f).SetEase(Ease.InQuad));
        }

        // 2. Start 按鈕 Q 彈下移出畫面
        Vector2 hidePos = _buttonTargetAnchoredPos + new Vector2(0f, buttonOffsetY);
        startBattleSeq.Join(
            _buttonRect.DOAnchorPos(hidePos, buttonJumpDuration)
                .SetEase(Ease.InBack, 1.5f)
        );

        // 3. 退場完畢後，玩家戰機從下方 Q 彈飛入定位點
        if (playerTransform != null)
        {
            startBattleSeq.Append(
                playerTransform.DOLocalMove(_playerTargetLocalPos, playerFlyInDuration)
                    .SetEase(Ease.OutBack, 1.4f) // 衝過定位點再微幅回彈，營造噴射煞車感
            );
        }

        // 4. 戰機飛到位後，固定大背景並啟動小雲朵向下捲動
        startBattleSeq.OnComplete(() =>
        {
            _enableParallax = false;
            for (int i = 0; i < cloudLayers.Length; i++)
            {
                cloudLayers[i].parallaxContainer.DOLocalMove(_parallaxInitialLocalPos[i], 0.5f)
                    .SetEase(Ease.OutQuad);
            }

            if (smallCloudSpawner != null)
            {
                smallCloudSpawner.StartSpawning();
            }

            if (enemySpawner != null)
            {
                enemySpawner.StartSpawning();
            }

            // ↓ 補在這裡：戰機就位後顯示左上角血條
            if (playerHealth != null)
            {
                playerHealth.ShowHealthUI();
            }

            if (playerControlScript != null)
            {
                playerControlScript.enabled = true;
            }

            ScoreComboManager.Instance?.ShowScoreUI();

            if (playerControlScript is NewPlayerController newPlayer)
            {
                newPlayer.ShowUpgradeUI();
            }
        });
    }
}