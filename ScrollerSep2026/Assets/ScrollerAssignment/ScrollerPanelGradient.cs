using UnityEngine;

namespace ScrollerAssignment.UI
{
    [DisallowMultipleComponent]
    public sealed class ScrollerPanelGradient : UnityEngine.UI.BaseMeshEffect
    {
        [SerializeField] private Color top = new Color(.09f, .16f, .22f, 1f);
        [SerializeField] private Color bottom = new Color(.025f, .045f, .075f, 1f);

        public override void ModifyMesh(UnityEngine.UI.VertexHelper vertices)
        {
            if (!IsActive() || vertices.currentVertCount == 0) return;
            Rect rect = graphic.rectTransform.rect;
            UnityEngine.UIVertex vertex = default;
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                float amount = rect.height > 0f ? Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y) : 0f;
                vertex.color *= Color.Lerp(bottom, top, amount);
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
