using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public static class LocationArt
    {
        public static bool Apply(VisualElement canvas, string sceneId)
        {
            var texture = Load(sceneId);
            if (texture == null)
            {
                canvas.style.backgroundColor = new Color(0.12f, 0.12f, 0.13f);
                return false;
            }

            canvas.style.backgroundImage = new StyleBackground(texture);
            canvas.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            canvas.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            canvas.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
            canvas.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            return true;
        }

        public static Texture2D Load(string sceneId)
        {
            var key = string.IsNullOrWhiteSpace(sceneId) ? "study" : sceneId;
            return Resources.Load<Texture2D>("Locations/" + key);
        }

        public static VisualElement Thumbnail(string sceneId, string className)
        {
            var thumb = new VisualElement();
            thumb.AddToClassList(className);
            thumb.pickingMode = PickingMode.Ignore;
            Apply(thumb, sceneId);
            return thumb;
        }
    }
}
