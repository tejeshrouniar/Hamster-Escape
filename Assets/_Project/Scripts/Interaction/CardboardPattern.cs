using System;
using HamsterEscape.Data;

namespace HamsterEscape.Interaction
{
    /// <summary>
    /// Pure parser for ASCII CardboardGrid rows:
    ///   '.' = empty, 'N' = Normal, 'W' = Wet, 'R' = Reinforced, 'A'..'Z' (except N/W/R) = Taped group.
    /// </summary>
    public static class CardboardPattern
    {
        public readonly struct Cell
        {
            public Cell(int x, int y, CardboardTileState state, char tapeGroup)
            {
                X = x;
                Y = y;
                State = state;
                TapeGroup = tapeGroup;
            }

            public int X { get; }
            public int Y { get; }
            public CardboardTileState State { get; }
            public char TapeGroup { get; }
        }

        public static Cell[] Parse(string[] rowsTopToBottom, out int width, out int height)
        {
            if (rowsTopToBottom == null || rowsTopToBottom.Length == 0)
            {
                width = 0;
                height = 0;
                return Array.Empty<Cell>();
            }

            height = rowsTopToBottom.Length;
            width = 0;
            for (int r = 0; r < height; r++)
            {
                int len = rowsTopToBottom[r] != null ? rowsTopToBottom[r].Length : 0;
                if (len > width)
                {
                    width = len;
                }
            }

            var cells = new Cell[width * height];
            for (int r = 0; r < height; r++)
            {
                string row = rowsTopToBottom[r] ?? string.Empty;
                int y = (height - 1) - r; // Top row becomes highest Y.

                for (int x = 0; x < width; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    CardboardTileState state;
                    char tapeGroup = '\0';

                    switch (ch)
                    {
                        case '.':
                        case ' ':
                            state = CardboardTileState.Removed;
                            break;
                        case 'N':
                            state = CardboardTileState.Normal;
                            break;
                        case 'W':
                            state = CardboardTileState.Wet;
                            break;
                        case 'R':
                            state = CardboardTileState.Reinforced;
                            break;
                        default:
                            if (ch >= 'A' && ch <= 'Z')
                            {
                                state = CardboardTileState.Taped;
                                tapeGroup = ch;
                            }
                            else
                            {
                                state = CardboardTileState.Removed;
                            }

                            break;
                    }

                    cells[y * width + x] = new Cell(x, y, state, tapeGroup);
                }
            }

            return cells;
        }
    }
}
