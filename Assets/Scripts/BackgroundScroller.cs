using UnityEngine;

/// <summary>
/// 動態雙層無縫背景捲軸：透過雙圖循環向下滾動實作平滑縱向捲軸效果。
/// </summary>
public class BackgroundScroller : MonoBehaviour
{
    [System.Serializable]
    public class ScrollLayer
    {
        public string layerName = "Layer";
        public Transform partA;
        public Transform partB;
        public float scrollSpeed = 2f;
        public float height = 20f;
    }

    [Header("背景滾動圖層配置")]
    [SerializeField] private ScrollLayer[] layers;

    public ScrollLayer[] Layers => layers;

    private void Update()
    {
        float dt = Time.deltaTime;
        if (layers == null) return;

        for (int i = 0; i < layers.Length; i++)
        {
            var layer = layers[i];
            if (layer.partA == null || layer.partB == null) continue;

            float moveAmount = layer.scrollSpeed * dt;
            layer.partA.Translate(Vector3.down * moveAmount, Space.World);
            layer.partB.Translate(Vector3.down * moveAmount, Space.World);

            // 當圖塊 A 掉出底端時，接回圖塊 B 的頂部
            if (layer.partA.position.y <= -layer.height)
            {
                Vector3 newPos = layer.partB.position;
                newPos.y += layer.height;
                layer.partA.position = newPos;
            }

            // 當圖塊 B 掉出底端時，接回圖塊 A 的頂部
            if (layer.partB.position.y <= -layer.height)
            {
                Vector3 newPos = layer.partA.position;
                newPos.y += layer.height;
                layer.partB.position = newPos;
            }
        }
    }
}

