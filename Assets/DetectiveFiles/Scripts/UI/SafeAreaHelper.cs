using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public static class SafeAreaHelper
    {
        public const float MinLeft = 28f;
        public const float MinRight = 28f;
        public const float MinTop = 40f;
        public const float MinBottom = 24f;
        public const float ExtraLeft = 16f;
        public const float ExtraRight = 16f;
        public const float ExtraTop = 20f;
        public const float ExtraBottom = 12f;

        public readonly struct Insets
        {
            public readonly float Left;
            public readonly float Right;
            public readonly float Top;
            public readonly float Bottom;

            public Insets(float left, float right, float top, float bottom)
            {
                Left = Mathf.Max(0f, left);
                Right = Mathf.Max(0f, right);
                Top = Mathf.Max(0f, top);
                Bottom = Mathf.Max(0f, bottom);
            }
        }

        public static Insets FromScreenPixels(
            Rect safeArea,
            float screenWidth,
            float screenHeight,
            float panelWidth,
            float panelHeight)
        {
            var width = Mathf.Max(1f, screenWidth);
            var height = Mathf.Max(1f, screenHeight);
            var scaleX = Mathf.Max(1f, panelWidth) / width;
            var scaleY = Mathf.Max(1f, panelHeight) / height;

            var leftPx = Mathf.Max(0f, safeArea.x);
            var bottomPx = Mathf.Max(0f, safeArea.y);
            var rightPx = Mathf.Max(0f, width - (safeArea.x + safeArea.width));
            var topPx = Mathf.Max(0f, height - (safeArea.y + safeArea.height));

            return new Insets(
                Mathf.Max(MinLeft, leftPx * scaleX + ExtraLeft),
                Mathf.Max(MinRight, rightPx * scaleX + ExtraRight),
                Mathf.Max(MinTop, topPx * scaleY + ExtraTop),
                Mathf.Max(MinBottom, bottomPx * scaleY + ExtraBottom));
        }

        public static void ApplyTo(VisualElement target, Insets insets)
        {
            if (target == null) return;
            target.style.paddingLeft = insets.Left;
            target.style.paddingRight = insets.Right;
            target.style.paddingTop = insets.Top;
            target.style.paddingBottom = insets.Bottom;
        }

        public static void ClearPadding(VisualElement target)
        {
            if (target == null) return;
            target.style.paddingLeft = 0f;
            target.style.paddingRight = 0f;
            target.style.paddingTop = 0f;
            target.style.paddingBottom = 0f;
        }
    }
}
