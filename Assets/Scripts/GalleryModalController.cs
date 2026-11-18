using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 16 種單位圖鑑 Modal 控制器：管理彈窗開關與 16 種戰機、敵軍與道具卡牌展示。
/// </summary>
public class GalleryModalController : MonoBehaviour
{
    [Header("Modal 根物件")]
    [SerializeField] private GameObject modalRoot;

    [Header("開啟按鈕")]
    [SerializeField] private Button openButton;

    [Header("關閉按鈕")]
    [SerializeField] private Button closeButton;

    [Header("圖鑑網格容器 (Scroll Content)")]
    [SerializeField] private Transform gridContainer;

    [System.Serializable]
    public class UnitEntry
    {
        public string name;
        public string category;
        public string description;
        public Sprite icon;
    }

    [Header("16 種單位資料")]
    [SerializeField] private List<UnitEntry> unitList = new List<UnitEntry>();

    public GameObject ModalRoot => modalRoot != null ? modalRoot : gameObject;

    private void Awake()
    {
        if (openButton != null)
        {
            openButton.onClick.AddListener(OpenModal);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseModal);
        }

        if (modalRoot != null)
        {
            modalRoot.SetActive(false);
        }
    }

    public void OpenModal()
    {
        if (modalRoot == null) modalRoot = gameObject;
        modalRoot.SetActive(true);
        Debug.Log("[GalleryModal] 圖鑑 Modal 已開啟");
    }

    public void CloseModal()
    {
        if (modalRoot == null) modalRoot = gameObject;
        modalRoot.SetActive(false);
        Debug.Log("[GalleryModal] 圖鑑 Modal 已關閉");
    }

    public void ToggleModal()
    {
        if (modalRoot == null) modalRoot = gameObject;
        modalRoot.SetActive(!modalRoot.activeSelf);
    }
}

