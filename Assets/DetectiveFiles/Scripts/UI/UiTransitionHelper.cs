using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public static class UiTransitionHelper
    {
        public static bool ReducedMotion { get; private set; }

        public static void Bind(VisualElement root, bool reducedMotion)
        {
            ReducedMotion = reducedMotion;
            root?.EnableInClassList("reduce-motion", reducedMotion);
        }

        public static void PlayEnter(VisualElement element)
        {
            if (element == null) return;
            element.AddToClassList("ui-enter");
            if (ReducedMotion)
            {
                element.AddToClassList("ui-enter-done");
                return;
            }

            element.schedule.Execute(() => element.AddToClassList("ui-enter-done")).StartingIn(16);
        }

        public static void PlayScreenEnter(VisualElement root)
        {
            if (root == null) return;
            foreach (var child in root.Children())
            {
                if (child == null) continue;
                if (child.name == "fade" || child.ClassListContains("fade")) continue;
                if (child.name == "status" || child.ClassListContains("status")) continue;
                PlayEnter(child);
            }
        }

        public static void PlayModal(VisualElement overlay, VisualElement modal)
        {
            if (overlay != null)
            {
                overlay.AddToClassList("modal-fade");
                if (ReducedMotion)
                    overlay.AddToClassList("modal-fade-on");
                else
                    overlay.schedule.Execute(() => overlay.AddToClassList("modal-fade-on")).StartingIn(16);
            }

            PlayEnter(modal);
        }

        public static void PlayStamp(VisualElement stamp)
        {
            if (stamp == null) return;
            stamp.AddToClassList("stamp-pop");
            if (ReducedMotion)
            {
                stamp.AddToClassList("stamp-pop-done");
                return;
            }

            stamp.schedule.Execute(() => stamp.AddToClassList("stamp-pop-done")).StartingIn(16);
        }
    }
}
