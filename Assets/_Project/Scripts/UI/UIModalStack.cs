using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Tracks stacked modal dialogs and restores keyboard/gamepad selection cleanly on close (T-501).
    /// </summary>
    public sealed class UIModalStack
    {
        private readonly Stack<Entry> _stack = new Stack<Entry>();

        public bool HasOpenModal => _stack.Count > 0;
        public GameObject TopModal => _stack.Count > 0 ? _stack.Peek().Modal : null;

        public void Push(GameObject modal, GameObject firstSelected = null)
        {
            if (modal == null)
            {
                return;
            }

            GameObject previousSelection = EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject
                : null;

            if (_stack.Count > 0 && _stack.Peek().Modal != null)
            {
                _stack.Peek().Modal.SetActive(false);
            }

            modal.SetActive(true);
            _stack.Push(new Entry(modal, previousSelection));

            if (firstSelected != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(firstSelected);
            }
        }

        public void Pop()
        {
            if (_stack.Count == 0)
            {
                return;
            }

            Entry top = _stack.Pop();
            if (top.Modal != null)
            {
                top.Modal.SetActive(false);
            }

            if (_stack.Count > 0 && _stack.Peek().Modal != null)
            {
                _stack.Peek().Modal.SetActive(true);
            }

            if (top.PreviousSelection != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(top.PreviousSelection);
            }
        }

        public void Clear()
        {
            while (_stack.Count > 0)
            {
                Entry top = _stack.Pop();
                if (top.Modal != null)
                {
                    top.Modal.SetActive(false);
                }
            }
        }

        private readonly struct Entry
        {
            public Entry(GameObject modal, GameObject previousSelection)
            {
                Modal = modal;
                PreviousSelection = previousSelection;
            }

            public GameObject Modal { get; }
            public GameObject PreviousSelection { get; }
        }
    }
}
