using System.Collections.Generic;
using PrismBlocks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.Gameplay
{
    /// <summary>
    /// Draws a shape with pooled block images, centered on its own pivot.
    /// Cells are laid out at board pitch; parents scale it down for the tray.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class PieceView : MonoBehaviour
    {
        private readonly List<Image> _pool = new List<Image>(ShapeDefinition.MaxExtent * ShapeDefinition.MaxExtent);
        private RectTransform _rect;
        private CanvasGroup _group;
        private Sprite _sprite;
        private float _pitch;

        public RectTransform Rect => _rect;
        public ShapeDefinition Shape { get; private set; }

        public void Init(Sprite blockSprite)
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _sprite = blockSprite;
        }

        public void Show(ShapeDefinition shape, Color color, float pitch, float cellSize)
        {
            Shape = shape;
            _pitch = pitch;
            _rect.sizeDelta = new Vector2(shape.Width * pitch, shape.Height * pitch);

            for (int i = 0; i < shape.Cells.Count; i++)
            {
                Image img = GetOrCreate(i);
                CellOffset o = shape.Cells[i];
                RectTransform r = img.rectTransform;
                r.sizeDelta = new Vector2(cellSize, cellSize);
                r.anchoredPosition = CellLocal(o.Row, o.Col);
                img.color = color;
                img.enabled = true;
            }
            for (int i = shape.Cells.Count; i < _pool.Count; i++) _pool[i].enabled = false;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            Shape = null;
            gameObject.SetActive(false);
        }

        public void SetAlpha(float alpha) => _group.alpha = alpha;

        /// <summary>Local position (unscaled) of the bounding box's top-left cell center.</summary>
        public Vector2 TopLeftCellLocal => Shape == null ? Vector2.zero : CellLocal(0, 0);

        private Vector2 CellLocal(int row, int col) =>
            new Vector2((col - (Shape.Width - 1) * 0.5f) * _pitch, ((Shape.Height - 1) * 0.5f - row) * _pitch);

        private Image GetOrCreate(int index)
        {
            while (_pool.Count <= index)
            {
                var go = new GameObject("Block", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(_rect, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                var img = go.GetComponent<Image>();
                img.sprite = _sprite;
                img.raycastTarget = false;
                _pool.Add(img);
            }
            return _pool[index];
        }
    }
}
