using HamsterEscape.Core;

namespace HamsterEscape.Utilities
{
    /// <summary>
    /// Pure prompt token formatter replacing {Move}, {Aim}, {Jump}, {Chew}, {Interact}, {Pause}
    /// with device-appropriate bracketed labels (Architecture 7.5).
    /// </summary>
    public static class PromptFormatter
    {
        public static string Format(string template, InputDeviceKind device)
        {
            if (string.IsNullOrEmpty(template))
            {
                return string.Empty;
            }

            string moveLabel;
            string aimLabel;
            string jumpLabel;
            string chewLabel;
            string interactLabel;
            string pauseLabel;

            switch (device)
            {
                case InputDeviceKind.Gamepad:
                    moveLabel = "[Left stick]";
                    aimLabel = "[Left stick]";
                    jumpLabel = "[A]";
                    chewLabel = "[X]";
                    interactLabel = "[Y]";
                    pauseLabel = "[Start]";
                    break;

                case InputDeviceKind.Touch:
                    moveLabel = "[Stick]";
                    aimLabel = "[Stick]";
                    jumpLabel = "[Jump]";
                    chewLabel = "[Chew]";
                    interactLabel = "[Interact]";
                    pauseLabel = "[Pause]";
                    break;

                default:
                    moveLabel = "[A/D or arrows]";
                    aimLabel = "[WASD]";
                    jumpLabel = "[Space]";
                    chewLabel = "[J / Left click]";
                    interactLabel = "[E]";
                    pauseLabel = "[Esc]";
                    break;
            }

            return template
                .Replace("{Move}", moveLabel)
                .Replace("{Aim}", aimLabel)
                .Replace("{Jump}", jumpLabel)
                .Replace("{Chew}", chewLabel)
                .Replace("{Interact}", interactLabel)
                .Replace("{Pause}", pauseLabel);
        }
    }
}
