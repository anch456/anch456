using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public static class LocationArt
    {
        const float CanvasWidth = 1400f;
        const float CanvasHeight = 780f;

        public static void Paint(VisualElement canvas, string sceneId)
        {
            if (sceneId == "corridor")
                PaintCorridor(canvas);
            else if (sceneId == "terrace")
                PaintTerrace(canvas);
            else
                PaintStudy(canvas);
        }

        static void PaintStudy(VisualElement canvas)
        {
            Prop(canvas, 0f, 0f, 1f, 0.62f, new Color(0.16f, 0.15f, 0.14f));
            Prop(canvas, 0f, 0.62f, 1f, 0.38f, new Color(0.22f, 0.16f, 0.12f));
            Prop(canvas, 0.68f, 0.08f, 0.24f, 0.34f, new Color(0.18f, 0.24f, 0.30f));
            Rain(canvas, 0.70f, 0.10f);
            Prop(canvas, 0.34f, 0.42f, 0.22f, 0.28f, new Color(0.20f, 0.12f, 0.10f));
            Prop(canvas, 0.38f, 0.50f, 0.14f, 0.12f, new Color(0.28f, 0.16f, 0.10f));
            Prop(canvas, 0.06f, 0.38f, 0.20f, 0.28f, new Color(0.28f, 0.27f, 0.24f));
            Prop(canvas, 0.28f, 0.58f, 0.30f, 0.10f, new Color(0.32f, 0.22f, 0.14f));
            Prop(canvas, 0.46f, 0.18f, 0.08f, 0.16f, new Color(0.72f, 0.58f, 0.32f));
            Prop(canvas, 0.40f, 0.70f, 0.24f, 0.16f, new Color(0.30f, 0.24f, 0.18f));
            Caption(canvas, "Study window", 0.70f, 0.04f);
            Caption(canvas, "Desk lamp", 0.44f, 0.12f);
        }

        static void PaintCorridor(VisualElement canvas)
        {
            Prop(canvas, 0f, 0f, 1f, 0.58f, new Color(0.17f, 0.19f, 0.21f));
            Prop(canvas, 0f, 0.58f, 1f, 0.42f, new Color(0.20f, 0.20f, 0.19f));
            Prop(canvas, 0.10f, 0.22f, 0.20f, 0.34f, new Color(0.30f, 0.28f, 0.24f));
            Prop(canvas, 0.38f, 0.48f, 0.28f, 0.12f, new Color(0.26f, 0.22f, 0.18f));
            Prop(canvas, 0.66f, 0.40f, 0.10f, 0.36f, new Color(0.18f, 0.28f, 0.30f));
            Prop(canvas, 0.80f, 0.18f, 0.14f, 0.40f, new Color(0.14f, 0.16f, 0.18f));
            Prop(canvas, 0.72f, 0.68f, 0.18f, 0.10f, new Color(0.24f, 0.18f, 0.14f));
            Caption(canvas, "Staff office", 0.78f, 0.12f);
            Caption(canvas, "Delivery bench", 0.40f, 0.42f);
        }

        static void PaintTerrace(VisualElement canvas)
        {
            Prop(canvas, 0f, 0f, 1f, 0.42f, new Color(0.10f, 0.14f, 0.18f));
            Prop(canvas, 0f, 0.42f, 1f, 0.58f, new Color(0.18f, 0.20f, 0.18f));
            Prop(canvas, 0.36f, 0.08f, 0.22f, 0.16f, new Color(0.12f, 0.14f, 0.16f));
            Prop(canvas, 0.08f, 0.48f, 0.40f, 0.28f, new Color(0.24f, 0.22f, 0.16f));
            Prop(canvas, 0.54f, 0.56f, 0.36f, 0.22f, new Color(0.16f, 0.22f, 0.16f));
            Prop(canvas, 0.86f, 0.36f, 0.10f, 0.28f, new Color(0.22f, 0.24f, 0.22f));
            Rain(canvas, 0.12f, 0.06f);
            Rain(canvas, 0.62f, 0.04f);
            Caption(canvas, "East camera", 0.36f, 0.02f);
            Caption(canvas, "Garden path", 0.56f, 0.50f);
        }

        static void Rain(VisualElement canvas, float x, float y)
        {
            for (var i = 0; i < 5; i++)
                Prop(canvas, x + i * 0.03f, y + (i % 2) * 0.04f, 0.006f, 0.16f, new Color(0.55f, 0.64f, 0.72f, 0.45f));
        }

        static void Caption(VisualElement canvas, string text, float x, float y)
        {
            var label = new Label(text);
            label.pickingMode = PickingMode.Ignore;
            label.style.position = Position.Absolute;
            label.style.left = x * CanvasWidth;
            label.style.top = y * CanvasHeight;
            label.style.color = new Color(0.78f, 0.74f, 0.66f, 0.8f);
            label.style.fontSize = 14;
            canvas.Add(label);
        }

        static void Prop(VisualElement canvas, float x, float y, float width, float height, Color color)
        {
            var prop = new VisualElement();
            prop.pickingMode = PickingMode.Ignore;
            prop.style.position = Position.Absolute;
            prop.style.left = x * CanvasWidth;
            prop.style.top = y * CanvasHeight;
            prop.style.width = width * CanvasWidth;
            prop.style.height = height * CanvasHeight;
            prop.style.backgroundColor = color;
            canvas.Add(prop);
        }
    }
}
