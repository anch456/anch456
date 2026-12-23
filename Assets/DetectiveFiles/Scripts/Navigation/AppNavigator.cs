using System;
using System.Collections.Generic;
using DetectiveFiles.Save;

namespace DetectiveFiles.Navigation
{
    public sealed class AppNavigator
    {
        readonly Stack<AppScreen> _stack = new Stack<AppScreen>();

        public event Action<AppScreen> ScreenChanged;

        public AppScreen Current => _stack.Count == 0 ? AppScreen.Title : _stack.Peek();
        public bool CanGoBack => _stack.Count > 1;
        public bool IsTransitioning { get; private set; }

        public AppNavigator(AppScreen start = AppScreen.Title)
        {
            _stack.Push(start);
        }

        public bool TryBeginTransition()
        {
            if (IsTransitioning) return false;
            IsTransitioning = true;
            return true;
        }

        public void EndTransition()
        {
            IsTransitioning = false;
        }

        public void ResetTo(AppScreen screen)
        {
            _stack.Clear();
            _stack.Push(screen);
            ScreenChanged?.Invoke(screen);
        }

        public void Push(AppScreen screen)
        {
            if (Current == screen) return;
            _stack.Push(screen);
            ScreenChanged?.Invoke(screen);
        }

        public bool Back()
        {
            if (!CanGoBack) return false;
            _stack.Pop();
            ScreenChanged?.Invoke(Current);
            return true;
        }

        public AppScreen[] Snapshot()
        {
            var items = _stack.ToArray();
            Array.Reverse(items);
            return items;
        }
    }
}
