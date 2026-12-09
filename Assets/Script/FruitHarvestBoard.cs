using System;

public sealed class FruitHarvestBoard
{
    public const int Width = 5;
    public const int CellCount = Width * Width;
    public const int KindCount = 7;
    private static readonly int[] Opening =
    {
        0, 0, 2, 0, 1,
        1, 0, 0, 3, 0,
        4, 2, 0, 3, 2,
        5, 6, 1, 0, 2,
        5, 6, 2, 1, 4
    };

    private readonly int[] cells = new int[CellCount];
    private uint seed;

    public int this[int index] => cells[index];

    public void Reset()
    {
        Array.Copy(Opening, cells, CellCount);
        seed = 52183;
    }

    public static bool Adjacent(int a, int b) =>
        a >= 0 && a < CellCount && b >= 0 && b < CellCount &&
        Math.Abs(a / Width - b / Width) + Math.Abs(a % Width - b % Width) == 1;

    public static bool Includes(uint set, int index) => (set & (1u << index)) != 0;

    public void Exchange(int a, int b) => (cells[a], cells[b]) = (cells[b], cells[a]);

    public uint FindMatches()
    {
        uint matches = 0;
        for (int i = 0; i < CellCount; i++)
        {
            int kind = cells[i];
            if (i % Width <= Width - 3 && cells[i + 1] == kind && cells[i + 2] == kind)
                matches |= 7u << i;
            if (i < Width * (Width - 2) && cells[i + Width] == kind && cells[i + 2 * Width] == kind)
                matches |= (1u | 1u << Width | 1u << (2 * Width)) << i;
        }
        return matches;
    }

    public void Refill(uint matches, int[] fallDistances)
    {
        Array.Clear(fallDistances, 0, fallDistances.Length);
        for (int column = 0; column < Width; column++)
        {
            int destination = CellCount - Width + column;
            for (int source = destination; source >= 0; source -= Width)
            {
                if (Includes(matches, source)) continue;
                cells[destination] = cells[source];
                fallDistances[destination] = (destination - source) / Width;
                destination -= Width;
            }
            int newCount = destination < 0 ? 0 : destination / Width + 1;
            while (destination >= 0)
            {
                cells[destination] = NextFruit();
                fallDistances[destination] = newCount;
                destination -= Width;
            }
        }
        if (FindMatches() == 0 && !HasMove())
            RepairDeadRefill(fallDistances);
    }

    private void RepairDeadRefill(int[] fallDistances)
    {
        for (int i = 0; i < CellCount; i++)
        {
            // A piece starts above the board only if it was created by this refill.
            if (fallDistances[i] <= i / Width) continue;
            int original = cells[i];
            for (int offset = 1; offset < KindCount; offset++)
            {
                cells[i] = (original + offset) % KindCount;
                if (FindMatches() == 0 && HasMove()) return;
            }
            cells[i] = original;
        }
    }

    public void EnsurePlayable()
    {
        if (HasMove()) return;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            for (int i = 0; i < CellCount; i++)
            {
                int blockedAcross = i % Width >= 2 && cells[i - 1] == cells[i - 2] ? cells[i - 1] : -1;
                int blockedDown = i >= 2 * Width && cells[i - Width] == cells[i - 2 * Width] ? cells[i - Width] : -1;
                int fruit = NextFruit();
                while (fruit == blockedAcross || fruit == blockedDown)
                    fruit = (fruit + 1) % KindCount;
                cells[i] = fruit;
            }
            if (HasMove()) return;
        }
        Array.Copy(Opening, cells, CellCount);
    }

    private bool HasMove()
    {
        for (int i = 0; i < CellCount; i++)
            if (IsMatchSwap(i, i + 1) || IsMatchSwap(i, i + Width)) return true;
        return false;
    }

    private bool IsMatchSwap(int a, int b)
    {
        if (!Adjacent(a, b) || cells[a] == cells[b]) return false;
        Exchange(a, b);
        bool valid = FindMatches() != 0;
        Exchange(a, b);
        return valid;
    }

    private int NextFruit()
    {
        seed = unchecked(seed * 1664525u + 1013904223u);
        int bucket = (int)(seed >> 30);
        // Preserve the drop rate of each target fruit as the other colors expand.
        return bucket < 2 ? bucket : 2 + (int)((seed >> 16 & 0x3fffu) % (KindCount - 2));
    }
}
