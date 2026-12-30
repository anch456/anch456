using DetectiveFiles.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public static class EvidenceArt
    {
        public static Texture2D Load(EvidenceData evidence)
        {
            if (evidence == null) return null;
            var path = evidence.ResolvedIconPath();
            if (string.IsNullOrWhiteSpace(path)) return null;
            return Resources.Load<Texture2D>(path);
        }

        public static void Apply(VisualElement target, EvidenceData evidence)
        {
            if (target == null) return;
            var texture = Load(evidence);
            if (texture == null)
            {
                target.style.backgroundColor = new Color(0.09f, 0.11f, 0.14f);
                return;
            }

            target.style.backgroundImage = new StyleBackground(texture);
            target.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            target.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
            target.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            target.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
            target.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
        }

        public static VisualElement Thumbnail(EvidenceData evidence, string className)
        {
            var thumb = new VisualElement { name = className };
            thumb.AddToClassList(className);
            thumb.pickingMode = PickingMode.Ignore;
            Apply(thumb, evidence);
            return thumb;
        }
    }
}
