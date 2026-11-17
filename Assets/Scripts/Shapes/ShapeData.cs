using System;
using UnityEngine;

namespace BlockClash.Shapes
{
    [Serializable]
    public class ShapeDefinition
    {
        public string shapeName;
        public Vector2Int[] offsets;
        public Color blockColor = Color.white;
        public Sprite blockSprite;

        public ShapeDefinition(string name, Vector2Int[] offsets, Color color)
        {
            this.shapeName = name;
            this.offsets = offsets;
            this.blockColor = color;
        }
    }

    public static class DefaultShapes
    {
        // Danh sách các khối gạch tiêu chuẩn (1x1, 2x2, đường thẳng, chữ L, chữ T)
        public static readonly ShapeDefinition[] Presets = new ShapeDefinition[]
        {
            // 1. Khối đơn 1x1
            new ShapeDefinition("Dot_1x1", new Vector2Int[] {
                new Vector2Int(0, 0)
            }, new Color(0.95f, 0.77f, 0.25f)), // Vàng

            // 2. Đường thẳng 2x1 (Ngang & Dọc)
            new ShapeDefinition("Line_2H", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0)
            }, new Color(0.2f, 0.75f, 0.95f)), // Xanh dương nhạt
            new ShapeDefinition("Line_2V", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1)
            }, new Color(0.2f, 0.75f, 0.95f)),

            // 3. Đường thẳng 3x1 (Ngang & Dọc)
            new ShapeDefinition("Line_3H", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0)
            }, new Color(0.18f, 0.82f, 0.45f)), // Xanh lá
            new ShapeDefinition("Line_3V", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2)
            }, new Color(0.18f, 0.82f, 0.45f)),

            // 4. Đường thẳng 4x1 (Ngang & Dọc)
            new ShapeDefinition("Line_4H", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0)
            }, new Color(0.95f, 0.35f, 0.35f)), // Đỏ
            new ShapeDefinition("Line_4V", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(0, 3)
            }, new Color(0.95f, 0.35f, 0.35f)),

            // 5. Khối vuông 2x2
            new ShapeDefinition("Square_2x2", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1)
            }, new Color(0.98f, 0.55f, 0.15f)), // Cam

            // 6. Khối chữ L nhỏ (Góc vuông 2x2)
            new ShapeDefinition("Corner_L1", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1)
            }, new Color(0.7f, 0.35f, 0.95f)), // Tím
            new ShapeDefinition("Corner_L2", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1)
            }, new Color(0.7f, 0.35f, 0.95f)),
            new ShapeDefinition("Corner_L3", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1)
            }, new Color(0.7f, 0.35f, 0.95f)),
            new ShapeDefinition("Corner_L4", new Vector2Int[] {
                new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1)
            }, new Color(0.7f, 0.35f, 0.95f)),

            // 7. Khối chữ T
            new ShapeDefinition("T_Shape", new Vector2Int[] {
                new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1),
                new Vector2Int(1, 0)
            }, new Color(0.95f, 0.25f, 0.65f)) // Hồng
        };
    }
}
