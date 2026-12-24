using System;
using System.Collections.Generic;
using HamsterEscape.Utilities;

namespace HamsterEscape.Core
{
    /// <summary>
    /// Tracks active contextual prompt templates by source and formats them for the active device.
    /// </summary>
    public sealed class PromptService
    {
        private readonly List<PromptEntry> _entries = new List<PromptEntry>(4);
        private InputDeviceKind _activeDevice;
        private string _currentFormatted = string.Empty;

        public string CurrentPrompt => _currentFormatted;
        public event Action<string> PromptChanged;

        public PromptService(InputDeviceKind initialDevice = InputDeviceKind.KeyboardMouse)
        {
            _activeDevice = initialDevice;
        }

        public void SetDevice(InputDeviceKind device)
        {
            if (_activeDevice == device)
            {
                return;
            }

            _activeDevice = device;
            Recompute();
        }

        public void Show(object source, string template)
        {
            if (source == null || string.IsNullOrEmpty(template))
            {
                return;
            }

            for (int i = 0; i < _entries.Count; i++)
            {
                if (ReferenceEquals(_entries[i].Source, source))
                {
                    _entries[i] = new PromptEntry(source, template);
                    Recompute();
                    return;
                }
            }

            _entries.Add(new PromptEntry(source, template));
            Recompute();
        }

        public void Hide(object source)
        {
            if (source == null)
            {
                return;
            }

            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_entries[i].Source, source))
                {
                    _entries.RemoveAt(i);
                    Recompute();
                    return;
                }
            }
        }

        public void ClearAll()
        {
            if (_entries.Count == 0 && string.IsNullOrEmpty(_currentFormatted))
            {
                return;
            }

            _entries.Clear();
            Recompute();
        }

        private void Recompute()
        {
            string next = _entries.Count > 0
                ? PromptFormatter.Format(_entries[_entries.Count - 1].Template, _activeDevice)
                : string.Empty;

            if (next == _currentFormatted)
            {
                return;
            }

            _currentFormatted = next;
            PromptChanged?.Invoke(_currentFormatted);
        }

        private readonly struct PromptEntry
        {
            public PromptEntry(object source, string template)
            {
                Source = source;
                Template = template;
            }

            public object Source { get; }
            public string Template { get; }
        }
    }
}
