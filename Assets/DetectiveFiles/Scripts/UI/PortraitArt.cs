using DetectiveFiles.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public static class PortraitArt
    {
        public static Texture2D Load(SuspectData suspect)
        {
            if (suspect == null) return null;
            if (!string.IsNullOrWhiteSpace(suspect.portraitResourcePath))
            {
                var loaded = Resources.Load<Texture2D>(suspect.portraitResourcePath);
                if (loaded != null) return loaded;
            }

            if (!string.IsNullOrWhiteSpace(suspect.portraitKey))
                return Resources.Load<Texture2D>("Portraits/" + suspect.portraitKey);
            return null;
        }

        public static void Apply(VisualElement target, Texture2D texture)
        {
            if (target == null) return;
            if (texture == null)
            {
                target.style.backgroundColor = new Color(0.09f, 0.11f, 0.14f);
                return;
            }

            target.style.backgroundImage = new StyleBackground(texture);
            target.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            target.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
            target.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            target.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top);
            target.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
        }

        public static void Apply(VisualElement target, SuspectData suspect)
        {
            Apply(target, Load(suspect));
        }
    }
}
