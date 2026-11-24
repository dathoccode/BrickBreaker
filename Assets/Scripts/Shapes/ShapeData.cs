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
        // Bảng màu Neon
        private static readonly Color ColSunnyYellow   = new Color(1.00f, 0.88f, 0.12f, 1f); // #FFE01F - Vàng rực
        private static readonly Color ColElectricCyan  = new Color(0.00f, 0.90f, 1.00f, 1f); // #00E5FF - Xanh Cyan sáng
        private static readonly Color ColNeonGreen     = new Color(0.15f, 0.95f, 0.42f, 1f); // #26F26B - Xanh lá Neon
        private static readonly Color ColCrimsonRed    = new Color(1.00f, 0.22f, 0.35f, 1f); // #FF3859 - Đỏ hồng rực
        private static readonly Color ColRubyRed       = new Color(1.00f, 0.15f, 0.22f, 1f); // #FF2638 - Đỏ tươi
        private static readonly Color ColVividOrange   = new Color(1.00f, 0.52f, 0.05f, 1f); // #FF850D - Cam rực
        private static readonly Color ColAmberGold     = new Color(1.00f, 0.68f, 0.08f, 1f); // #FFAD14 - Vàng cam
        private static readonly Color ColBrightViolet  = new Color(0.75f, 0.32f, 1.00f, 1f); // #BF52FF - Tím sáng
        private static readonly Color ColAquaMint      = new Color(0.05f, 0.98f, 0.78f, 1f); // #0DFAC7 - Xanh ngọc sáng
        private static readonly Color ColSkyBlue       = new Color(0.22f, 0.62f, 1.00f, 1f); // #389EFF - Xanh dương sáng
        private static readonly Color ColHotPink       = new Color(1.00f, 0.20f, 0.72f, 1f); // #FF33B8 - Hồng Neon
        private static readonly Color ColCoralOrange   = new Color(1.00f, 0.38f, 0.20f, 1f); // #FF6133 - Cam đỏ
        private static readonly Color ColLimeGreen     = new Color(0.45f, 0.98f, 0.20f, 1f); // #73FA33 - Xanh nõn chuối
        private static readonly Color ColMagentaPurple = new Color(0.95f, 0.28f, 0.92f, 1f); // #F247EB - Tím hồng

        public static readonly ShapeDefinition[] Presets = new ShapeDefinition[]
        {
            // Dot block (1x1)
            new ShapeDefinition("Dot_1x1", new Vector2Int[] {
                new Vector2Int(0, 0)
            }, ColSunnyYellow),

            // Short line blocks (2x1, 1x2)
            new ShapeDefinition("Line_2H", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0)
            }, ColElectricCyan),
            new ShapeDefinition("Line_2V", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1)
            }, ColMagentaPurple),

            // Normal line blocks (3x1, 1x3)
            new ShapeDefinition("Line_3H", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0)
            }, ColNeonGreen),
            new ShapeDefinition("Line_3V", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2)
            }, ColNeonGreen),

            // Long line blocks (4x1, 1x4)  
            new ShapeDefinition("Line_4H", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0)
            }, ColCrimsonRed),
            new ShapeDefinition("Line_4V", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(0, 3)
            }, ColCrimsonRed),

            // Extra long line blocks (5x1, 1x5)
            new ShapeDefinition("Line_5H", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0), new Vector2Int(4, 0)
            }, ColRubyRed),
            new ShapeDefinition("Line_5V", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(0, 3), new Vector2Int(0, 4)
            }, ColRubyRed),

            // Square blocks (2x2, 3x3)
            new ShapeDefinition("Square_2x2", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1)
            }, ColVividOrange),

            new ShapeDefinition("Square_3x3", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1),
                new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2)
            }, ColSunnyYellow),

            // Rectangle blocks (3x2, 2x3)
            new ShapeDefinition("Rect_3x2", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1)
            }, ColAmberGold),

            new ShapeDefinition("Rect_2x3", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1),
                new Vector2Int(0, 2), new Vector2Int(1, 2)
            }, ColAmberGold),

            // Corner blocks (2x2, 3x3)
            new ShapeDefinition("Corner_L1", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1)
            }, ColBrightViolet),
            new ShapeDefinition("Corner_L2", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1)
            }, ColBrightViolet),
            new ShapeDefinition("Corner_L3", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1)
            }, ColBrightViolet),
            new ShapeDefinition("Corner_L4", new Vector2Int[] {
                new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1)
            }, ColBrightViolet),

            // Big corner blocks (2x2, 3x3)
            new ShapeDefinition("BigCorner_L1", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0),
                new Vector2Int(0, 1), new Vector2Int(0, 2)
            }, ColAquaMint),
            new ShapeDefinition("BigCorner_L2", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0),
                new Vector2Int(2, 1), new Vector2Int(2, 2)
            }, ColAquaMint),
            new ShapeDefinition("BigCorner_L3", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2),
                new Vector2Int(1, 2), new Vector2Int(2, 2)
            }, ColAquaMint),
            new ShapeDefinition("BigCorner_L4", new Vector2Int[] {
                new Vector2Int(2, 0), new Vector2Int(2, 1), new Vector2Int(2, 2),
                new Vector2Int(0, 2), new Vector2Int(1, 2)
            }, ColAquaMint),

            // L-shaped blocks (3x3)
            new ShapeDefinition("Tetris_L_Up", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(0, 2)
            }, ColSkyBlue),
            new ShapeDefinition("Tetris_J_Up", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(1, 2)
            }, ColSkyBlue),
            new ShapeDefinition("Tetris_L_Right", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(2, 1)
            }, ColSkyBlue),
            new ShapeDefinition("Tetris_J_Left", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1)
            }, ColSkyBlue),

            // T-shaped blocks (3x3)
            new ShapeDefinition("T_Down", new Vector2Int[] {
                new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1),
                new Vector2Int(1, 0)
            }, ColHotPink),
            new ShapeDefinition("T_Up", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0),
                new Vector2Int(1, 1)
            }, ColHotPink),
            new ShapeDefinition("T_Right", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2),
                new Vector2Int(1, 1)
            }, ColHotPink),
            new ShapeDefinition("T_Left", new Vector2Int[] {
                new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(1, 2),
                new Vector2Int(0, 1)
            }, ColHotPink),

            // Z-shaped blocks (3x2, 2x3)
            new ShapeDefinition("Z_Horizontal", new Vector2Int[] {
                new Vector2Int(0, 1), new Vector2Int(1, 1),
                new Vector2Int(1, 0), new Vector2Int(2, 0)
            }, ColCoralOrange),
            new ShapeDefinition("Z_Vertical", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(0, 1),
                new Vector2Int(1, 1), new Vector2Int(1, 2)
            }, ColCoralOrange),
            new ShapeDefinition("S_Horizontal", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 0),
                new Vector2Int(1, 1), new Vector2Int(2, 1)
            }, ColLimeGreen),
            new ShapeDefinition("S_Vertical", new Vector2Int[] {
                new Vector2Int(1, 0), new Vector2Int(1, 1),
                new Vector2Int(0, 1), new Vector2Int(0, 2)
            }, ColLimeGreen),

            // Diagonal blocks (2x2, 3x3)
            new ShapeDefinition("Diagonal_L1", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 1)
            }, ColMagentaPurple),
            new ShapeDefinition("Diagonal_L2", new Vector2Int[] {
                new Vector2Int(1, 0), new Vector2Int(0, 1)
            }, ColMagentaPurple),
            new ShapeDefinition("Diagonal_L3", new Vector2Int[] {
                new Vector2Int(0, 0), new Vector2Int(1, 1), new Vector2Int(2, 2)
            }, ColMagentaPurple),
            new ShapeDefinition("Diagonal_L4", new Vector2Int[] {
                new Vector2Int(2, 0), new Vector2Int(1, 1), new Vector2Int(0, 2)
            }, ColMagentaPurple),
        };
    }
}
