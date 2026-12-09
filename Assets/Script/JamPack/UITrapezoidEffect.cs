using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FruitJam.JamPack
{
    /// <summary>
    /// Bóp hoặc xéo riêng 2 góc trên (Top-Left, Top-Right) của UI Image
    /// để khớp chính xác với góc phối cảnh hình thang của mặt bàn.
    /// </summary>
    [AddComponentMenu("UI/Effects/UI Trapezoid Effect")]
    [RequireComponent(typeof(Graphic))]
    [ExecuteAlways]
    public class UITrapezoidEffect : BaseMeshEffect
    {
        [Header("Chỉnh riêng cạnh trên (Top)")]
        [Tooltip("Dịch chuyển góc Trên-Trái theo trục X (số dương = đẩy vào trong sang phải)")]
        [Range(-100f, 100f)]
        public float topLeftOffsetX = 0f;

        [Tooltip("Dịch chuyển góc Trên-Phải theo trục X (số âm = đẩy vào trong sang trái)")]
        [Range(-100f, 100f)]
        public float topRightOffsetX = 0f;

        [Tooltip("Đẩy đồng thời cả 2 góc trên vào trong cho cân đối (hình thang)")]
        [Range(-100f, 100f)]
        public float topSymmetricInset = 0f;

        [Tooltip("Nghiêng/xéo cả cạnh trên sang trái (-) hoặc phải (+)")]
        [Range(-100f, 100f)]
        public float topSkewX = 0f;

        [Header("Chỉnh riêng cạnh dưới (Bottom - tùy chọn)")]
        [Range(-100f, 100f)]
        public float bottomSymmetricInset = 0f;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0)
                return;

            var verts = new List<UIVertex>(vh.currentVertCount);
            vh.GetUIVertexStream(verts);

            if (verts.Count == 0)
                return;

            float minX = verts[0].position.x;
            float maxX = verts[0].position.x;
            float minY = verts[0].position.y;
            float maxY = verts[0].position.y;

            for (int i = 1; i < verts.Count; i++)
            {
                Vector3 p = verts[i].position;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }

            float width = Mathf.Max(0.0001f, maxX - minX);
            float height = Mathf.Max(0.0001f, maxY - minY);

            for (int i = 0; i < verts.Count; i++)
            {
                UIVertex v = verts[i];
                float nx = (v.position.x - minX) / width;   // 0 = trái, 1 = phải
                float ny = (v.position.y - minY) / height;  // 0 = dưới, 1 = trên

                // Offset ở cạnh trên
                float topLeftDx = topSymmetricInset + topLeftOffsetX + topSkewX;
                float topRightDx = -topSymmetricInset + topRightOffsetX + topSkewX;
                float topDx = Mathf.Lerp(topLeftDx, topRightDx, nx);

                // Offset ở cạnh dưới
                float bottomDx = Mathf.Lerp(bottomSymmetricInset, -bottomSymmetricInset, nx);

                v.position.x += Mathf.Lerp(bottomDx, topDx, ny);
                verts[i] = v;
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }
}
